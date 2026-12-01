using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>保存パスに依存せず、ユーザーとノートIDで対象を識別します。</summary>
    public sealed class NoteKey : IEquatable<NoteKey>
    {
        /// <summary>ノートの所有ユーザーです。</summary>
        public UserId User { get; }
        /// <summary>ユーザー内で一意な、正規化済みノートIDです。</summary>
        public string Id { get; }
        /// <summary>ノートの識別値を検証します。</summary>
        public NoteKey(UserId user, string id)
        {
            User = user ?? throw new ArgumentNullException(nameof(user));
            Id = NotepadIds.Normalize(id);
        }
        /// <summary>ユーザーとノートIDを比較します。</summary>
        public bool Equals(NoteKey? other) => other != null && User.Equals(other.User) && Id == other.Id;
        /// <summary>ノートの識別値を比較します。</summary>
        public override bool Equals(object? obj) => obj is NoteKey other && Equals(other);
        /// <summary>識別値に対応するハッシュ値を返します。</summary>
        public override int GetHashCode() => HashCode.Combine(User, Id);
    }
}
