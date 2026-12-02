using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using System;
using System.IO;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>通常版と分離した保存先を起動時に確定します。</summary>
    public sealed class SecurePaths
    {
        /// <summary>暗号化ノートの保存先です。</summary>
        public string NotesRoot { get; }
        /// <summary>認証情報の保存先です。</summary>
        public string AccountsRoot { get; }
        /// <summary>指定先または環境変数・作業ディレクトリを基準に、絶対パスへ変換します。</summary>
        public SecurePaths(string? root = null)
        {
            var full = Path.GetFullPath(root ?? Environment.GetEnvironmentVariable("INTERACTIONFLOW_NOTEPAD_ROOT")
                ?? Path.Combine(Environment.CurrentDirectory, "NotepadData-v3"));
            NotesRoot = Path.Combine(full, "secure");
            AccountsRoot = Path.Combine(full, "secure-accounts");
        }
        /// <summary>一人のユーザーのノートディレクトリを取得します。</summary>
        public string GetNoteDirectory(UserId user) => Path.Combine(NotesRoot, NoteFiles.GetUserDirectoryName(user));
    }
}
