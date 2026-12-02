using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.FileSystem.Externals;
using System;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>共通のEntry管理を再利用し、認証済みセッションに対応する暗号化保存へ接続します。</summary>
    public sealed class SecureNoteStorage(SecurePaths paths) : FileNoteStorageBase
    {
        /// <summary>通常セッションを拒否し、現在の認証済みセッションだけに結び付いた変換処理を作ります。</summary>
        protected override FilePersistence<NoteKey, NoteContent> GetFiles(NotepadSession session)
        {
            if (session is not SecureSession secure) throw new ArgumentException("Secure storage requires a SecureSession.", nameof(session));
            secure.EnsureActive();
            return new NoteFiles(new EncryptedNoteSerializer(secure), paths.NotesRoot);
        }
    }
}
