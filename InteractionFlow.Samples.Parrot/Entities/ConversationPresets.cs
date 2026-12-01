using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>共通の会話フローで実行する各プリセットを定義します。</summary>
    internal static class ConversationPresets
    {
        private const string Greeting = "Hello! I'm Parrot, who are you?";

        /// <summary>手動入力による通常の会話設定です。</summary>
        public static ConversationPreset Normal { get; } = new("Parrot", Greeting);
        /// <summary>自動入力による会話設定です。</summary>
        public static ConversationPreset Automatic { get; } = new("ParrotAuto", Greeting, ConversationInputSource.Automatic);
        /// <summary>10秒の時間制限を持つ自動入力の会話設定です。</summary>
        public static ConversationPreset TimedAutomatic { get; } = Automatic with
        {
            Name = "ParrotAutoAndKill", TimeLimit = TimeSpan.FromSeconds(10)
        };
        /// <summary>色付きの表示を要求する手動入力の会話設定です。</summary>
        public static ConversationPreset Colorful { get; } = Normal with
        {
            Name = "ParrotColorful", Style = ResponseStyle.Colorful
        };
        /// <summary>独自の挨拶を持つ手動入力の会話設定です。</summary>
        public static ConversationPreset CustomGreeting { get; } = Normal with
        {
            Name = "ParrotCustomGreeting", Greeting = "Hello! I'm your talkative companion."
        };

        /// <summary>メニューに表示する順序でプリセットの一覧を取得します。</summary>
        public static IReadOnlyList<ConversationPreset> All { get; } = Array.AsReadOnly(
            new[] { Normal, Automatic, TimedAutomatic, Colorful, CustomGreeting });
    }
}
