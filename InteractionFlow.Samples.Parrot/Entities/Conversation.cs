using System;
using System.Linq;

namespace InteractionFlow.Samples.Parrot.Entities
{
    internal sealed class Conversation(ConversationPreset preset)
    {
        public ConversationPreset Preset { get; } = preset;
        public bool IsFinished { get; private set; }
        public ParrotMessage Greeting => new("Parrot: " + Preset.Greeting, Preset.Style);

        public ParrotMessage Respond(ConversationInput input)
        {
            if (IsFinished)
                throw new InvalidOperationException("The conversation has already finished.");
            if (input.Text is null)
            {
                Finish();
                return new("Parrot: See you on the next perch!", Preset.Style);
            }

            var excited = input.Text.Contains("Parrot", StringComparison.Ordinal);
            var reply = string.Join(" ", Enumerable.Repeat(input.Text, excited ? 6 : 3))
                + (excited ? "!!!!!!!!!!" : "!");
            return new("Parrot: " + reply, Preset.Style);
        }

        public void Finish() => IsFinished = true;
    }
}
