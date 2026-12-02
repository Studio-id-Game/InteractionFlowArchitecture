using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>認証情報の存在・登録・検証を担当します。鍵は返すセッションへだけ渡し、内部に保持しません。</summary>
    public sealed class SecureAccounts(CredentialFiles files, SecurePaths paths) : IFlowSubNode
    {
        /// <summary>認証情報の永続化への依存です。</summary>
        public ReadOnlyMemory<IDependencyNode> Dependency => new IDependencyNode[] { files };

        /// <summary>明確な不在だけをfalseで返します。アクセス不能を新規登録へ読み替えません。</summary>
        public async Task<Result<bool>> ExistsAsync(UserId user, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var exists = await files.Exists(user);
            if (exists.IsSuccess) return true;
            if (exists.Error!.InnerException is not (FileNotFoundException or DirectoryNotFoundException)) return exists.Error;
            try { _ = File.GetAttributes(Path.GetPathRoot(paths.AccountsRoot)!); return false; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return error; }
        }

        /// <summary>新規登録または既存認証に成功した場合だけ鍵を持つセッションを返します。失敗時は既存の認証情報を保存しません。</summary>
        public async Task<Result<SecureSession>> OpenAsync(SecureSessionRequest request, CancellationToken token)
        {
            if (request.IsDisposed) throw new ObjectDisposedException(nameof(SecureSessionRequest));
            var user = request.User!;
            var existence = await ExistsAsync(user, token);
            if (!existence.HasValue(out var exists)) return existence.Error!;
            if (request.IsRegistration == exists)
                return new InvalidOperationException("Account state changed. Please select the user again.");
            byte[]? master = null;
            try
            {
                if (request.IsRegistration)
                {
                    if (!CryptographicOperations.FixedTimeEquals(MemoryMarshal.AsBytes(request.Password.Value),
                        MemoryMarshal.AsBytes(request.Confirmation!.Value)))
                        return new InvalidOperationException("Passwords do not match.");
                    var orphaned = HasNoteData(user);
                    if (!orphaned.HasValue(out var hasNotes)) return orphaned.Error!;
                    if (hasNotes) return new InvalidOperationException("Account file is missing but note data exists. Restore the account file.");
                    var salt = RandomNumberGenerator.GetBytes(16);
                    master = SecureKeyDerivation.Master(request.Password, salt);
                    var verifier = SecureKeyDerivation.Verifier(master, user);
                    var credential = new CredentialData(salt, verifier);
                    CryptographicOperations.ZeroMemory(verifier);
                    token.ThrowIfCancellationRequested();
                    var saved = await files.Save(user, credential);
                    if (!saved.IsSuccess) return saved.Error!;
                }
                else
                {
                    var loaded = await files.Load(user, new InvalidOperationException("No credential cache."));
                    if (!loaded.HasValue(out var credential)) return loaded.Error!;
                    token.ThrowIfCancellationRequested();
                    master = SecureKeyDerivation.Master(request.Password, credential.Salt);
                    var verifier = SecureKeyDerivation.Verifier(master, user);
                    try
                    {
                        if (!CryptographicOperations.FixedTimeEquals(verifier, credential.Verifier.Span))
                            return new InvalidOperationException("Incorrect password.");
                    }
                    finally { CryptographicOperations.ZeroMemory(verifier); }
                    token.ThrowIfCancellationRequested();
                }
                return new SecureSession(user, master);
            }
            finally { if (master != null) CryptographicOperations.ZeroMemory(master); }
        }

        private Result<bool> HasNoteData(UserId user)
        {
            var directory = paths.GetNoteDirectory(user);
            try
            {
                if ((File.GetAttributes(directory) & FileAttributes.Directory) == 0)
                    return new IOException("Expected a note directory.");
                return Directory.EnumerateFileSystemEntries(directory).Any();
            }
            catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
            {
                try { _ = File.GetAttributes(Path.GetPathRoot(directory)!); return false; }
                catch (Exception volumeError) when (volumeError is IOException or UnauthorizedAccessException) { return volumeError; }
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { return error; }
        }
    }
}
