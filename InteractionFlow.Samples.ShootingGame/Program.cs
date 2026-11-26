using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Numerics;
using System.Threading;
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
            using var gameLoop = scope.BuildSystemFlow<GameLoop, IFlowContext>();
            using var viewLoop = scope.BuildSystemFlow<ViewLoop, IFlowContext>();

            using var context = new FlowContext();

            var initEnd = await init.ExecuteAsync(context);

            if (initEnd.HasException)
            {
                Console.WriteLine(initEnd.Exception!.ToString());
                return 1;
            }

            var gameLoopTask = gameLoop.ExecuteAsync(context);

            InteractionEnd viewEnd, gameEnd;

            try
            {
                viewEnd = await viewLoop.ExecuteAsync(context);
                gameEnd = await gameLoopTask;
            }
            catch (Exception)
            {
                if (!gameLoopTask.IsCompleted)
                {
                    await gameLoopTask;
                }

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

        static async Task TestControll(IFlowContext context, CancellationToken cancellation)
        {
            try
            {
                var controll = context.GetRequired<Controll>();
                while (true)
                {
                    var key = await Task.Run(async () => Console.ReadKey(true), cancellation);
                    var move = Vector2.Zero;
                    var exit = false;
                    switch (key.Key)
                    {
                        case ConsoleKey.W:
                            move = new Vector2(0, 1);
                            break;
                        case ConsoleKey.A:
                            move = new Vector2(-1, 0);
                            break;
                        case ConsoleKey.S:
                            move = new Vector2(0, -1);
                            break;
                        case ConsoleKey.D:
                            move = new Vector2(1, 0);
                            break;
                        case ConsoleKey.Escape:
                            exit = true;
                            break;
                    }

                    controll.Write(move, false, false, false, exit);
                }
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }

        static async Task TestView(IFlowContext context, CancellationToken cancellation)
        {
            var player = context.GetRequired<Player>();
            while (true)
            {
                if (cancellation.IsCancellationRequested) return;
                Console.Clear();
                Console.WriteLine(player.Position);
                try
                {
                    await Task.Delay(1000 / 15, cancellation);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }
        }
    }
}
