using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace InteractionFlow.Samples.Notepad.Secure.Entities
{
    /// <summary>コピーしたパスワードを所有し、利用後に配列を消去します。</summary>
    public sealed class SecretPassword : IDisposable
    {
        /// <summary>受け付けるUTF-16コード単位の上限です。</summary>
        public const int MaxLength = 1024;
        private char[]? characters;
        /// <summary>パスワードをコピーします。元の値の消去は呼び出し元が担当します。</summary>
        public SecretPassword(ReadOnlySpan<char> value)
        {
            if (value.Length is < 1 or > MaxLength) throw new ArgumentException("Password must contain 1-1024 characters.", nameof(value));
            characters = value.ToArray();
        }
        /// <summary>解放済みかどうかを取得します。</summary>
        public bool IsDisposed => characters is null;
        /// <summary>解放前だけ文字列へアクセスできます。文字列オブジェクトへは変換しません。</summary>
        public ReadOnlySpan<char> Value => characters ?? throw new ObjectDisposedException(nameof(SecretPassword));
        /// <summary>所有配列をゼロクリアして解放します。</summary>
        public void Dispose()
        {
            if (characters is null) return;
            CryptographicOperations.ZeroMemory(MemoryMarshal.AsBytes(characters.AsSpan()));
            characters = null;
        }
    }
}
