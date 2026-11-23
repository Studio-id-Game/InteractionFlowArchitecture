using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions
{
    internal sealed class ViewClose(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IWindowPort window) :
        Interaction(exceptionPort, cancellationPort, window)
    {
        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var drawSystem = context.GetRequired<DrawSystem>();
            var result = window.Close(drawSystem);
            return ValueTask.FromResult(result);
        }
    }
}
