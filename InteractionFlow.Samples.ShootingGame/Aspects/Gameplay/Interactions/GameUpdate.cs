using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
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
        IGameObjectStorage gameObjectStorage,
        IPlayerReactionPort playerReaction,
        IGameSystemReactionPort gameSystemReaction) :
        Interaction(exceptionPort, cancellationPort, gameObjectStorage, playerReaction, gameSystemReaction)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            return await context.AsResult()
                .Then(context =>
                {
                    var player = context.GetRequired<Player>();
                    var controllData = context.GetRequired<ControllData>();
                    var end = playerReaction.ApplyControll(player, controllData);
                    return end.Result.WithValue((context, end));
                })
                .Then(arg =>
                {
                    var (context, end) = arg;
                    var collisionInfo = context.GetRequired<GameObjectCollisionInfo>();
                    var updateInfo = context.GetRequired<GameObjectUpdateInfo>();
                    end = gameSystemReaction.Update(updateInfo, collisionInfo);
                    return end.Result.WithValue((context, end, updateInfo));

                })
                .Resolve(async arg =>
                {
                    var (context, end, updateInfo) = arg;
                    try
                    {
                        await Task.Delay(updateInfo.World.DeltaMillisecond, context.Cancellation.GetToken());
                        return end;
                    }
                    catch (OperationCanceledException)
                    {
                        return end;
                    }
                },
                e => throw e);
        }
    }
}
