using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Runtime.ExceptionServices;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame
{
    internal class Program
    {
        static async Task<int> Main(string[] args)
        {
            var builder = new ScopeBuilder();
            builder
                .Apply(new GridGameplayProfile())
                .Apply(new SharedProfile())
                .Apply(new ProfilingProfile())
                .Apply(new ViewProfile())
                .UseFunction<ICancellationPort, ConsoleCancellationHandling>()
                .UseFunction<IExceptionPort<Exception>, ConsoleExceptionHandling>();

            using var scope = builder.BuildScope();
            using var init = scope.BuildSystemFlow<InitSystemFlow, FlowContext>();
            using var gameLoop = scope.BuildSystemFlow<SystemLoop, IFlowContext>();
            using var viewLoop = scope.BuildSystemFlow<ViewLoop, IFlowContext>();

            using var context = new FlowContext();

            var initEnd = await init.ExecuteAsync(context);

            if (initEnd.HasException)
            {
                Console.WriteLine(initEnd.Exception!.ToString());
                return 1;
            }

            var gameLoopTask = gameLoop.ExecuteAsync(context);

            InteractionEnd? viewEnd = null;
            InteractionEnd gameEnd;

            try
            {
                viewEnd = await viewLoop.ExecuteAsync(context);
                gameEnd = await gameLoopTask;
            }
            catch (Exception)
            {
                // Observe the started task even if it has already faulted, keeping the earlier failure.
                try { await gameLoopTask; }
                catch { }

                if (viewEnd?.HasException == true)
                    ExceptionDispatchInfo.Capture(viewEnd.Exception!).Throw();
                throw;
            }

            if (viewEnd.HasException || gameEnd.HasException)
            {
                Console.WriteLine("View : " + (viewEnd.Exception?.ToString() ?? "Success"));
                Console.WriteLine("Game : " + (gameEnd.Exception?.ToString() ?? "Success"));
                return 1;
            }
            else
            {
                return 0;
            }
        }
    }
}
