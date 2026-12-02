using InteractionFlow.Samples.Notepad.Core.Entities;
using System;
using System.Security.Cryptography;

namespace InteractionFlow.Samples.Notepad.Secure.Entities
{
    /// <summary>認証済みユーザーと暗号化用のマスター鍵を保持し、終了時に鍵を消去します。</summary>
    public sealed class SecureSession : NotepadSession
    {
        private byte[]? masterKey;
        /// <summary>32バイトの鍵をコピーします。元の鍵は呼び出し元が消去します。</summary>
        public SecureSession(UserId user, ReadOnlySpan<byte> key) : base(user)
        {
            if (key.Length != 32) throw new ArgumentException("A 256-bit key is required.", nameof(key));
            masterKey = key.ToArray();
        }
        /// <summary>有効なセッションの間だけ暗号処理へ鍵を提供します。</summary>
        public ReadOnlySpan<byte> MasterKey
        {
            get { EnsureActive(); return masterKey ?? throw new ObjectDisposedException(nameof(SecureSession)); }
        }
        /// <summary>セッション鍵をゼロクリアします。</summary>
        protected override void DisposeCore()
        {
            if (masterKey is null) return;
            CryptographicOperations.ZeroMemory(masterKey);
            masterKey = null;
        }
    }
}
