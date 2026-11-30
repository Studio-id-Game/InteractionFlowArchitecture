using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows
{
    internal sealed class StartMenu(MenuInit init, MenuUpdate update, MenuExit exit) : SystemFlow(init, update, exit)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var world = context.GetRequired<WorldData>();
            var controll = context.GetRequired<Controll>();
            var systemControll = context.GetRequired<GameSystemControll>();
            var controllView = context.TryGet<ControllView>(out var _controllView) ? _controllView : null;
            var updateInfo = new GameObjectUpdateInfo(world, controll, controllView);
            var collisionInfo = new GameObjectCollisionInfo(world);
            using var startMenuContext = new FlowContext(context)
                .With(collisionInfo)
                .With(updateInfo);

            var end = await init.ExecuteAsync(startMenuContext);

            if (end.HasException)
            {
                return end;
            }

            while (true)
            {
                updateInfo.UpdateControll();

                if (systemControll.NextScene != GameSystemControll.GameScene.None)
                {
                    break;
                }

                if (updateInfo.Input.Exit)
                {
                    systemControll.SetNextScene(GameSystemControll.GameScene.ExitGame);
                    break;
                }

                end = await update.ExecuteAsync(startMenuContext);

                if (end.HasException)
                {
                    return end;
                }
            }

            end = await exit.ExecuteAsync(startMenuContext);
            while (!end.HasException && !systemControll.IsExitCompleted)
                end = await update.ExecuteAsync(startMenuContext);
            return end;
        }
    }
}
