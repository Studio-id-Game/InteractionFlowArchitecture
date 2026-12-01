using System;

namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>会話が入力を受け取る方法を表します。</summary>
    internal enum ConversationInputSource { Manual, Automatic }
    /// <summary>具体的な色や描画環境に依存しない応答の表示設定です。</summary>
    internal enum ResponseStyle { Normal, Colorful }

    /// <summary>会話の名前・挨拶・入力方法・表示設定・任意の時間制限をまとめた不変の設定です。</summary>
    internal sealed record ConversationPreset(
        string Name,
        string Greeting,
        ConversationInputSource InputSource = ConversationInputSource.Manual,
        ResponseStyle Style = ResponseStyle.Normal,
        TimeSpan? TimeLimit = null);
}
