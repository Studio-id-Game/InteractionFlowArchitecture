namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>入力表記から独立した、メニューでの選択を表します。</summary>
    internal abstract record MenuChoice
    {
        /// <summary>指定されたプリセットで新しい会話を開始する選択です。</summary>
        public sealed record Start(ConversationPreset Preset) : MenuChoice;
        /// <summary>前回選択したプリセットで新しい会話を開始する選択です。</summary>
        public sealed record RepeatLast : MenuChoice;
        /// <summary>アプリの終了を要求する選択です。</summary>
        public sealed record Exit : MenuChoice;
        /// <summary>有効な選択として解釈できなかった入力です。</summary>
        public sealed record Unknown : MenuChoice;
    }
}
