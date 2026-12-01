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
    internal sealed class ConsoleParrotReaction(IConsoleOutputPort output)
        : Reaction(output), IMenuReaction, IConversationReaction
    {
        public override void ForceResetMemoryState() { }

        public async ValueTask<ReactionEnd> ShowAsync(ParrotMenu menu, CancellationToken token)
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

        public async ValueTask<ReactionEnd> SelectAsync(ParrotMenu menu, MenuChoice choice, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            return await WriteAsync(context, menu.Apply(choice), true, default, token);
        }

        public async ValueTask<ReactionEnd> GreetAsync(ParrotMessage greeting, CancellationToken token)
        {
            using var context = new FlowContext();
            var end = await WriteAsync(context, greeting.Text, true, ToConsoleStyle(greeting.Style), token);
            if (end.HasException) return end;
            return await WriteAsync(context, "You: ", false, default, token);
        }

        public async ValueTask<ReactionEnd> RespondAsync(Conversation conversation, ConversationInput input, CancellationToken token)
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

        private static ConsoleTextStyle ToConsoleStyle(ResponseStyle style) => style switch
        {
            ResponseStyle.Normal => default,
            ResponseStyle.Colorful => new(ConsoleColor.Cyan),
            _ => throw new ArgumentOutOfRangeException(nameof(style))
        };
    }
}
