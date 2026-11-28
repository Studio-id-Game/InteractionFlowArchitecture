using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameInit(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameplayReactionPort reaction) :
        StepInitBase(exceptionPort, cancellationPort, reaction)
    {
    }
}
