using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.Parrot.Entities
{
    internal static class ConversationPresets
    {
        private const string Greeting = "Hello! I'm Parrot, who are you?";

        public static ConversationPreset Normal { get; } = new("Parrot", Greeting);
        public static ConversationPreset Automatic { get; } = new("ParrotAuto", Greeting, ConversationInputSource.Automatic);
        public static ConversationPreset TimedAutomatic { get; } = Automatic with
        {
            Name = "ParrotAutoAndKill", TimeLimit = TimeSpan.FromSeconds(10)
        };
        public static ConversationPreset Colorful { get; } = Normal with
        {
            Name = "ParrotColorful", Style = ResponseStyle.Colorful
        };
        public static ConversationPreset CustomGreeting { get; } = Normal with
        {
            Name = "ParrotCustomGreeting", Greeting = "Hello! I'm your talkative companion."
        };

        public static IReadOnlyList<ConversationPreset> All { get; } = Array.AsReadOnly(
            new[] { Normal, Automatic, TimedAutomatic, Colorful, CustomGreeting });
    }
}
