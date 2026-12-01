using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using InteractionFlow.Standard.ConsoleSystem.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Externals
{
    /// <summary>メニューと会話の状態変更を適用し、StandardのConsole出力で提示します。</summary>
    internal sealed class ConsoleParrotReaction(IConsoleOutputPort output)
        : Reaction(output), IMenuReaction, IConversationReaction
    {
        /// <summary>保持する出力状態がないため、追加のリセットは行いません。</summary>
        public override void ForceResetMemoryState() { }

        /// <summary>プリセットと再実行の選択肢、操作方法を表示します。</summary>
        public async ValueTask<ReactionEnd> ShowMenuAsync(ParrotMenu menu, CancellationToken token)
        {
            var text = new StringBuilder("\n# Parrot conversations\n");
            for (var index = 0; index < menu.Presets.Count; index++)
                text.AppendLine($"[{index}] {menu.Presets[index].Name}");
            text.AppendLine($"[{menu.Presets.Count}] RepeatLast");
            text.AppendLine("Choose a name or index. Blank or EOF exits. Ctrl+C exits this menu.");
            text.Append("During conversation, blank or Ctrl+C returns here. Input cancellation may require Enter.");
            using var context = new FlowContext();
            return await WriteAsync(context, text.ToString(), true, default, token);
        }

        /// <summary>メニューへ選択を適用し、結果の案内を表示します。</summary>
        public async ValueTask<ReactionEnd> ApplyMenuChoiceAndShowResultAsync(ParrotMenu menu, ParrotMenu.Choice choice, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            return await WriteAsync(context, choice.Apply(menu), true, default, token);
        }

        /// <summary>挨拶を表示し、成功した場合は入力のプロンプトを表示します。</summary>
        public async ValueTask<ReactionEnd> ShowConversationGreetingAsync(ParrotMessage greeting, CancellationToken token)
        {
            using var context = new FlowContext();
            var end = await WriteAsync(context, greeting.Text, true, ToConsoleStyle(greeting.Style), token);
            if (end.HasException) return end;
            return await WriteAsync(context, "You: ", false, default, token);
        }

        /// <summary>入力を会話へ反映して応答を表示し、会話が続く場合は次の入力を案内します。出力失敗時は後続へ進みません。</summary>
        public async ValueTask<ReactionEnd> ApplyConversationInputAndShowResponseAsync(Conversation conversation, ConversationInput input, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var message = conversation.Respond(input);
            using var context = new FlowContext();
            ReactionEnd end;
            if (conversation.Preset.InputSource == ConversationInputSource.Automatic && input.Text is not null)
            {
                end = await WriteAsync(context, input.Text, true, default, token);
                if (end.HasException) return end;
            }
            end = await WriteAsync(context, message.Text, true, ToConsoleStyle(message.Style), token);
            if (end.HasException || conversation.IsFinished) return end;
            return await WriteAsync(context, "You: ", false, default, token);
        }

        /// <summary>出力完了まで待機し、成功時は出力前後のキャンセルを確認します。</summary>
        private async ValueTask<ReactionEnd> WriteAsync(IFlowContext context, string text, bool newline,
            ConsoleTextStyle style, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var end = newline
                ? await output.WriteLineAsync(context, text, style)
                : await output.WriteAsync(context, text, style);
            if (!end.HasException) token.ThrowIfCancellationRequested();
            return end;
        }

        /// <summary>抽象的な表示設定をConsoleの色指定へ変換します。</summary>
        private static ConsoleTextStyle ToConsoleStyle(ResponseStyle style) => style switch
        {
            ResponseStyle.Normal => default,
            ResponseStyle.Colorful => new(ConsoleColor.Cyan),
            _ => throw new ArgumentOutOfRangeException(nameof(style))
        };
    }
}
