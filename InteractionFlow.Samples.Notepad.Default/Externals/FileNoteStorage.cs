using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Standard.FileSystem.Externals;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>通常版の保存先とテキスト変換を、共通のノート保存処理へ接続します。</summary>
    public sealed class FileNoteStorage(NoteFiles files) : FileNoteStorageBase(files)
    {
        /// <summary>通常版の永続化実装を返します。</summary>
        protected override FilePersistence<NoteKey, NoteContent> GetFiles(NotepadSession session) => files;
    }
}
