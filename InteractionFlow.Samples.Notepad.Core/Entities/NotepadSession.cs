using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>操作可能なユーザーを表します。派生型は鍵などのセッション資源を所有できます。</summary>
    public class NotepadSession(UserId user) : IDisposable
    {
        /// <summary>このセッションのユーザーです。</summary>
        public UserId User { get; } = user ?? throw new ArgumentNullException(nameof(user));
        /// <summary>終了済みかどうかを取得します。</summary>
        public bool IsEnded { get; private set; }
        /// <summary>セッションが有効であり、指定されたノートがそのユーザーに属することを検証します。</summary>
        public void EnsureAccess(NoteKey key)
        {
            EnsureActive();
            if (key is null) throw new ArgumentNullException(nameof(key));
            if (!User.Equals(key.User)) throw new ArgumentException("別ユーザーのノートにはアクセスできません。", nameof(key));
        }
        /// <summary>終了済みのセッションの再利用を拒否します。</summary>
        public void EnsureActive()
        {
            if (IsEnded) throw new ObjectDisposedException(nameof(NotepadSession));
        }
        /// <summary>セッションを終了し、一度だけ資源の解放を試みます。解放失敗時も終了状態です。</summary>
        public void Dispose()
        {
            if (IsEnded) return;
            IsEnded = true;
            DisposeCore();
            GC.SuppressFinalize(this);
        }
        /// <summary>派生セッションの鍵などを解放します。</summary>
        protected virtual void DisposeCore() { }
    }
}
