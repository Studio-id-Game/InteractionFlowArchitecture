namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>会話への入力です。Textがnullの場合は会話の終了を要求します。</summary>
    internal sealed record ConversationInput(string? Text);
}
