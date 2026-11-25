using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using System;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class PerformanceSnapshotTests
    {
        [Fact]
        public void AggregationWeightsSamplesAndIgnoresEmptyMinima()
        {
            var first = new PerformanceProfiler.TimeSnapshot(2, 10, 30, 40);
            var second = new PerformanceProfiler.TimeSnapshot(1, 20, 20, 20);
            Assert.Equal(first, default(PerformanceProfiler.TimeSnapshot).Add(first));
            Assert.Equal(first, first.Add(default));
            Assert.Equal(new PerformanceProfiler.TimeSnapshot(3, 10, 30, 60), first.Add(second));
            var count = new PerformanceProfiler.CountSnapshot(2, -4, -1, -5);
            Assert.Equal(count, default(PerformanceProfiler.CountSnapshot).Add(count));
            Assert.Equal(new PerformanceProfiler.CountSnapshot(3, -4, 2, -3), count.Add(new(1, 2, 2, 2)));
        }

        [Fact]
        public void NullImplementationProducesEmptyReports()
        {
            using var storage = new GameObjectStorage();
            var bag = new PerformanceProfilerBagNull();
            var profiler = new RenderingProfiler(bag);
            profiler.BeginFrame(RenderingProfileMode.SampledCalls);
            Assert.False(profiler.NextCommand());
            using (profiler.Measure(RenderingPhase.Drawing)) { }
            profiler.RecordGeometry(32, true, true);
            profiler.EndFrame();
            Assert.Equal(default, new RayLibWindow(storage, bag).CollectPerformance());
        }

        [Fact]
        public void WindowIsTheConsumerAndCapturedReportsStayIndependent()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            var window = new RayLibWindow(storage, bag);
            using (var count = bag.GetProfiler<GameMetrics.Objects>()!.CountMeasure()) count.Set(3);
            var first = window.CollectPerformance();
            using (var count = bag.GetProfiler<GameMetrics.Objects>()!.CountMeasure()) count.Set(7);
            var second = window.CollectPerformance();
            Assert.Equal(3, first.Game.Objects.Max);
            Assert.Equal(7, second.Game.Objects.Max);
            Assert.Equal(default, window.CollectPerformance());
            Assert.Equal(3, first.Game.Objects.Max);
        }
    }
}
