namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>会話への入力です。Textがnullの場合は会話の終了を要求します。</summary>
    internal sealed record ConversationInput(string? Text);
    /// <summary>表示する本文と、実行環境に依存しない表示設定を表します。</summary>
    internal sealed record ParrotMessage(string Text, ResponseStyle Style);
}
