using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class MenuUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameSystemReactionPort gameSystemReaction,
        IGameObjectStorage gameObjectStorage,
        IPerformanceProfilerBag profilers) :
        Interaction(exceptionPort, cancellationPort, gameSystemReaction, gameObjectStorage, profilers)
    {
        readonly PerformanceProfiler? profiler_Frame = profilers.GetProfiler<GameMetrics.Frame>();
        readonly PerformanceProfiler? profiler_Objects = profilers.GetProfiler<GameMetrics.Objects>();
        readonly PerformanceProfiler? profiler_Wait = profilers.GetProfiler<GameMetrics.Wait>();

        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            using var frame = profiler_Frame?.TimeMeasure() ?? default;

            var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
            var timer = Task.Delay(updateInfo.World.DeltaMillisecond, context.Cancellation.GetToken());

            var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();

            var end = gameSystemReaction.Update(updateInfo, collisionInfo);
            if (profiler_Objects is not null)
            {
                using var count = profiler_Objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            try
            {
                using var wait = profiler_Wait?.TimeMeasure() ?? default;
                await timer;
            }
            catch (OperationCanceledException)
            {
            }

            return end;
        }
    }
}
