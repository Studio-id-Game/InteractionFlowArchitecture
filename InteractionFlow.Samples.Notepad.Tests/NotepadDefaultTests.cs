using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Default.Builders;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.Notepad.Tests
{
    public sealed class NotepadDefaultTests
    {
        private static readonly UserId Alice = new("alice");
        private static readonly NoteKey Key = new(Alice, "note");

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ConsoleProfileResolvesMatchingUiAndSharesConsoleDependencies(bool cursor)
        {
            var builder = new ScopeBuilder();
            builder.Apply(new NotepadConsoleProfile(cursor));
            using var scope = builder.BuildScope();

            var operation = scope.GetRequiredService<IMenuOperation>();
            var reaction = scope.GetRequiredService<IMenuReaction>();

            var noteOperation = scope.GetRequiredService<INoteOperation>();
            var noteReaction = scope.GetRequiredService<INoteReaction>();
            var output = scope.GetRequiredService<IConsoleOutputPort>();
            Assert.Contains(output, operation.Dependency.ToArray());
            Assert.Contains(output, reaction.Dependency.ToArray());
            if (cursor)
            {
                Assert.IsType<CursorNotepadOperation>(operation);
                Assert.IsType<CursorNotepadReaction>(reaction);
                Assert.IsType<CursorNotepadOperation>(noteOperation);
                Assert.IsType<CursorNotepadReaction>(noteReaction);
                var frame = scope.GetRequiredService<CursorConsoleFrame>();
                Assert.Contains(frame, noteOperation.Dependency.ToArray());
                Assert.Contains(frame, noteReaction.Dependency.ToArray());
            }
            else
            {
                Assert.IsType<ConsoleNotepadOperation>(operation);
                Assert.IsType<ConsoleNotepadReaction>(reaction);
                Assert.IsType<ConsoleNotepadOperation>(noteOperation);
                Assert.IsType<ConsoleNotepadReaction>(noteReaction);
            }
        }

        [Fact]
        public async Task SerializerRoundTripsUnicodeAndLeavesBorrowedStreamsOpen()
        {
            var serializer = new NoteTextSerializer();
            using var stream = new MemoryStream();
            var content = new NoteContent("日本語😀", "本文\n.\nlast\n");
            var serialized = await serializer.Serialize(content, stream);
            Assert.True(serialized.IsSuccess);
            Assert.True(stream.CanWrite);
            stream.Position = 0;
            var loaded = await serializer.Deserialize(stream, new NoteContent("", ""));
            Assert.True(loaded.HasValue(out var result));
            Assert.Equal(content.Title, result.Title);
            Assert.Equal(content.Text, result.Text);
            Assert.True(stream.CanRead);
        }

        [Theory]
        [InlineData("no separator")]
        [InlineData("abc", true)]
        public async Task MalformedContentIsReportedWithoutCreatingAnEmptyNote(string text, bool longTitle = false)
        {
            if (longTitle) text = new string('a', 201) + "\ntext";
            var loaded = await new NoteTextSerializer().Deserialize(text, new NoteContent("old", "old"));
            Assert.False(loaded.IsSuccess);
        }

        [Fact]
        public async Task StorageDistinguishesPublicAndNamedPublicAndKeepsPersistenceAfterClear()
        {
            using var folder = new TestFolder();
            var files = new NoteFiles(new NoteTextSerializer(), folder.Path);
            using var storage = new FileNoteStorage(files);
            using var shared = new NotepadSession(UserId.Public);
            using var named = new NotepadSession(new UserId("public"));
            var sharedKey = new NoteKey(shared.User, "same");
            var namedKey = new NoteKey(named.User, "same");
            Assert.True((await storage.CreateAsync(shared, sharedKey, new("shared", ""), TestContext.Current.CancellationToken)).IsSuccess);
            Assert.True((await storage.CreateAsync(named, namedKey, new("named", ""), TestContext.Current.CancellationToken)).IsSuccess);
            Assert.True(storage.Get(sharedKey).HasValue(out var entry));
            Assert.NotNull(entry.Value);
            storage.ClearAndDispose().ThrowIfError();
            Assert.Null(entry.Value);
            Assert.Empty(storage);
            var listed = await storage.ListAsync(shared, TestContext.Current.CancellationToken);
            Assert.True(listed.HasValue(out var list));
            Assert.Equal(sharedKey, Assert.Single(list).Key);
            Assert.True((await storage.LoadAsync(named, namedKey, TestContext.Current.CancellationToken)).HasValue(out var note));
            Assert.Equal("named", note.Title);
        }

        [Fact]
        public async Task DuplicateCreateAndMissingUpdateDoNotOverwriteOrCreateData()
        {
            using var folder = new TestFolder();
            using var storage = new FileNoteStorage(new NoteFiles(new NoteTextSerializer(), folder.Path));
            using var session = new NotepadSession(Alice);
            var original = new NoteContent("original", "kept");
            Assert.True((await storage.CreateAsync(session, Key, original, TestContext.Current.CancellationToken)).IsSuccess);
            Assert.False((await storage.CreateAsync(session, Key, new("duplicate", ""), TestContext.Current.CancellationToken)).IsSuccess);
            Assert.False((await storage.UpdateAsync(session, new(Alice, "missing"), new("new", ""), TestContext.Current.CancellationToken)).IsSuccess);
            Assert.True((await storage.LoadAsync(session, Key, TestContext.Current.CancellationToken)).HasValue(out var loaded));
            Assert.Equal("original", loaded.Title);
            Assert.True((await storage.ExistsAsync(session, new(Alice, "missing"), TestContext.Current.CancellationToken)).HasValue(out var exists));
            Assert.False(exists);
        }

        [Fact]
        public async Task SerializationFailureKeepsExistingBytesAndDoesNotPublishNewFiles()
        {
            using var folder = new TestFolder();
            var serializer = new ControlledSerializer();
            using var storage = new FileNoteStorage(new NoteFiles(serializer, folder.Path));
            using var session = new NotepadSession(Alice);
            var original = new NoteContent("original", "kept");
            Assert.True((await storage.CreateAsync(session, Key, original, TestContext.Current.CancellationToken)).IsSuccess);
            var path = System.IO.Path.Combine(folder.Path, "user-alice", "note-note.note");
            var before = await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken);
            serializer.Fail = true;

            var updated = await storage.UpdateAsync(session, Key, new("candidate", "changed"), TestContext.Current.CancellationToken);
            var created = await storage.CreateAsync(session, new(Alice, "new"), new("new", ""), TestContext.Current.CancellationToken);

            Assert.False(updated.IsSuccess);
            Assert.False(created.IsSuccess);
            Assert.Equal(before, await File.ReadAllBytesAsync(path, TestContext.Current.CancellationToken));
            Assert.True((await storage.LoadAsync(session, Key, TestContext.Current.CancellationToken)).HasValue(out var kept));
            Assert.Equal(original.Title, kept.Title);
            Assert.Equal(original.Text, kept.Text);
            Assert.Same(original, kept);
            Assert.Single(Directory.GetFiles(folder.Path, "*", SearchOption.AllDirectories));
        }

        [Fact]
        public async Task UnreadableDataRemainsVisibleAndCanBeDeletedWithoutLoadingIt()
        {
            using var folder = new TestFolder();
            Directory.CreateDirectory(System.IO.Path.Combine(folder.Path, "user-alice"));
            var path = System.IO.Path.Combine(folder.Path, "user-alice", "note-note.note");
            await File.WriteAllBytesAsync(path, [0xff, 0xff], TestContext.Current.CancellationToken);
            using var storage = new FileNoteStorage(new NoteFiles(new NoteTextSerializer(), folder.Path));
            using var session = new NotepadSession(Alice);
            var listed = await storage.ListAsync(session, TestContext.Current.CancellationToken);
            Assert.True(listed.HasValue(out var notes));
            Assert.False(Assert.Single(notes).Title.IsSuccess);
            Assert.False((await storage.LoadAsync(session, Key, TestContext.Current.CancellationToken)).IsSuccess);
            Assert.True((await storage.DeleteAsync(session, Key, TestContext.Current.CancellationToken)).IsSuccess);
            Assert.False(File.Exists(path));
        }

        [Fact]
        public async Task DirectoryAtFilePathIsAFailureRatherThanAnAbsentNote()
        {
            using var folder = new TestFolder();
            Directory.CreateDirectory(System.IO.Path.Combine(folder.Path, "user-alice", "note-note.note"));
            using var storage = new FileNoteStorage(new NoteFiles(new NoteTextSerializer(), folder.Path));
            using var session = new NotepadSession(Alice);
            Assert.False((await storage.ExistsAsync(session, Key, TestContext.Current.CancellationToken)).IsSuccess);
            Assert.False((await storage.CreateAsync(session, Key, new("", ""), TestContext.Current.CancellationToken)).IsSuccess);
        }

        [Fact]
        public async Task InvalidSessionAndPreCancelledWriteDoNotCreateFiles()
        {
            using var folder = new TestFolder();
            using var storage = new FileNoteStorage(new NoteFiles(new NoteTextSerializer(), folder.Path));
            using var session = new NotepadSession(Alice);
            await Assert.ThrowsAsync<ArgumentException>(() => storage.CreateAsync(session, new(UserId.Public, "note"), new("", ""), TestContext.Current.CancellationToken));
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            cancellation.Cancel();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => storage.CreateAsync(session, Key, new("", ""), cancellation.Token));
            session.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => storage.ListAsync(session, TestContext.Current.CancellationToken));
            Assert.Empty(Directory.GetFileSystemEntries(folder.Path));
        }

        [Fact]
        public async Task CancellationDuringUninterruptibleSaveDoesNotTurnCommittedWriteIntoFailure()
        {
            using var folder = new TestFolder();
            using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            var serializer = new ControlledSerializer { DuringSerialize = cancellation.Cancel };
            using var storage = new FileNoteStorage(new NoteFiles(serializer, folder.Path));
            using var session = new NotepadSession(Alice);
            var content = new NoteContent("saved", "committed");

            var saved = await storage.CreateAsync(session, Key, content, cancellation.Token);

            Assert.True(cancellation.IsCancellationRequested);
            Assert.True(saved.IsSuccess);
            Assert.True((await storage.LoadAsync(session, Key, TestContext.Current.CancellationToken)).HasValue(out var loaded));
            Assert.Equal(content.Title, loaded.Title);
            Assert.Equal(content.Text, loaded.Text);
        }

        [Fact]
        public async Task LoadAndListReuseSessionCacheAndReloadAfterClear()
        {
            using var folder = new TestFolder();
            var serializer = new ControlledSerializer();
            var files = new NoteFiles(serializer, folder.Path);
            using var storage = new FileNoteStorage(files);
            using var session = new NotepadSession(Alice);
            var token = TestContext.Current.CancellationToken;
            Assert.True((await storage.CreateAsync(session, Key, new("before", "old body"), token)).IsSuccess);
            storage.ClearAndDispose().ThrowIfError();
            Assert.True(storage.GetOrCreate(Key).HasValue(out var entry));
            Assert.Null(entry.Value);
            Assert.True((await storage.LoadAsync(session, Key, token)).HasValue(out var before));
            Assert.Equal("before", before.Title);
            Assert.Equal(1, serializer.Loads);
            Assert.Same(before, entry.Value);

            Assert.True((await files.Save(Key, new NoteContent("after", "new body"))).IsSuccess);
            Assert.True((await storage.LoadAsync(session, Key, token)).HasValue(out var cached));
            Assert.Same(before, cached);
            Assert.True((await storage.ListAsync(session, token)).HasValue(out var cachedList));
            Assert.True(Assert.Single(cachedList).Title.HasValue(out var cachedTitle));
            Assert.Equal("before", cachedTitle);
            Assert.Equal(1, serializer.Loads);
            storage.ClearAndDispose().ThrowIfError();
            Assert.Null(entry.Value);

            Assert.True((await storage.LoadAsync(session, Key, token)).HasValue(out var after));
            Assert.Equal("after", after.Title);
            Assert.Equal("new body", after.Text);
            Assert.True((await storage.ListAsync(session, token)).HasValue(out var notes));
            Assert.True(Assert.Single(notes).Title.HasValue(out var title));
            Assert.Equal("after", title);
            Assert.Equal(2, serializer.Loads);
        }

        [Fact]
        public async Task FailedLoadCanBeRetriedAndSuccessfulUpdateAndDeleteKeepCacheConsistent()
        {
            using var folder = new TestFolder();
            var files = new NoteFiles(new NoteTextSerializer(), folder.Path);
            using var storage = new FileNoteStorage(files);
            using var session = new NotepadSession(Alice);
            var token = TestContext.Current.CancellationToken;
            Assert.False((await storage.LoadAsync(session, Key, token)).IsSuccess);
            Assert.True(storage.Get(Key).HasValue(out var entry));
            Assert.Null(entry.Value);
            Assert.True((await files.Save(Key, new NoteContent("initial", "body"))).IsSuccess);
            Assert.True((await storage.LoadAsync(session, Key, token)).IsSuccess);
            var updated = new NoteContent("updated", "changed");

            Assert.True((await storage.UpdateAsync(session, Key, updated, token)).IsSuccess);

            Assert.Same(updated, entry.Value);
            Assert.True((await storage.LoadAsync(session, Key, token)).HasValue(out var cached));
            Assert.Same(updated, cached);
            Assert.True((await storage.DeleteAsync(session, Key, token)).IsSuccess);
            Assert.Null(entry.Value);
            Assert.False(storage.ContainsKey(Key));
            Assert.False((await storage.LoadAsync(session, Key, token)).IsSuccess);
        }

        [Fact]
        public async Task DefaultProcessRunsCrudRestartAndUserSwitchingWithUnicodeInput()
        {
            using var folder = new TestFolder();
            var first = await RunAsync(folder.Path,
                "alice\ncreate\nnote\n/title 日本語😀\n/text\n本文\n..\nsecond\n.\n/save\nedit\nnote\n/title changed\n/save\nlist\n\nswitch\n\nlist\n\nexit\n");
            Assert.Equal(0, first.ExitCode);
            Assert.Contains("Saved: note", first.Output);
            Assert.Contains("No notes available.", first.Output);
            var path = System.IO.Path.Combine(folder.Path, "default", "user-alice", "note-note.note");
            Assert.Equal("changed\n本文\n.\nsecond", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));

            var second = await RunAsync(folder.Path, "alice\nlist\n\ndelete\nnote\nyes\nexit\n");
            Assert.Equal(0, second.ExitCode);
            Assert.Contains("note: changed", second.Output);
            Assert.Contains("Deleted: note", second.Output);
            Assert.False(File.Exists(path));
        }

        [Fact]
        public async Task EofDuringBodyDiscardsDraftAndExitsWithoutSaving()
        {
            using var folder = new TestFolder();
            var result = await RunAsync(folder.Path, "alice\ncreate\nnote\n/title draft\n/text\nunsaved\n");
            Assert.Equal(0, result.ExitCode);
            Assert.Contains("Draft discarded.", result.Output);
            Assert.Empty(Directory.GetFiles(folder.Path, "*.note", SearchOption.AllDirectories));
        }

        [Theory]
        [InlineData("--line", 0)]
        [InlineData("--auto", 0)]
        [InlineData("--cursor", 2)]
        [InlineData("--unknown", 2)]
        public async Task ProcessSelectsTheRequestedUiAndRejectsCursorOnRedirectedStreams(string argument, int exitCode)
        {
            using var folder = new TestFolder();
            var result = await RunAsync(folder.Path, "", argument);
            Assert.Equal(exitCode, result.ExitCode);
            Assert.Contains(exitCode == 0 ? "User ID" : argument == "--cursor" ? "interactive terminal" : "Usage:", result.Output);
        }

        private static async Task<(int ExitCode, string Output)> RunAsync(string root, string input, params string[] arguments)
        {
            var assembly = typeof(NoteFiles).Assembly.Location;
            var start = new ProcessStartInfo("dotnet")
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardInputEncoding = new UTF8Encoding(false),
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            start.ArgumentList.Add(assembly);
            foreach (var argument in arguments) start.ArgumentList.Add(argument);
            start.Environment["INTERACTIONFLOW_NOTEPAD_ROOT"] = root;
            using var process = Process.Start(start)!;
            var stdout = process.StandardOutput.ReadToEndAsync(TestContext.Current.CancellationToken);
            var stderr = process.StandardError.ReadToEndAsync(TestContext.Current.CancellationToken);
            try
            {
                await process.StandardInput.WriteAsync(input.AsMemory(), TestContext.Current.CancellationToken);
                process.StandardInput.Close();
                await process.WaitForExitAsync(TestContext.Current.CancellationToken).WaitAsync(TimeSpan.FromSeconds(30), TestContext.Current.CancellationToken);
                return (process.ExitCode, await stdout + await stderr);
            }
            finally
            {
                if (!process.HasExited) { process.Kill(entireProcessTree: true); await process.WaitForExitAsync(); }
            }
        }

        private sealed class TestFolder : IDisposable
        {
            public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "InteractionFlow-Notepad-" + Guid.NewGuid().ToString("N"));
            public TestFolder() => Directory.CreateDirectory(Path);
            public void Dispose() => Directory.Delete(Path, recursive: true);
        }

        private sealed class ControlledSerializer : InteractionFlow.Standard.SerializationSystem.Externals.StreamSerializer<NoteContent>
        {
            private readonly NoteTextSerializer serializer = new();
            public bool Fail { get; set; }
            public int Loads { get; private set; }
            public Action? DuringSerialize { get; init; }
            public override async Task<Result<Stream>> Serialize(Result<NoteContent> value, Result<Stream> data)
            {
                DuringSerialize?.Invoke();
                if (Fail)
                {
                    if (data.HasValue(out var stream)) await stream.WriteAsync(new byte[] { 1, 2, 3 });
                    return new IOException("serialization failed after partial write");
                }
                return await serializer.Serialize(value, data);
            }
            public override Task<Result<NoteContent>> Deserialize(Result<Stream> data, Result<NoteContent> value)
            {
                Loads++;
                return serializer.Deserialize(data, value);
            }
        }
    }
}
