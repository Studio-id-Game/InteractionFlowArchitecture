namespace InteractionFlow.Samples.Parrot.Entities
{
    internal abstract record MenuChoice
    {
        public sealed record Start(ConversationPreset Preset) : MenuChoice;
        public sealed record RepeatLast : MenuChoice;
        public sealed record Exit : MenuChoice;
        public sealed record Unknown : MenuChoice;
    }
}
