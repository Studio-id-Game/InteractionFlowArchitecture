using System;

namespace InteractionFlow.Samples.Notepad.Secure.Entities
{
    /// <summary>パスワードそのものを含まない、ユーザー固有のsaltと検証値です。</summary>
    public sealed class CredentialData
    {
        private readonly byte[] salt;
        private readonly byte[] verifier;
        /// <summary>PBKDF2-HMAC-SHA256の反復回数です。</summary>
        public const int Iterations = 600_000;
        /// <summary>16バイトのsaltです。</summary>
        public ReadOnlyMemory<byte> Salt => salt;
        /// <summary>32バイトの検証値です。</summary>
        public ReadOnlyMemory<byte> Verifier => verifier;
        /// <summary>長さを検証して保存用の値をコピーします。</summary>
        public CredentialData(ReadOnlySpan<byte> salt, ReadOnlySpan<byte> verifier)
        {
            if (salt.Length != 16 || verifier.Length != 32) throw new ArgumentException("Invalid credential lengths.");
            this.salt = salt.ToArray();
            this.verifier = verifier.ToArray();
        }
    }
}
