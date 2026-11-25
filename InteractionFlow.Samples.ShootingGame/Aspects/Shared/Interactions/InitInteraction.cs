using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Interactions
{
    internal sealed class InitInteraction(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameObjectStorage gameObjectStorage,
        IGameSystemReactionPort gameSystemReaction) :
        Interaction<FlowContext>(exceptionPort, cancellationPort, gameObjectStorage, gameSystemReaction)
    {
        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(FlowContext context)
        {
            var player = gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id)));
            player.ThrowIfError();

            gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Enemy(id)));

            var performance = new PerformanceData();
            performance.SetGameObjectCount(gameObjectStorage.GetCountSafe());

            context
                .With(player.Value)
                .With(new Controll())
                .With(new ControllView())
                .With(performance)
                .With(new RenderingPerformanceData())
                .With(new WorldData() { DeltaSeconds = 1f / 60f, Size = new(200, 200), Pivot = new(0.5f, 0.1f) })
                .With(new DrawSystem());

            return ValueTask.FromResult(gameSystemReaction.Init());
        }
    }
}
