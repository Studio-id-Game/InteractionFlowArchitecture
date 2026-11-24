using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameSystemReactionPort gameSystemReaction,
        IGameObjectStorage gameObjectStorage) :
        Interaction(exceptionPort, cancellationPort, gameSystemReaction, gameObjectStorage)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
            var timer = Task.Delay(updateInfo.World.DeltaMillisecond, context.Cancellation.GetToken());

            var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();
            var performance = context.GetRequired<PerformanceData>();

            var end = gameSystemReaction.Update(updateInfo, collisionInfo, performance);
            performance.SetGameObjectCount(gameObjectStorage.GetCountSafe());

            try
            {
                await timer;
            }
            catch (OperationCanceledException)
            {
            }

            return end;
        }
    }
}
