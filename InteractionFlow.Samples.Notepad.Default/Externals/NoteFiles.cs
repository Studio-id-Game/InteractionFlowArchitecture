using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Standard.FileSystem.Externals;
using System;
using System.IO;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>ノートの識別値とパスを変換し、Standardの一時ファイル保存へ接続します。</summary>
    public sealed class NoteFiles : FilePersistence<NoteKey, NoteContent>
    {
        private readonly string root;
        /// <summary>明示した保存先、または環境変数・作業ディレクトリ配下の保存先を生成時に確定します。保存時までディレクトリを作成しません。</summary>
        public NoteFiles(ISerializerPort<Stream, NoteContent> serializer, string? root = null)
            : base(serializer, ".note")
        {
            this.root = Path.GetFullPath(root ?? Path.Combine(Environment.GetEnvironmentVariable("INTERACTIONFLOW_NOTEPAD_ROOT")
                ?? Path.Combine(Environment.CurrentDirectory, "NotepadData-v3"), "default"));
        }

        /// <summary>生成時に確定した絶対パスを返します。</summary>
        public override string GetCurrentRootPath() => root;

        /// <summary>Publicと名前付きpublicを別のディレクトリへ割り当てます。</summary>
        protected override string GetRelativePathWithoutExtension(NoteKey id)
            => GetUserDirectoryName(id.User) + "/note-" + id.Id;

        /// <summary>Publicと名前付きユーザーを混同しない、保存用のディレクトリ名を取得します。</summary>
        public static string GetUserDirectoryName(UserId user) => user.IsPublic ? "public" : "user-" + user.Name;

        /// <summary>正規形のファイル名だけを識別値へ復元します。</summary>
        protected override NoteKey GetIdFromRelativePathWithoutExtension(string relativePath)
        {
            var parts = relativePath.Replace('\\', '/').Split('/');
            if (parts.Length != 2 || !parts[1].StartsWith("note-", StringComparison.Ordinal))
                throw new FormatException("Invalid note path.");
            var user = parts[0] == "public" ? UserId.Public
                : parts[0].StartsWith("user-", StringComparison.Ordinal) ? new UserId(parts[0][5..])
                : throw new FormatException("Invalid user directory.");
            var key = new NoteKey(user, parts[1][5..]);
            if (GetRelativePathWithoutExtension(key) != relativePath.Replace('\\', '/'))
                throw new FormatException("Non-canonical note path.");
            return key;
        }
    }
}
