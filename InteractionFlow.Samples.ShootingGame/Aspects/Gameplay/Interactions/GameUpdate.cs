using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameSystemReactionPort gameSystemReaction) :
        Interaction(exceptionPort, cancellationPort, gameSystemReaction)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
            var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();
            var end = gameSystemReaction.Update(updateInfo, collisionInfo);
            if (end.HasException)
                return end;

            try
            {
                await Task.Delay(updateInfo.World.DeltaMillisecond, context.Cancellation.GetToken());
            }
            catch (OperationCanceledException)
            {
            }

            return end;
        }
    }
}
