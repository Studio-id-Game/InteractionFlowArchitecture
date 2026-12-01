using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    /// <summary>会話の入力取得と応答を一往復の相互作用として組み立てます。</summary>
    internal sealed class ExchangeMessage(IConversationOperation operation, IConversationReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        /// <summary>キャンセルされた会話を終了状態にします。</summary>
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<Conversation>().Finish();
            return Task.CompletedTask;
        }

        /// <summary>設定に従って入力を取得し、会話と入力をReactionへ渡します。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            var token = context.Cancellation.GetToken();
            var input = await operation.ReadConversationInputAsync(conversation.Preset.InputSource, token);
            return await reaction.ApplyConversationInputAndShowResponseAsync(conversation, input, token);
        }
    }
}
