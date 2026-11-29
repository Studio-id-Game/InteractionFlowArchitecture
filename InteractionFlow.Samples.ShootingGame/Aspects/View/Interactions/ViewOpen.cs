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

            ReactionEnd end;
            Controll? controll = null;
            try
            {
                var world = context.GetRequired<WorldData>();
                controll = context.GetRequired<Controll>();
                var (X, Y) = (ViewScale * (int)world.Size.X, ViewScale * (int)world.Size.Y);
                var targetFps = (int)MathF.Round(1f / world.DeltaSeconds);
                end = window.Open(targetFps, X, Y, "Interaction Flow - Shooting Game Sample");
                controll.NotifyViewReady(end.Result);
                return ValueTask.FromResult(end);

            }
            catch (Exception e)
            {
                controll?.NotifyViewReady(e);
                throw;
            }
        }
    }
}
