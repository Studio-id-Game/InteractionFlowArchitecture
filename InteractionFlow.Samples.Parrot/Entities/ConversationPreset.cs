using System;

namespace InteractionFlow.Samples.Parrot.Entities
{
    internal enum ConversationInputSource { Manual, Automatic }
    internal enum ResponseStyle { Normal, Colorful }

    internal sealed record ConversationPreset(
        string Name,
        string Greeting,
        ConversationInputSource InputSource = ConversationInputSource.Manual,
        ResponseStyle Style = ResponseStyle.Normal,
        TimeSpan? TimeLimit = null);
}
