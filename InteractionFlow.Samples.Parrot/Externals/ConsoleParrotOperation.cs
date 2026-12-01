using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Externals
{
    /// <summary>メニューと会話の入力を、Standardの行入力と自動発話へ接続します。</summary>
    internal sealed class ConsoleParrotOperation(IConsoleLineInputPort input)
        : Operation(input), IMenuOperation, IConversationOperation
    {
        /// <summary>保持する入力状態がないため、追加のリセットは行いません。</summary>
        public override void ForceResetMemoryState() { }

        /// <summary>番号・名前・空入力をメニューの選択へ変換します。空白だけの行またはEOFはアプリの終了要求です。</summary>
        public async ValueTask<ParrotMenu.Choice> ReadMenuChoiceAsync(IReadOnlyList<ConversationPreset> presets, CancellationToken token)
        {
            var text = (await ReadLineAsync(token))?.Trim();
            if (string.IsNullOrEmpty(text)) return new ParrotMenu.Exit();
            if (int.TryParse(text, out var index))
            {
                if (index >= 0 && index < presets.Count) return new ParrotMenu.Start(presets[index]);
                if (index == presets.Count) return new ParrotMenu.RepeatLast();
                return new ParrotMenu.Unknown();
            }
            if (string.Equals(text, "RepeatLast", StringComparison.OrdinalIgnoreCase))
                return new ParrotMenu.RepeatLast();
            foreach (var preset in presets)
                if (string.Equals(text, preset.Name, StringComparison.OrdinalIgnoreCase))
                    return new ParrotMenu.Start(preset);
            return new ParrotMenu.Unknown();
        }

        /// <summary>手動入力または0.5秒間隔の自動発話を取得します。手動入力の空白だけの行またはEOFは会話終了を表します。</summary>
        public async ValueTask<ConversationInput> ReadConversationInputAsync(ConversationInputSource source, CancellationToken token)
        {
            if (source == ConversationInputSource.Automatic)
            {
                await Task.Delay(500, token);
                return new("I'm Auto Text to Parrot!");
            }
            if (source != ConversationInputSource.Manual)
                throw new ArgumentOutOfRangeException(nameof(source));
            var text = await ReadLineAsync(token);
            return new(string.IsNullOrWhiteSpace(text) ? null : text);
        }

        /// <summary>Standardの行入力用Contextへキャンセルを接続し、読み取りの終了を待ちます。</summary>
        private async ValueTask<string?> ReadLineAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            // Standard's input contract takes IFlowContext. Only cancellation is needed here.
            using var context = new FlowContext();
            using var registration = token.Register(context.Cancellation.Cancel);
            return await input.ReadLineAsync(context);
        }
    }
}
