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
            var systemControll = context.GetRequired<GameSystemControll>();

            var interval = updateInfo.World.DeltaTime;
            var ct = context.Cancellation.GetToken();
            // 終了中の更新は削除の後始末なので、フレーム待機とタイマーの進行を省く。
            var isExiting = systemControll.IsExiting;
            var timer = isExiting
                ? ValueTask.CompletedTask
                : systemControll.GameSystemTimer.UpdateWaitAsync(interval, ct);

            var end = reaction.Update(systemControll, updateInfo, collisionInfo);
            if (profiler_Objects is not null)
            {
                using var count = profiler_Objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            if (!isExiting)
            {
                try
                {
                    using var wait = profiler_Wait?.TimeMeasure() ?? default;
                    if (!timer.IsCompleted)
                        await timer;
                }
                catch (OperationCanceledException)
                {
                }
            }

            return end;
        }
    }
}
