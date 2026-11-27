using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows
{
    internal sealed class StartMenu(MenuUpdate update, MenuExit exit) : SystemFlow(update, exit)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var world = context.GetRequired<WorldData>();
            var controll = context.GetRequired<Controll>();
            var updateInfo = new GameObjectUpdateInfo(world, controll);
            var collisionInfo = new GameObjectCollisionInfo(world);
            using var localContext = new FlowContext(context)
                .With(collisionInfo)
                .With(updateInfo);

            while (true)
            {
                updateInfo.UpdateControll();

                if (updateInfo.Controll.Exit)
                {
                    return await exit.ExecuteAsync(context);
                }

                var end = await update.ExecuteAsync(context);

                if (end.HasException)
                {
                    return end;
                }
            }
        }
    }
}
