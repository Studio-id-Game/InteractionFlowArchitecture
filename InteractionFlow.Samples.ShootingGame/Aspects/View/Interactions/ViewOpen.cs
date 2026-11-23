using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions
{
    internal sealed class ViewOpen(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IWindowPort window) :
        Interaction(exceptionPort, cancellationPort, window)
    {
        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var result = window.Open(60, 800, 600, "Interaction Flow - Shooting Game Sample");
            return ValueTask.FromResult(result);
        }
    }
}
