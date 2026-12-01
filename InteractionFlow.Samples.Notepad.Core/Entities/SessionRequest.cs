using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>セッション開始の入力です。派生型は認証入力を保持し、利用後に解放できます。</summary>
    public class SessionRequest : IDisposable
    {
        /// <summary>入力の意図です。</summary>
        public InputIntent Intent { get; }
        /// <summary>確定時のユーザーです。取消・終了時はnullです。</summary>
        public UserId? User { get; }
        /// <summary>一時的な入力が解放済みかどうかを取得します。</summary>
        public bool IsDisposed { get; private set; }
        /// <summary>ユーザーと入力の意図の対応を検証します。</summary>
        public SessionRequest(InputIntent intent, UserId? user = null)
        {
            if (!Enum.IsDefined(typeof(InputIntent), intent)) throw new ArgumentOutOfRangeException(nameof(intent));
            if ((intent == InputIntent.Submit) != (user != null)) throw new ArgumentException("確定時だけユーザーが必要です。", nameof(user));
            Intent = intent;
            User = user;
        }
        /// <summary>認証入力を一度だけ解放します。セッションへ所有を移す値は具体実装が区別します。</summary>
        public void Dispose()
        {
            if (IsDisposed) return;
            IsDisposed = true;
            DisposeCore();
            GC.SuppressFinalize(this);
        }
        /// <summary>派生型が一時的な認証入力を消去します。</summary>
        protected virtual void DisposeCore() { }
    }
}
