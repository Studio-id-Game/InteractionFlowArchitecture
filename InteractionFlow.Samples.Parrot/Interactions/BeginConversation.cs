using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    /// <summary>Contextから会話を取得し、挨拶の提示を組み立てます。</summary>
    internal sealed class BeginConversation(IConversationReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, reaction)
    {
        /// <summary>キャンセルされた会話を終了状態にします。</summary>
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<Conversation>().Finish();
            return Task.CompletedTask;
        }

        /// <summary>会話が生成した挨拶をReactionへ渡します。</summary>
        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            return reaction.ShowConversationGreetingAsync(conversation.Greeting, context.Cancellation.GetToken());
        }
    }
}
