using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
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
            const int view_size = 3;
            var world = context.GetRequired<WorldData>();
            var result = window.Open((int)(1f / world.DeltaSeconds), view_size * (int)world.Size.X, view_size * (int)world.Size.Y, "Interaction Flow - Shooting Game Sample");
            return ValueTask.FromResult(result);
        }
    }
}
