using InteractionFlow.Core.Builders;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Standard.Tests.Interactions
{
    public sealed class SystemFlowHandlerTests
    {
        [Fact]
        public async Task DisposeWarnsForRemainingExecutionAndStillDisposesScope()
        {
            using var listener = new WarningListener();
            Trace.Listeners.Add(listener);
            var pending = new TaskCompletionSource<InteractionEnd>(TaskCreationOptions.RunContinuationsAsynchronously);
            var completed = new TaskCompletionSource<InteractionEnd>(TaskCreationOptions.RunContinuationsAsynchronously);
            var calls = 0;
            var flow = new ProbeFlow(() => ++calls == 1 ? pending.Task : completed.Task);
            var ownedScope = new TestScope();
            using var handler = new SystemFlowHandler<IFlowContext>(new ScopeHandler(ownedScope, ownedScope), flow);
            using var context = new FlowContext();
            try
            {
                var first = handler.ExecuteAsync(context);
                var second = handler.ExecuteAsync(context);
                completed.SetResult(null!);
                await second;

                // 最後に開始した実行が完了していても、先行する未完了の実行を検出する。
                handler.Dispose();
                Assert.True(ownedScope.IsDisposed);
                Assert.False(first.IsCompleted);
                Assert.Contains("1 execution(s)", Assert.Single(listener.Warnings));
                handler.Dispose();
                Assert.Single(listener.Warnings);
                await Assert.ThrowsAsync<ObjectDisposedException>(() => handler.ExecuteAsync(context));
                pending.SetResult(null!);
                await first;
            }
            finally
            {
                pending.TrySetResult(null!);
                completed.TrySetResult(null!);
                Trace.Listeners.Remove(listener);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DisposeAfterCompletionDoesNotWarnEvenWhenExecutionFails(bool fails)
        {
            using var listener = new WarningListener();
            Trace.Listeners.Add(listener);
            var ownedScope = new TestScope();
            using var handler = new SystemFlowHandler<IFlowContext>(new ScopeHandler(ownedScope, ownedScope),
                new ProbeFlow(() => fails
                    ? Task.FromException<InteractionEnd>(new InvalidOperationException("Expected failure."))
                    : Task.FromResult<InteractionEnd>(null!)));
            using var context = new FlowContext();
            try
            {
                if (fails)
                    await Assert.ThrowsAsync<InvalidOperationException>(() => handler.ExecuteAsync(context));
                else
                    await handler.ExecuteAsync(context);

                handler.Dispose();
                Assert.True(ownedScope.IsDisposed);
                Assert.Empty(listener.Warnings);
            }
            finally
            {
                Trace.Listeners.Remove(listener);
            }
        }

        private sealed class ProbeFlow(Func<Task<InteractionEnd>> execute) : SystemFlow
        {
            protected override Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context) => execute();
        }

        private sealed class TestScope : IServiceProvider, IDisposable
        {
            public bool IsDisposed { get; private set; }
            public object? GetService(Type serviceType) => null;
            public void Dispose() => IsDisposed = true;
        }

        private sealed class WarningListener : TraceListener
        {
            public ConcurrentQueue<string> Warnings { get; } = new();
            public override void Write(string? message) { }
            public override void WriteLine(string? message) { }
            public override void TraceEvent(TraceEventCache? eventCache, string source, TraceEventType eventType,
                int id, string? message)
            {
                if (eventType == TraceEventType.Warning && message?.StartsWith("SystemFlowHandler was disposed") == true)
                    Warnings.Enqueue(message);
            }
        }
    }
}
