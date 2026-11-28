using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class MenuExit(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IStartMenuReactionPort reaction) :
        StepExitBase(exceptionPort, cancellationPort, reaction)
    {
    }
}
