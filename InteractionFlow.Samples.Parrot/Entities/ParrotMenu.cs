using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.Parrot.Entities
{
    /// <summary>メニューの選択状態・前回のプリセット・アプリの終了要求を保持します。</summary>
    internal sealed class ParrotMenu(IReadOnlyList<ConversationPreset> presets)
    {
        /// <summary>選択可能なプリセットを取得します。</summary>
        public IReadOnlyList<ConversationPreset> Presets { get; } = presets;
        /// <summary>今回の選択で実行するプリセットを取得します。未選択の場合はnullです。</summary>
        public ConversationPreset? SelectedPreset { get; private set; }
        /// <summary>最後に選択したプリセットを取得します。選択履歴がない場合はnullです。</summary>
        public ConversationPreset? PreviousPreset { get; private set; }
        /// <summary>アプリの終了が要求されたかどうかを取得します。</summary>
        public bool ExitRequested { get; private set; }

        /// <summary>選択を状態へ反映し、その結果を案内するメッセージを返します。前回選択の再実行もここで解決します。</summary>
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

        /// <summary>アプリの終了を要求します。</summary>
        public void RequestExit() => ExitRequested = true;
    }
}
