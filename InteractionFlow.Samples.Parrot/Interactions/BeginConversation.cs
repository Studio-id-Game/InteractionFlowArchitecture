using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    internal sealed class BeginConversation(IConversationReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, reaction)
    {
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<Conversation>().Finish();
            return Task.CompletedTask;
        }

        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            return reaction.GreetAsync(conversation.Greeting, context.Cancellation.GetToken());
        }
    }
}
