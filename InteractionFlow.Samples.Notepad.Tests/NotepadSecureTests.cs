using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Samples.Notepad.Secure.Externals;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Notepad.Tests
{
    public sealed class NotepadSecureTests
    {
        private static readonly UserId Alice = new("alice");
        private static readonly NoteKey Key = new(Alice, "note");
        private static CancellationToken Token => TestContext.Current.CancellationToken;

        [Fact]
        public void DisposingSecretsClearsOwnedMemoryAndRejectsFurtherAccess()
        {
            using var password = new SecretPassword("test-password");
            var characters = password.Value;
            password.Dispose();
            Assert.All(characters.ToArray(), c => Assert.Equal('\0', c));
            Assert.Throws<ObjectDisposedException>(() => _ = password.Value.Length);
            using var session = new SecureSession(Alice, RandomNumberGenerator.GetBytes(32));
            var bytes = session.MasterKey;
            session.Dispose();
            Assert.All(bytes.ToArray(), b => Assert.Equal((byte)0, b));
            Assert.Throws<ObjectDisposedException>(() => _ = session.MasterKey.Length);
        }

        [Fact]
        public async Task RegisterAndAuthenticateDoNotStorePasswordOrMasterKey()
        {
            using var folder = new SecureFolder();
            using var first = await RegisterAsync(folder.Accounts, Alice);
            var keyHash = SHA256.HashData(first.MasterKey);
            var credentialBytes = await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token);
            Assert.DoesNotContain("test-password", Encoding.UTF8.GetString(credentialBytes));
            Assert.DoesNotContain(Convert.ToBase64String(first.MasterKey), Encoding.UTF8.GetString(credentialBytes));
            using var input = new SecureSessionRequest(Alice, new SecretPassword("test-password"));
            var result = await folder.Accounts.OpenAsync(input, Token);
            Assert.True(result.HasValue(out var second));
            using (second) Assert.Equal(keyHash, SHA256.HashData(second.MasterKey));
            Assert.Equal(credentialBytes, await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token));
        }

        [Fact]
        public async Task IncorrectPasswordAndMismatchNeverChangeExistingOrCreateNewCredentials()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            var before = await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token);
            using var wrong = new SecureSessionRequest(Alice, new SecretPassword("wrong-password"));
            Assert.False((await folder.Accounts.OpenAsync(wrong, Token)).IsSuccess);
            using var mismatch = new SecureSessionRequest(new UserId("bob"), new SecretPassword("first"), new SecretPassword("second"));
            Assert.False((await folder.Accounts.OpenAsync(mismatch, Token)).IsSuccess);
            Assert.False(File.Exists(folder.AccountPath(new UserId("bob"))));
            Assert.Equal(before, await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token));
        }

        [Theory]
        [InlineData("corrupt")]
        [InlineData("IFACCOUNT3\n999999999\nAA==\nAA==")]
        public async Task CorruptCredentialsAreNotTreatedAsNewAccounts(string data)
        {
            using var folder = new SecureFolder();
            Directory.CreateDirectory(folder.Paths.AccountsRoot);
            await File.WriteAllTextAsync(folder.AccountPath(Alice), data, Token);
            Assert.True((await folder.Accounts.ExistsAsync(Alice, Token)).HasValue(out var exists));
            Assert.True(exists);
            using var input = new SecureSessionRequest(Alice, new SecretPassword("test-password"));
            Assert.False((await folder.Accounts.OpenAsync(input, Token)).IsSuccess);
            Assert.Equal(data, await File.ReadAllTextAsync(folder.AccountPath(Alice), Token));
        }

        [Fact]
        public async Task MissingCredentialsWithExistingNotesCannotBeRegisteredAgain()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            using var storage = new SecureNoteStorage(folder.Paths);
            Assert.True((await storage.CreateAsync(session, Key, new("private", "kept"), Token)).IsSuccess);
            var before = await File.ReadAllBytesAsync(folder.NotePath(Key), Token);
            File.Delete(folder.AccountPath(Alice));
            using var request = new SecureSessionRequest(Alice, new SecretPassword("new-password"), new SecretPassword("new-password"));

            var result = await folder.Accounts.OpenAsync(request, Token);

            Assert.False(result.IsSuccess);
            Assert.Contains("note data exists", result.Error!.InnerException!.Message);
            Assert.False(File.Exists(folder.AccountPath(Alice)));
            Assert.Equal(before, await File.ReadAllBytesAsync(folder.NotePath(Key), Token));
        }

        [Fact]
        public async Task UnavailableCredentialPathDoesNotReturnANewSession()
        {
            using var folder = new SecureFolder();
            await File.WriteAllTextAsync(folder.Paths.AccountsRoot, "blocked", Token);
            using var request = new SecureSessionRequest(Alice, new SecretPassword("password"), new SecretPassword("password"));
            Assert.False((await folder.Accounts.OpenAsync(request, Token)).IsSuccess);
            Assert.Equal("blocked", await File.ReadAllTextAsync(folder.Paths.AccountsRoot, Token));
        }

        [Fact]
        public async Task EncryptsFreshCiphertextAndRoundTripsWithoutClosingStreams()
        {
            using var session = new SecureSession(Alice, RandomNumberGenerator.GetBytes(32));
            var serializer = new EncryptedNoteSerializer(session);
            var content = new NoteContent("秘密タイトル😀", "secret body\n本文");
            using var first = new MemoryStream();
            using var second = new MemoryStream();
            Assert.True((await serializer.Serialize(content, first)).IsSuccess);
            Assert.True((await serializer.Serialize(content, second)).IsSuccess);
            Assert.False(first.ToArray().SequenceEqual(second.ToArray()));
            Assert.DoesNotContain("secret body", Encoding.UTF8.GetString(first.ToArray()));
            Assert.True(first.CanWrite);
            first.Position = 0;
            Assert.True((await serializer.Deserialize(first, new NoteContent("", ""))).HasValue(out var restored));
            Assert.Equal(content.Title, restored.Title);
            Assert.Equal(content.Text, restored.Text);
            Assert.True(first.CanRead);
        }

        [Theory]
        [InlineData(4)]
        [InlineData(20)]
        [InlineData(32)]
        [InlineData(48)]
        public async Task SaltNonceTagOrCiphertextTamperingIsRejected(int offset)
        {
            using var session = new SecureSession(Alice, RandomNumberGenerator.GetBytes(32));
            var serializer = new EncryptedNoteSerializer(session);
            using var output = new MemoryStream();
            Assert.True((await serializer.Serialize(new NoteContent("title", "body"), output)).IsSuccess);
            var bytes = output.ToArray();
            bytes[offset] ^= 1;
            using var input = new MemoryStream(bytes);
            Assert.False((await serializer.Deserialize(input, new NoteContent("old", "kept"))).IsSuccess);
        }

        [Fact]
        public async Task CiphertextAndCredentialCopiesCannotBeUsedAsAnotherUser()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            var bob = new UserId("bob");
            File.Copy(folder.AccountPath(Alice), folder.AccountPath(bob));
            using var request = new SecureSessionRequest(bob, new SecretPassword("test-password"));
            Assert.False((await folder.Accounts.OpenAsync(request, Token)).IsSuccess);
            // 同じ鍵でもユーザー識別子が違えばGCMの追加認証データが一致しない。
            using var other = new SecureSession(bob, session.MasterKey);
            using var output = new MemoryStream();
            await new EncryptedNoteSerializer(session).Serialize(new NoteContent("title", "body"), output);
            output.Position = 0;
            Assert.False((await new EncryptedNoteSerializer(other).Deserialize(output, new NoteContent("", ""))).IsSuccess);
        }

        [Fact]
        public async Task SecureStorageRejectsBaseAndEndedSessionsAndSeparatesPublicFromNamedPublic()
        {
            using var folder = new SecureFolder();
            using var storage = new SecureNoteStorage(folder.Paths);
            using var plain = new NotepadSession(Alice);
            await Assert.ThrowsAsync<ArgumentException>(() => storage.ListAsync(plain, Token));
            using var shared = await RegisterAsync(folder.Accounts, UserId.Public);
            using var named = await RegisterAsync(folder.Accounts, new UserId("public"));
            var sharedKey = new NoteKey(shared.User, "same");
            var namedKey = new NoteKey(named.User, "same");
            Assert.True((await storage.CreateAsync(shared, sharedKey, new("shared", ""), Token)).IsSuccess);
            Assert.True((await storage.CreateAsync(named, namedKey, new("named", ""), Token)).IsSuccess);
            Assert.True((await storage.ListAsync(shared, Token)).HasValue(out var list));
            Assert.Equal(sharedKey, Assert.Single(list).Key);
            await Assert.ThrowsAsync<ArgumentException>(() => storage.LoadAsync(shared, namedKey, Token));
            shared.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.ListAsync(shared, Token));
        }

        [Fact]
        public async Task CorruptNoteIsListedAsUnreadableAndCanBeDeletedWithoutOverwriting()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            using var storage = new SecureNoteStorage(folder.Paths);
            Assert.True((await storage.CreateAsync(session, Key, new("original", "kept"), Token)).IsSuccess);
            var bytes = await File.ReadAllBytesAsync(folder.NotePath(Key), Token);
            bytes[^1] ^= 1;
            await File.WriteAllBytesAsync(folder.NotePath(Key), bytes, Token);
            storage.ClearAndDispose().ThrowIfError();
            Assert.True((await storage.ListAsync(session, Token)).HasValue(out var list));
            Assert.False(Assert.Single(list).Title.IsSuccess);
            Assert.False((await storage.LoadAsync(session, Key, Token)).IsSuccess);
            Assert.True((await storage.DeleteAsync(session, Key, Token)).IsSuccess);
            Assert.False(File.Exists(folder.NotePath(Key)));
        }

        [Fact]
        public async Task EncryptionFailureKeepsPersistedBytes()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            using var storage = new SecureNoteStorage(folder.Paths);
            var original = new NoteContent("original", "kept");
            Assert.True((await storage.CreateAsync(session, Key, original, Token)).IsSuccess);
            var bytes = await File.ReadAllBytesAsync(folder.NotePath(Key), Token);

            var result = await storage.UpdateAsync(session, Key, new NoteContent("\ud800", "invalid UTF-16"), Token);

            Assert.False(result.IsSuccess);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(folder.NotePath(Key), Token));
            Assert.True((await storage.LoadAsync(session, Key, Token)).HasValue(out var kept));
            Assert.Equal(original.Title, kept.Title);
            Assert.Equal(original.Text, kept.Text);
            Assert.Same(original, kept);
        }

        [Fact]
        public async Task SecureStartUsesDerivedInputAndCommonEndReleasesKey()
        {
            using var folder = new SecureFolder();
            var terminal = new CursorTestTerminal();
            var reaction = new SecureSessionReaction(terminal.Output, folder.Accounts, terminal.State);
            using var state = new NotepadState();
            using var input = new SecureSessionRequest(Alice, new SecretPassword("test-password"), new SecretPassword("test-password"));
            var errors = new NotepadTestEnvironment.Errors();
            var cancellation = new NotepadTestEnvironment.Cancellation();
            var operation = new NotepadTestEnvironment.Input();
            operation.Requests.Enqueue(input);
            using var context = new FlowContext().With(state);
            Assert.False((await new StartSession(operation, reaction, errors, cancellation).ExecuteAsync(context)).HasException);
            Assert.True(input.Password.IsDisposed);
            Assert.True(input.Confirmation!.IsDisposed);
            var session = Assert.IsType<SecureSession>(state.Session);
            using var storage = new SecureNoteStorage(folder.Paths);
            await storage.CreateAsync(session, Key, new("title", "body"), Token);
            Assert.True(storage.Get(Key).HasValue(out var entry));
            Assert.NotNull(entry.Value);

            var end = await new EndSession(storage, reaction, errors, cancellation).ExecuteAsync(context);

            Assert.False(end.HasException);
            Assert.True(session.IsEnded);
            Assert.Throws<ObjectDisposedException>(() => _ = session.MasterKey.Length);
            Assert.Null(state.Session);
            Assert.Null(entry.Value);
            Assert.Empty(storage);
        }

        [Fact]
        public async Task SecureCacheRequiresValidSessionAndRetainsContentOnlyUntilClear()
        {
            using var folder = new SecureFolder();
            using var session = await RegisterAsync(folder.Accounts, Alice);
            using var storage = new SecureNoteStorage(folder.Paths);
            var content = new NoteContent("confirmed", "body");
            Assert.True((await storage.CreateAsync(session, Key, content, Token)).IsSuccess);
            // キャッシュがあれば、セッション中はファイルの再復号を行わない。
            await File.WriteAllBytesAsync(folder.NotePath(Key), [0xff], Token);
            Assert.True((await storage.LoadAsync(session, Key, Token)).HasValue(out var cached));
            Assert.Same(content, cached);
            Assert.True((await storage.ListAsync(session, Token)).HasValue(out var notes));
            Assert.True(Assert.Single(notes).Title.HasValue(out var title));
            Assert.Equal(content.Title, title);
            using var plain = new NotepadSession(Alice);
            await Assert.ThrowsAsync<ArgumentException>(() => storage.LoadAsync(plain, Key, Token));
            session.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.LoadAsync(session, Key, Token));

            storage.ClearAndDispose().ThrowIfError();
            using var request = new SecureSessionRequest(Alice, new SecretPassword("test-password"));
            Assert.True((await folder.Accounts.OpenAsync(request, Token)).HasValue(out var reopened));
            using var reopenedSession = reopened;
            Assert.False((await storage.LoadAsync(reopened, Key, Token)).IsSuccess);
        }

        [Fact]
        public async Task MaskedInputSupportsBackspaceAndDoesNotPrintPassword()
        {
            using var folder = new SecureFolder();
            var terminal = new CursorTestTerminal();
            terminal.Keys.Lines.Enqueue("alice");
            terminal.Type("s3cret-Zx"); terminal.Enqueue(ConsoleKey.Backspace); terminal.Type("9"); terminal.Enqueue(ConsoleKey.Enter);
            terminal.Type("s3cret-Z9"); terminal.Enqueue(ConsoleKey.Enter);
            var operation = new SecureSessionOperation(terminal.Keys, terminal.Output, terminal.Keys, terminal.Environment, folder.Accounts);

            using var input = await operation.ReadSessionRequestAsync(Token);

            var secure = Assert.IsType<SecureSessionRequest>(input);
            Assert.True(secure.IsRegistration);
            Assert.Equal("s3cret-Z9", new string(secure.Password.Value));
            Assert.Equal("s3cret-Z9", new string(secure.Confirmation!.Value));
            var output = string.Join("", terminal.Output.AllWrites);
            Assert.Contains("*", output);
            Assert.DoesNotContain("s3cret", output, StringComparison.Ordinal);
            input.Dispose();
            Assert.True(secure.Password.IsDisposed);
            Assert.True(secure.Confirmation.IsDisposed);
        }

        [Theory]
        [InlineData("alice\nfirst\nsecond\n/exit\n", "Passwords do not match")]
        [InlineData("alice\nfirst\n", "Goodbye!")]
        public async Task MismatchOrEofDuringConfirmationCreatesNoAccount(string input, string message)
        {
            using var folder = new SecureFolder();
            var result = await RunAsync(folder.Root, input);
            Assert.Equal(0, result.Code);
            Assert.Contains(message, result.Output);
            Assert.False(File.Exists(folder.AccountPath(Alice)));
        }

        [Fact]
        public async Task SecureProcessRunsCrudRestartWrongPasswordAndUserSwitching()
        {
            using var folder = new SecureFolder();
            var first = await RunAsync(folder.Root, "alice\ntest-password\ntest-password\ncreate\nnote\n/title 秘密タイトル😀\n/text secret body\n/save\nswitch\nbob\nother-password\nother-password\nlist\n\nexit\n");
            Assert.Equal(0, first.Code);
            Assert.Contains("Saved: note", first.Output);
            Assert.Contains("No notes available.", first.Output);
            var bytes = await File.ReadAllBytesAsync(folder.NotePath(Key), Token);
            Assert.DoesNotContain("secret body", Encoding.UTF8.GetString(bytes));
            var accountBefore = await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token);
            var wrong = await RunAsync(folder.Root, "alice\nwrong-password\n/exit\n");
            Assert.Equal(0, wrong.Code);
            Assert.Contains("Incorrect password", wrong.Output);
            Assert.DoesNotContain("Logged in:", wrong.Output);
            Assert.Equal(bytes, await File.ReadAllBytesAsync(folder.NotePath(Key), Token));
            Assert.Equal(accountBefore, await File.ReadAllBytesAsync(folder.AccountPath(Alice), Token));
            var second = await RunAsync(folder.Root, "alice\ntest-password\nlist\n\nedit\nnote\n/title updated\n/save\ndelete\nnote\nyes\nexit\n");
            Assert.Equal(0, second.Code);
            Assert.Contains("秘密タイトル😀", second.Output);
            Assert.Contains("Deleted: note", second.Output);
            Assert.False(File.Exists(folder.NotePath(Key)));
        }

        [Theory]
        [InlineData("--line", 0)]
        [InlineData("--auto", 0)]
        [InlineData("--cursor", 2)]
        [InlineData("--unknown", 2)]
        public async Task SecureProcessUsesSharedUiOptionsAndItsOwnUsageName(string argument, int exitCode)
        {
            using var folder = new SecureFolder();

            var result = await RunAsync(folder.Root, "", argument);

            Assert.Equal(exitCode, result.Code);
            Assert.Contains(exitCode == 0 ? "Secure user ID" : argument == "--cursor" ? "interactive terminal" : "Usage: Notepad.Secure", result.Output);
        }

        private static async Task<SecureSession> RegisterAsync(SecureAccounts accounts, UserId user)
        {
            using var request = new SecureSessionRequest(user, new SecretPassword("test-password"), new SecretPassword("test-password"));
            var opened = await accounts.OpenAsync(request, Token);
            Assert.True(opened.HasValue(out var session), opened.Error?.ToString());
            return session;
        }

        private static async Task<(int Code, string Output)> RunAsync(string root, string text, params string[] arguments)
        {
            var start = new ProcessStartInfo("dotnet")
            {
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false), StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8, UseShellExecute = false, CreateNoWindow = true
            };
            start.ArgumentList.Add(typeof(SecureAccounts).Assembly.Location);
            if (arguments.Length == 0) start.ArgumentList.Add("--line");
            else foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["INTERACTIONFLOW_NOTEPAD_ROOT"] = root;
            using var process = Process.Start(start)!;
            var output = process.StandardOutput.ReadToEndAsync(Token);
            var error = process.StandardError.ReadToEndAsync(Token);
            try
            {
                await process.StandardInput.WriteAsync(text.AsMemory(), Token);
                process.StandardInput.Close();
                await process.WaitForExitAsync(Token).WaitAsync(TimeSpan.FromSeconds(30), Token);
                return (process.ExitCode, await output + await error);
            }
            finally
            {
                if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
            }
        }

        private sealed class SecureFolder : IDisposable
        {
            public string Root { get; } = Path.Combine(Path.GetTempPath(), "InteractionFlow-Secure-" + Guid.NewGuid().ToString("N"));
            public SecurePaths Paths { get; }
            public SecureAccounts Accounts { get; }
            public SecureFolder()
            {
                Directory.CreateDirectory(Root);
                Paths = new SecurePaths(Root);
                Accounts = new SecureAccounts(new CredentialFiles(new CredentialSerializer(), Paths), Paths);
            }
            public string AccountPath(UserId user) => Path.Combine(Paths.AccountsRoot, NoteFiles.GetUserDirectoryName(user) + ".account");
            public string NotePath(NoteKey key) => Path.Combine(Paths.GetNoteDirectory(key.User), "note-" + key.Id + ".note");
            public void Dispose() => Directory.Delete(Root, recursive: true);
        }
    }
}
