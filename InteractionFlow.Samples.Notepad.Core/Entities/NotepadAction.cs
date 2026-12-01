namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>アプリの次の相互作用を選ぶ操作です。</summary>
    public enum NotepadAction
    {
        /// <summary>未選択です。</summary>
        None,
        /// <summary>一覧を表示します。</summary>
        List,
        /// <summary>新規ノートを作成します。</summary>
        Create,
        /// <summary>既存ノートを編集します。</summary>
        Edit,
        /// <summary>ノートを削除します。</summary>
        Delete,
        /// <summary>セッションを終了してユーザーを選び直します。</summary>
        SwitchUser,
        /// <summary>アプリを終了します。</summary>
        Exit
    }
}
