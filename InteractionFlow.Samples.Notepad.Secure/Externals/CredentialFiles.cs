using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Externals;
using InteractionFlow.Samples.Notepad.Secure.Entities;
using InteractionFlow.Standard.FileSystem.Externals;
using System;

namespace InteractionFlow.Samples.Notepad.Secure.Externals
{
    /// <summary>通常版・ノートとは別の保存先で、認証情報を永続化します。</summary>
    public sealed class CredentialFiles(CredentialSerializer serializer, SecurePaths paths)
        : FilePersistence<UserId, CredentialData>(serializer, ".account")
    {
        /// <summary>起動時に確定した認証情報の保存先です。</summary>
        public override string GetCurrentRootPath() => paths.AccountsRoot;
        /// <summary>Publicと名前付きユーザーを分離します。</summary>
        protected override string GetRelativePathWithoutExtension(UserId id) => NoteFiles.GetUserDirectoryName(id);
        /// <summary>認証情報のファイル名をユーザーIDへ変換します。</summary>
        protected override UserId GetIdFromRelativePathWithoutExtension(string path)
            => path == "public" ? UserId.Public : path.StartsWith("user-", StringComparison.Ordinal)
                ? new UserId(path[5..]) : throw new FormatException("Invalid account path.");
    }
}
