using System;

namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>会話の名前・挨拶・入力方法・表示設定・任意の時間制限をまとめた不変の設定です。</summary>
    internal sealed record ConversationPreset(
        string Name,
        string Greeting,
        ConversationInputSource InputSource = ConversationInputSource.Manual,
        ResponseStyle Style = ResponseStyle.Normal,
        TimeSpan? TimeLimit = null);
}
