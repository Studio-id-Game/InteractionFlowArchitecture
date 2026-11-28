using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class MenuUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IStartMenuReactionPort reaction,
        IGameObjectStorage gameObjectStorage,
        IPerformanceProfilerBag profilers) :
        StepUpdateBase(exceptionPort, cancellationPort, reaction, gameObjectStorage, profilers)
    {
    }
}
