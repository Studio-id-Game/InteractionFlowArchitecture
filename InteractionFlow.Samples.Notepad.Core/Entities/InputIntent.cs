namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>入力の確定、現在の操作の取消、アプリ全体の終了を区別します。</summary>
    public enum InputIntent
    {
        /// <summary>入力を確定します。</summary>
        Submit,
        /// <summary>現在の操作を取り消します。</summary>
        Cancel,
        /// <summary>アプリの終了を要求します。</summary>
        Exit
    }
}
