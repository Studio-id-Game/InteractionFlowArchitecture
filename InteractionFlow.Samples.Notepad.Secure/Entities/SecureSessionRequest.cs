using InteractionFlow.Samples.Notepad.Core.Entities;
using System;

namespace InteractionFlow.Samples.Notepad.Secure.Entities
{
    /// <summary>開始入力を拡張し、一時的なパスワードと新規登録時の確認入力を所有します。</summary>
    public sealed class SecureSessionRequest : SessionRequest
    {
        /// <summary>入力されたパスワードです。</summary>
        public SecretPassword Password { get; }
        /// <summary>新規登録時の確認入力。既存アカウントではnullです。</summary>
        public SecretPassword? Confirmation { get; }
        /// <summary>新規登録を要求する入力かどうかを取得します。</summary>
        public bool IsRegistration => Confirmation != null;
        /// <summary>入力の所有を取得します。</summary>
        public SecureSessionRequest(UserId user, SecretPassword password, SecretPassword? confirmation = null)
            : base(InputIntent.Submit, user)
        {
            Password = password ?? throw new ArgumentNullException(nameof(password));
            Confirmation = confirmation;
        }
        /// <summary>ログインの成否にかかわらず、両方の一時入力を消去します。</summary>
        protected override void DisposeCore()
        {
            Password.Dispose();
            Confirmation?.Dispose();
        }
    }
}
