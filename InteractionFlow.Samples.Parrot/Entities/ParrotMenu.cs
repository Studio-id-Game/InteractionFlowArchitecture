using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.Parrot.Entities
{
    internal sealed class ParrotMenu(IReadOnlyList<ConversationPreset> presets)
    {
        public IReadOnlyList<ConversationPreset> Presets { get; } = presets;
        public ConversationPreset? SelectedPreset { get; private set; }
        public ConversationPreset? PreviousPreset { get; private set; }
        public bool ExitRequested { get; private set; }

        public string Apply(MenuChoice choice)
        {
            SelectedPreset = null;
            switch (choice)
            {
                case MenuChoice.Start start:
                    SelectedPreset = PreviousPreset = start.Preset;
                    return $"Conversation selected: {SelectedPreset.Name}";
                case MenuChoice.RepeatLast:
                    SelectedPreset = PreviousPreset;
                    return SelectedPreset is null ? "No previous conversation yet."
                        : $"Conversation selected: {SelectedPreset.Name}";
                case MenuChoice.Exit:
                    RequestExit();
                    return "The parrot waves goodbye!";
                case MenuChoice.Unknown:
                    return "That perch doesn't exist. Choose a conversation.";
                default:
                    throw new ArgumentException("Unknown menu choice.", nameof(choice));
            }
        }

        public void RequestExit() => ExitRequested = true;
    }
}
