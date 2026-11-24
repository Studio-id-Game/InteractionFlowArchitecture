using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using System.Diagnostics;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows
{
    internal sealed class ViewLoop(ViewOpen open, ViewUpdate update, ViewClose close) : SystemFlow(open, update, close)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            Controll? controll = null;
            InteractionEnd? end = null;

            try
            {
                controll = context.GetRequired<Controll>();
                var controllView = context.GetRequired<ControllView>();

                end = await RunAsync(context, controllView);
            }
            finally
            {
                controll?.Write(default, false, false, false, true);
                var closeEnd = await close.ExecuteAsync(context);
                if (end is null || !end.HasException)
                {
                    end = closeEnd;
                }
            }

            return end;
        }

        private async Task<InteractionEnd> RunAsync(IFlowContext context, ControllView controllView)
        {
            var performance = context.GetRequired<PerformanceData>();
            var end = await open.ExecuteAsync(context);

            if (end.HasException)
            {
                return end;
            }

            while (true)
            {
                var frameStarted = Stopwatch.GetTimestamp();
                end = await update.ExecuteAsync(context);
                var controllData = controllView.Read();
                performance.SetViewFrameTime(Stopwatch.GetElapsedTime(frameStarted));
                if (controllData.Close || end.HasException)
                {
                    return end;
                }
            }
        }
    }
}
