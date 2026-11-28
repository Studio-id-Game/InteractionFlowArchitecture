using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameExit(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameplayReactionPort reaction) :
        StepExitBase(exceptionPort, cancellationPort, reaction)
    {
    }
}
