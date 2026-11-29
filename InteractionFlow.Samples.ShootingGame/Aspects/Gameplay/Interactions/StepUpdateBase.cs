using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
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
    internal abstract class StepUpdateBase(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        ISystemReactionPort reaction,
        IGameObjectStorage gameObjectStorage,
        IPerformanceProfilerBag profilers,
        params IDependencyNode[] dependencies) :
        Interaction(exceptionPort, cancellationPort, [reaction, gameObjectStorage, profilers, .. dependencies])
    {
        readonly PerformanceProfiler? profiler_Frame = profilers.GetProfiler<GameMetrics.Frame>();
        readonly PerformanceProfiler? profiler_Objects = profilers.GetProfiler<GameMetrics.Objects>();
        readonly PerformanceProfiler? profiler_Wait = profilers.GetProfiler<GameMetrics.Wait>();

        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            using var frame = profiler_Frame?.TimeMeasure() ?? default;
            var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
            var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();
            var systemControll = context.TryGet<GameSystemControll>(out var _systemControll) ? _systemControll : null;

            var systemTimer = systemControll?.GameSystemTimer;
            var interval = updateInfo.World.DeltaTime;
            var ct = context.Cancellation.GetToken();
            var timer = systemTimer == null
                ? new ValueTask(Task.Delay(interval, ct))
                : systemTimer.UpdateWaitAsync(interval, ct);

            var end = reaction.Update(updateInfo, collisionInfo);
            if (profiler_Objects is not null)
            {
                using var count = profiler_Objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            try
            {
                using var wait = profiler_Wait?.TimeMeasure() ?? default;
                if (!timer.IsCompleted)
                    await timer;
            }
            catch (OperationCanceledException)
            {
            }

            return end;
        }
    }
}
