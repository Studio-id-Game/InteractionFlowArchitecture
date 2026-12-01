using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    internal sealed class SelectConversation(IMenuOperation operation, IMenuReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<ParrotMenu>().RequestExit();
            return Task.CompletedTask;
        }

        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var menu = context.GetRequired<ParrotMenu>();
            var token = context.Cancellation.GetToken();
            var end = await reaction.ShowAsync(menu, token);
            if (end.HasException) return end;
            var choice = await operation.ReadAsync(menu.Presets, token);
            return await reaction.SelectAsync(menu, choice, token);
        }
    }
}
