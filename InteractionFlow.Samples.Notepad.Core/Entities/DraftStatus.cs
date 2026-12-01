namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>一回の下書き編集の進行状態です。</summary>
    public enum DraftStatus
    {
        /// <summary>入力を受け付けます。</summary>
        Editing,
        /// <summary>保存を要求し、完了を待ちます。</summary>
        SaveRequested,
        /// <summary>保存が成功しました。</summary>
        Saved,
        /// <summary>下書きを取り消しました。</summary>
        Cancelled,
        /// <summary>下書きを破棄し、アプリの終了を要求しました。</summary>
        ExitRequested
    }
}
