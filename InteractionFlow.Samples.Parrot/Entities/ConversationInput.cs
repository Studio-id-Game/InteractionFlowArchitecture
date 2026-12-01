namespace InteractionFlow.Samples.Parrot.Entities
{
    // A null Text requests the end of the conversation. Input notation belongs to the Operation.
    internal sealed record ConversationInput(string? Text);
    internal sealed record ParrotMessage(string Text, ResponseStyle Style);
}
