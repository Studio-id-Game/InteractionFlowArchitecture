using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class MenuInit(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IStartMenuReactionPort reaction) :
        StepInitBase(exceptionPort, cancellationPort, reaction)
    {
    }
}
