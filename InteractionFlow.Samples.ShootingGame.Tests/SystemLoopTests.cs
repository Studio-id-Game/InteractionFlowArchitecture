using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class SystemLoopTests
    {
        [Fact]
        public async Task RepeatedExitInputCompletesSystemLoopAndNotifiesViewWithinTenSeconds()
        {
            var builder = new ScopeBuilder();
            builder.Apply(new GridGameplayProfile()).Apply(new SharedProfile())
                .Apply(new ProfilingProfile(useNullProfiler: true))
                .UseFunction<IExceptionPort<Exception>, ConsoleExceptionHandling>()
                .UseFunction<ICancellationPort, ConsoleCancellationHandling>();
            using var scope = builder.BuildScope();
            using var init = scope.BuildSystemFlow<InitSystemFlow, FlowContext>();
            using var system = scope.BuildSystemFlow<SystemLoop, IFlowContext>();
            using var context = new FlowContext();
            var initialized = await init.ExecuteAsync(context);
            Assert.False(initialized.HasException, initialized.Exception?.ToString());
            var input = context.GetRequired<Controll>();
            var view = context.GetRequired<ControllView>();

            // 実ウィンドウを使わず準備完了を通知し、起動後のExitによる全体終了を検証する。
            Assert.True(input.NotifyViewReady());

            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(10));
            var run = system.ExecuteAsync(context);
            try
            {
                while (!run.IsCompleted)
                {
                    timeout.Token.ThrowIfCancellationRequested();
                    input.Write(default, false, false, false, true);
                    await Task.WhenAny(run, Task.Delay(10, timeout.Token)).WaitAsync(timeout.Token);
                }

                var end = await run.WaitAsync(timeout.Token);
                Assert.False(end.HasException, end.Exception?.ToString());
                Assert.True(view.Read().Close);
            }
            finally
            {
                if (!run.IsCompleted)
                {
                    context.Cancellation.Cancel();
                    await run.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
                }
            }
        }
    }
}
