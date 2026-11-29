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
            const int ViewScale = 3;
            var world = context.GetRequired<WorldData>();
            var (X, Y) = (ViewScale * (int)world.Size.X, ViewScale * (int)world.Size.Y);
            var targetFps = (int)MathF.Round(1f / world.DeltaSeconds);
            var result = window.Open(targetFps, X, Y, "Interaction Flow - Shooting Game Sample");
            var controll = context.GetRequired<Controll>();
            controll.NotifyViewReady();
            return ValueTask.FromResult(result);
        }
    }
}
