using InteractionFlow.Core.Entities;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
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
                var controllData = new RefEntry<ControllData>(controll.Read());
                using var localContext = new FlowContext(context)
                    .With(new GameObjectCollisionInfo(world))
                    .With(new GameObjectUpdateInfo(world))
                    .With(controllData);

                while (true)
                {
                    controllData.Value = controll.Read();

                    if (controllData.Value.Exit)
                    {
                        return await gameExit.ExecuteAsync(localContext);
                    }

                    var end = await gameUpdate.ExecuteAsync(localContext);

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
