using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Production bags share state process-wide, including reset callbacks.
    [CollectionDefinition("Profiler lifecycle", DisableParallelization = true)]
    public sealed class ProfilerLifecycleCollection { }

    [Collection("Profiler lifecycle")]
    public sealed class ProfilerLifecycleTests
    {
        [Fact]
        public void BagKeepsReferencesAcrossEnableDisableAndReset()
        {
            var bag = new PerformanceProfilerBag();
            bag.SetEnabled<CustomMetric>(false);
            var profiler = Assert.IsType<PerformanceProfiler>(bag.GetProfiler<CustomMetric>());
            var custom = Assert.IsType<CustomMetric>(bag.GetCustomProfiler<CustomMetric>());
            Assert.False(profiler.IsEnabled);
            Assert.False(custom.IsEnabled);

            try
            {
                custom.Record();
                Assert.Equal(0, custom.Count);
                bag.SetEnabled<CustomMetric>(true);
                Assert.Same(profiler, bag.GetProfiler<CustomMetric>());
                Assert.Same(custom, bag.GetCustomProfiler<CustomMetric>());
                Assert.True(profiler.IsEnabled);
                Assert.True(custom.IsEnabled);
                using (var count = profiler.CountMeasure()) count.Set(7);
                custom.Record();

                bag.SetEnabled<CustomMetric>(false);
                Assert.Same(profiler, bag.GetProfiler<CustomMetric>());
                Assert.Same(custom, bag.GetCustomProfiler<CustomMetric>());
                using (var count = profiler.CountMeasure()) count.Set(100);
                custom.Record();
                Assert.Equal(7, profiler.GetCountSnapshot().Total);
                Assert.Equal(1, custom.Count);

                bag.SetEnabled<CustomMetric>(true);
                using (var count = profiler.CountMeasure()) count.Set(9);
                profiler.Clear();
                custom.Clear();
                Assert.True(profiler.IsEnabled);
                Assert.True(custom.IsEnabled);
                Assert.Equal(default, profiler.GetCountSnapshot());
                Assert.Equal(0, custom.Count);

                using (var count = profiler.CountMeasure()) count.Set(11);
                custom.Record();
                bag.ForceResetMemoryState();
                Assert.Same(profiler, bag.GetProfiler<CustomMetric>());
                Assert.Same(custom, bag.GetCustomProfiler<CustomMetric>());
                Assert.False(profiler.IsEnabled);
                Assert.False(custom.IsEnabled);
                Assert.Equal(default, profiler.GetCountSnapshot());
                Assert.Equal(0, custom.Count);
            }
            finally
            {
                bag.ForceResetMemoryState();
            }
        }

        public enum ScopeKind { Time, Count, TimeBatch, CountBatch }

        [Theory]
        [InlineData(ScopeKind.Time, false)]
        [InlineData(ScopeKind.Count, false)]
        [InlineData(ScopeKind.TimeBatch, false)]
        [InlineData(ScopeKind.CountBatch, false)]
        [InlineData(ScopeKind.Time, true)]
        [InlineData(ScopeKind.Count, true)]
        [InlineData(ScopeKind.TimeBatch, true)]
        [InlineData(ScopeKind.CountBatch, true)]
        public void ScopesRetainTheStateAtMeasureCall(ScopeKind kind, bool initiallyEnabled)
        {
            var bag = new TestProfilerBag();
            var profiler = bag.GetProfiler<CustomMetric>()!;
            bag.SetEnabled<CustomMetric>(initiallyEnabled);
            Action toggle = () => bag.SetEnabled<CustomMetric>(!initiallyEnabled);

            switch (kind)
            {
                case ScopeKind.Time:
                    using (var scope = profiler.TimeMeasure())
                    {
                        toggle();
                        Assert.Equal(initiallyEnabled, scope.IsEnabled);
                    }
                    break;
                case ScopeKind.Count:
                    using (var scope = profiler.CountMeasure())
                    {
                        toggle();
                        Assert.Equal(initiallyEnabled, scope.IsEnabled);
                        scope.Set(7);
                    }
                    break;
                case ScopeKind.TimeBatch:
                    using (var scope = profiler.TimeBatchMeasure())
                    {
                        toggle();
                        Assert.Equal(initiallyEnabled, scope.IsEnabled);
                        scope.Start();
                        scope.Stop();
                    }
                    break;
                case ScopeKind.CountBatch:
                    using (var scope = profiler.CountBatchMeasure())
                    {
                        toggle();
                        Assert.Equal(initiallyEnabled, scope.IsEnabled);
                        scope.Set(7);
                    }
                    break;
            }

            var snapshot = profiler.GetCountSnapshot();
            Assert.Equal(initiallyEnabled ? 1 : 0, snapshot.SampleCount);
            if (initiallyEnabled && kind is ScopeKind.Count or ScopeKind.CountBatch)
                Assert.Equal(7, snapshot.Total);
        }

        [Fact]
        public async Task GameUpdateAndGridReactionCanBeBuiltBeforeProfilingIsEnabled()
        {
            using var storage = new GameObjectStorage();
            storage.GetOrCreateSafe(GameObjectId.New(id => new Probe(id))).ThrowIfError();
            var bag = new TestProfilerBag();
            var system = new GameplayCollisionGridReaction(storage, bag);
            var update = new GameUpdate(new ConsoleExceptionHandling(), new ConsoleCancellationHandling(),
                system, storage, bag);
            bag.EnableGame();
            var world = new WorldData() { DeltaSeconds = 0 };
            using var context = new FlowContext()
                .With(GameplayTestSupport.CreateSystemControll())
                .With(new GameObjectUpdateInfo(world, new Controll()))
                .With(new GameObjectCollisionInfo(world));

            var end = await update.ExecuteAsync(context);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal(1, bag.GetProfiler<GameMetrics.Frame>()!.GetTimeSnapshot().SampleCount);
            Assert.Equal(1, bag.GetProfiler<GameMetrics.Wait>()!.GetTimeSnapshot().SampleCount);
            Assert.Equal(1, bag.GetProfiler<GameMetrics.Objects>()!.GetCountSnapshot().Max);
            Assert.Equal(1, bag.GetProfiler<GameMetrics.ObjectUpdate>()!.GetTimeSnapshot().SampleCount);
            Assert.Equal(1, bag.GetProfiler<GameMetrics.Collision>()!.GetTimeSnapshot().SampleCount);
            Assert.Equal(1, bag.GetProfiler<GameMetrics.Registration>()!.GetTimeSnapshot().SampleCount);
        }

        [Fact]
        public void NullBagStillReturnsNullWhenEnabled()
        {
            var bag = new PerformanceProfilerBagNull();
            bag.SetEnabled<CustomMetric>(true);
            Assert.Null(bag.GetProfiler<CustomMetric>());
            Assert.Null(bag.GetCustomProfiler<CustomMetric>());
        }

        internal sealed class CustomMetric : PerformanceProfilerCustom
        {
            public CustomMetric() { }
            public int Count { get; private set; }
            public void Record() { if (IsEnabled) Count++; }
            public override void Clear() => Count = 0;
        }

        private sealed class Probe(GameObjectId id) : GameObject(id)
        {
            public override float HitRadius => 1;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) { }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) { }
        }
    }
}
