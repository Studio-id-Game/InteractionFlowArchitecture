using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>Publicと名前付きユーザーを区別する不変の識別値です。</summary>
    public sealed class UserId : IEquatable<UserId>
    {
        /// <summary>名前付きのpublicユーザーとは異なる、共有ユーザーです。</summary>
        public static UserId Public { get; } = new();
        /// <summary>名前付きユーザーの正規化済みID。Publicの場合だけnullです。</summary>
        public string? Name { get; }
        /// <summary>共有ユーザーかどうかを取得します。</summary>
        public bool IsPublic => Name is null;
        private UserId() { }
        /// <summary>名前付きユーザーのIDを検証・正規化します。</summary>
        public UserId(string name) => Name = NotepadIds.Normalize(name);
        /// <summary>Publicかどうかと正規化した名前で比較します。</summary>
        public bool Equals(UserId? other) => other != null && Name == other.Name;
        /// <summary>ユーザーIDを値として比較します。</summary>
        public override bool Equals(object? obj) => obj is UserId other && Equals(other);
        /// <summary>値に対応するハッシュ値を返します。</summary>
        public override int GetHashCode() => Name?.GetHashCode() ?? 0;
    }
}
