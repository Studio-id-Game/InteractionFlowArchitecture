using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows
{
    internal sealed class ViewLoop(ViewOpen open, ViewUpdate update, ViewClose close) : SystemFlow(open, update, close)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            InteractionEnd? end = null;

            var world = context.GetRequired<WorldData>();
            var controll = context.GetRequired<Controll>();
            var controllView = context.GetRequired<ControllView>();
            var updateInfo = new ViewUpdateInfo(world, controllView, controll);
            using var viewContext = new FlowContext(context)
                .With(updateInfo);

            var failed = true;
            try
            {
                end = await RunAsync(viewContext, updateInfo);
                failed = end.HasException;
            }
            finally
            {
                controll?.Write(default, false, false, false, true);
                try
                {
                    var closeEnd = await close.ExecuteAsync(viewContext);
                    if (end is null || !end.HasException)
                    {
                        end = closeEnd;
                    }
                }
                catch when (failed) { }
            }

            return end;
        }

        private async Task<InteractionEnd> RunAsync(IFlowContext context, ViewUpdateInfo updateInfo)
        {
            var end = await open.ExecuteAsync(context);

            if (end.HasException)
            {
                return end;
            }

            while (true)
            {
                updateInfo.UpdateInput();
                end = await update.ExecuteAsync(context);
                if (updateInfo.Input.Close || end.HasException)
                {
                    return end;
                }
            }
        }
    }
}
