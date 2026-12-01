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

        /// <summary>入力表記から独立した選択と、その選択をメニューへ反映する処理を定義します。</summary>
        public abstract record Choice
        {
            /// <summary>選択をメニューの状態へ反映し、結果を案内するメッセージを返します。</summary>
            public abstract string Apply(ParrotMenu menu);
        }

        /// <summary>指定されたプリセットで新しい会話を開始する選択です。</summary>
        public sealed record Start(ConversationPreset Preset) : Choice
        {
            /// <summary>今回と前回の選択を指定のプリセットに更新し、開始の案内を返します。</summary>
            public override string Apply(ParrotMenu menu)
            {
                menu.SelectedPreset = menu.PreviousPreset = Preset;
                return $"Conversation selected: {Preset.Name}";
            }
        }

        /// <summary>前回選択したプリセットで新しい会話を開始する選択です。</summary>
        public sealed record RepeatLast : Choice
        {
            /// <summary>前回のプリセットを今回の選択に設定し、履歴の有無に応じた案内を返します。</summary>
            public override string Apply(ParrotMenu menu)
            {
                menu.SelectedPreset = menu.PreviousPreset;
                return menu.SelectedPreset is null ? "No previous conversation yet."
                    : $"Conversation selected: {menu.SelectedPreset.Name}";
            }
        }

        /// <summary>アプリの終了を要求する選択です。</summary>
        public sealed record Exit : Choice
        {
            /// <summary>今回の選択を解除してアプリの終了を要求し、終了の案内を返します。</summary>
            public override string Apply(ParrotMenu menu)
            {
                menu.SelectedPreset = null;
                menu.RequestExit();
                return "The parrot waves goodbye!";
            }
        }

        /// <summary>有効な選択として解釈できなかった入力です。</summary>
        public sealed record Unknown : Choice
        {
            /// <summary>今回の選択を解除し、選び直しの案内を返します。前回の選択は保持します。</summary>
            public override string Apply(ParrotMenu menu)
            {
                menu.SelectedPreset = null;
                return "That perch doesn't exist. Choose a conversation.";
            }
        }

        /// <summary>アプリの終了を要求します。</summary>
        public void RequestExit() => ExitRequested = true;
    }
}
