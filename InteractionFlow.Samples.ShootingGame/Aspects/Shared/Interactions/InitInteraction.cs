using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Interactions
{
    internal sealed class InitInteraction(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameObjectStorage gameObjectStorage,
        IGameSystemReactionPort gameSystemReaction,
        IPerformanceProfilerBag profilers) :
        Interaction<FlowContext>(exceptionPort, cancellationPort, gameObjectStorage, gameSystemReaction, profilers)
    {
        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(FlowContext context)
        {
            var player = gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id)));
            player.ThrowIfError();

            gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Enemy(id)));

            profilers.SetEnabled<GameMetrics.Frame>(true);
            profilers.SetEnabled<GameMetrics.Wait>(true);
            profilers.SetEnabled<GameMetrics.Objects>(true);
            profilers.SetEnabled<GameMetrics.ObjectUpdate>(true);
            profilers.SetEnabled<GameMetrics.Collision>(true);
            profilers.SetEnabled<GameMetrics.Registration>(true);
            var objects = profilers.GetProfiler<GameMetrics.Objects>();
            if (objects is not null)
            {
                using var count = objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            context
                .With(player.Value)
                .With(new Controll())
                .With(new ControllView())
                .With(new WorldData() { DeltaSeconds = 1f / 60f, Size = new(200, 200), Pivot = new(0.5f, 0.1f) })
                .With(new DrawSystem());

            return ValueTask.FromResult(gameSystemReaction.Init());
        }
    }
}
