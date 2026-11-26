using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameSystemReactionPort gameSystemReaction,
        IGameObjectStorage gameObjectStorage,
        IPerformanceProfilerBag profilers) :
        Interaction(exceptionPort, cancellationPort, gameSystemReaction, gameObjectStorage, profilers)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            using var frame = profilers.GetProfiler<GameMetrics.Frame>()?.TimeMeasure() ?? default;
            var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
            var timer = Task.Delay(updateInfo.World.DeltaMillisecond, context.Cancellation.GetToken());

            var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();

            var end = gameSystemReaction.Update(updateInfo, collisionInfo);
            var objects = profilers.GetProfiler<GameMetrics.Objects>();
            if (objects is not null)
            {
                using var count = objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            try
            {
                using (profilers.GetProfiler<GameMetrics.Wait>()?.TimeMeasure() ?? default)
                    await timer;
            }
            catch (OperationCanceledException)
            {
            }

            return end;
        }
    }
}
