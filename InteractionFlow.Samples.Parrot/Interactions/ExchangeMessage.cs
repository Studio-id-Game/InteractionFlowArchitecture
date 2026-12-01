using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    internal sealed class ExchangeMessage(IConversationOperation operation, IConversationReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<Conversation>().Finish();
            return Task.CompletedTask;
        }

        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            var token = context.Cancellation.GetToken();
            var input = await operation.ReadAsync(conversation.Preset.InputSource, token);
            return await reaction.RespondAsync(conversation, input, token);
        }
    }
}
