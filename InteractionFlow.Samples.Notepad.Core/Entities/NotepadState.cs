using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>アプリのセッション、次の操作、終了要求を保持します。</summary>
    public sealed class NotepadState : IDisposable
    {
        /// <summary>現在のセッション。未ログイン時はnullです。</summary>
        public NotepadSession? Session { get; private set; }
        /// <summary>選択した操作です。</summary>
        public NotepadAction Action { get; private set; }
        /// <summary>アプリの終了要求です。一度成立すると取り消しません。</summary>
        public bool ExitRequested { get; private set; }
        /// <summary>セッションの所有を取得します。既存セッションや終了要求がある場合は拒否します。</summary>
        public void BeginSession(NotepadSession session)
        {
            if (session is null) throw new ArgumentNullException(nameof(session));
            session.EnsureActive();
            if (ExitRequested || Session != null) throw new InvalidOperationException("セッションを開始できない状態です。");
            Session = session;
            Action = NotepadAction.None;
        }
        /// <summary>有効な現在のセッションを取得します。</summary>
        public NotepadSession RequireSession()
        {
            var session = Session ?? throw new InvalidOperationException("セッションがありません。");
            session.EnsureActive();
            if (ExitRequested) throw new InvalidOperationException("終了要求後に操作できません。");
            return session;
        }
        /// <summary>次の操作を選択します。終了要求後に再選択できません。</summary>
        public void SelectAction(NotepadAction action)
        {
            RequireSession();
            if (!Enum.IsDefined(typeof(NotepadAction), action)) throw new ArgumentOutOfRangeException(nameof(action));
            Action = action;
            if (action == NotepadAction.Exit) RequestExit();
        }
        /// <summary>アプリの終了を要求します。</summary>
        public void RequestExit() => ExitRequested = true;
        /// <summary>所有するセッションを切り離して解放します。解放失敗時も未ログイン状態になります。</summary>
        public void EndSession()
        {
            var session = Session;
            Session = null;
            Action = NotepadAction.None;
            session?.Dispose();
        }
        /// <summary>アプリを終了状態にして、残るセッションを解放します。Storageは実行所有者が先に解放します。</summary>
        public void Dispose()
        {
            RequestExit();
            EndSession();
        }
    }
}
