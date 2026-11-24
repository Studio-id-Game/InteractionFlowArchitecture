using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Diagnostics;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows
{
    internal sealed class GameLoop(GameUpdate gameUpdate, GameExit gameExit) : SystemFlow(gameUpdate, gameExit)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            ControllView? controllView = null;
            try
            {
                controllView = context.GetRequired<ControllView>();
                var world = context.GetRequired<WorldData>();
                var controll = context.GetRequired<Controll>();
                var performance = context.GetRequired<PerformanceData>();
                var updateInfo = new GameObjectUpdateInfo(world, controll);
                using var localContext = new FlowContext(context)
                    .With(new GameObjectCollisionInfo(world))
                    .With(updateInfo);

                while (true)
                {
                    var frameStarted = Stopwatch.GetTimestamp();
                    updateInfo.UpdateControll();

                    if (updateInfo.Controll.Exit)
                    {
                        return await gameExit.ExecuteAsync(localContext);
                    }

                    var end = await gameUpdate.ExecuteAsync(localContext);
                    performance.SetGameFrameTime(Stopwatch.GetElapsedTime(frameStarted));

                    if (end.HasException)
                    {
                        return end;
                    }
                }
            }
            finally
            {
                controllView?.Write(true);
            }
        }
    }
}
