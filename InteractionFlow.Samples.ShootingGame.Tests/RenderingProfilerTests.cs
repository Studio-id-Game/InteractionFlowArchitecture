using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using System;
using System.Threading;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class RenderingProfilerTests
    {
        [Theory]
        [InlineData(RenderingProfileMode.Off, false, false, false)]
        [InlineData(RenderingProfileMode.Frame, true, false, false)]
        [InlineData(RenderingProfileMode.SampledShapes, true, true, false)]
        [InlineData(RenderingProfileMode.SampledCalls, true, true, true)]
        [InlineData(RenderingProfileMode.AllShapes, true, true, false)]
        public void ModeSelectsFrameCommandAndCallMeasurements(RenderingProfileMode mode, bool coarse, bool detail, bool calls)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(mode);
            profiler.NextCommand();
            using (profiler.Measure(RenderingPhase.StorageRead)) Thread.SpinWait(1000);
            using (profiler.Measure(RenderingPhase.Geometry)) Thread.SpinWait(1000);
            using (profiler.Measure(RenderingPhase.Fill)) Thread.SpinWait(1000);
            profiler.EndFrame();
            var first = reader.CollectPerformance().Rendering;
            Assert.Equal(coarse, first.StorageRead.TotalTime > TimeSpan.Zero);
            Assert.Equal(detail, first.Geometry.TotalTime > TimeSpan.Zero);
            Assert.Equal(calls ? 1 : 0, first.Fill.SampleCount);
        }

        [Theory]
        [InlineData(RenderingProfileMode.SampledShapes)]
        [InlineData(RenderingProfileMode.SampledCalls)]
        public void RotatingSamplingCoversEveryCommand(RenderingProfileMode mode)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            var hits = new int[128];
            for (int frame = 0; frame < 64; frame++)
            {
                profiler.BeginFrame(mode);
                for (int i = 0; i < hits.Length; i++)
                {
                    if (profiler.NextCommand()) hits[i]++;
                    using (profiler.Measure(RenderingPhase.Lookup)) { }
                }
                profiler.EndFrame();
                var snapshot = reader.CollectPerformance().Rendering;
                Assert.Equal(128, snapshot.Commands.Total);
                Assert.Equal(2, snapshot.Lookup.SampleCount);
            }
            Assert.All(hits, hit => Assert.Equal(1, hit));
        }

        [Fact]
        public void ExceptionUnwindsAndBatchPublishesOnce()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(RenderingProfileMode.SampledCalls);
            profiler.NextCommand();
            Assert.Throws<InvalidOperationException>((Action)(() =>
            {
                using var drawing = profiler.Measure(RenderingPhase.Drawing);
                using var fill = profiler.Measure(RenderingPhase.Fill);
                Thread.SpinWait(1000);
                throw new InvalidOperationException();
            }));
            Assert.Equal(default, reader.CollectPerformance());
            profiler.EndFrame();
            var snapshot = reader.CollectPerformance().Rendering;
            Assert.Equal(1, snapshot.Fill.SampleCount);
            Assert.True(snapshot.Drawing.TotalTime >= snapshot.Fill.TotalTime);
            profiler.EndFrame();
            Assert.Equal(default, reader.CollectPerformance());
        }

        [Fact]
        public void AllShapesMeasuresEveryCommandAndFrameBoundaryClearsLocalState()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(RenderingProfileMode.AllShapes);
            for (int i = 0; i < 128; i++)
            {
                Assert.True(profiler.NextCommand());
                Assert.False(profiler.MeasureCalls);
                using (profiler.Measure(RenderingPhase.Lookup)) { }
                profiler.RecordGeometry(32, true, true);
            }
            profiler.EndFrame();
            var result = reader.CollectPerformance().Rendering;
            Assert.Equal(128, result.Lookup.SampleCount);
            Assert.Equal(4096, result.FillCalls.Total);
            profiler.BeginFrame(RenderingProfileMode.Off);
            Assert.False(profiler.NextCommand());
            profiler.EndFrame();
            Assert.Equal(default, reader.CollectPerformance());
        }

        [Fact]
        public void DisablingOneMetricDoesNotDisableOtherMeasurements()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(RenderingProfileMode.Frame);
            profiler.EndFrame();
            reader.CollectPerformance();
            bag.SetEnabled<RenderMetrics.Frame>(false);
            profiler.BeginFrame(RenderingProfileMode.Frame);
            profiler.NextCommand();
            using (profiler.Measure(RenderingPhase.Drawing)) Thread.SpinWait(1000);
            profiler.RecordGeometry(32, true, true);
            profiler.EndFrame();
            var result = reader.CollectPerformance().Rendering;
            Assert.Equal(0, result.Frame.SampleCount);
            Assert.Equal(1, result.Drawing.SampleCount);
            Assert.Equal(1, result.Commands.Total);
            Assert.Equal(32, result.FillCalls.Total);
        }

        [Fact]
        public void SampledCallStatisticsAndFullRequestTotalsRemainSeparate()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(RenderingProfileMode.SampledCalls);
            for (int command = 0; command < 128; command++)
            {
                profiler.NextCommand();
                using (profiler.Measure(RenderingPhase.Lookup)) { }
                for (int edge = 0; edge < 32; edge++)
                {
                    using (profiler.Measure(RenderingPhase.Edge)) { }
                    using (profiler.Measure(RenderingPhase.Fill)) { }
                    using (profiler.Measure(RenderingPhase.Line)) { }
                }
                profiler.RecordGeometry(32, true, true);
                profiler.RecordBlendCalls(2);
            }
            profiler.EndFrame();
            var snapshot = reader.CollectPerformance().Rendering;
            Assert.Equal(128, snapshot.Commands.Total);
            Assert.Equal(2, snapshot.Lookup.SampleCount);
            Assert.Equal(64, snapshot.Edge.SampleCount);
            Assert.Equal(64, snapshot.Fill.SampleCount);
            Assert.Equal(64, snapshot.Line.SampleCount);
            Assert.Equal(4096, snapshot.FillCalls.Total);
            Assert.Equal(4096, snapshot.LineCalls.Total);
            Assert.Equal(256, snapshot.BlendCalls.Total);
        }

        [Fact]
        public void ResetRestoresSamplingAndModeChangesReconfigureMetrics()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            profiler.BeginFrame(RenderingProfileMode.SampledCalls);
            Assert.True(profiler.NextCommand());
            profiler.EndFrame();
            reader.CollectPerformance();
            profiler.BeginFrame(RenderingProfileMode.Frame);
            Assert.False(profiler.NextCommand());
            profiler.EndFrame();
            Assert.Equal(1, reader.CollectPerformance().Rendering.Commands.Total);
            profiler.Reset();
            profiler.BeginFrame(RenderingProfileMode.SampledCalls);
            Assert.True(profiler.NextCommand());
            using (profiler.Measure(RenderingPhase.Fill)) { }
            profiler.EndFrame();
            Assert.Equal(1, reader.CollectPerformance().Rendering.Fill.SampleCount);
        }

        [Theory]
        [InlineData(RenderingProfileMode.Off)]
        [InlineData(RenderingProfileMode.Frame)]
        [InlineData(RenderingProfileMode.SampledShapes)]
        [InlineData(RenderingProfileMode.SampledCalls)]
        [InlineData(RenderingProfileMode.AllShapes)]
        public void WarmFrameBatchingAndConsumptionDoNotAllocate(RenderingProfileMode mode)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var profiler = new RenderingProfiler(bag);
            var reader = new RayLibWindow(storage, bag);
            for (int pass = 0; pass < 2; pass++)
            {
                var start = GC.GetAllocatedBytesForCurrentThread();
                for (int frame = 0; frame < 128; frame++)
                {
                    profiler.BeginFrame(mode);
                    for (int i = 0; i < 64; i++)
                    {
                        profiler.NextCommand();
                        using var geometry = profiler.Measure(RenderingPhase.Geometry);
                        profiler.RecordGeometry(32, true, true);
                    }
                    profiler.EndFrame();
                    reader.CollectPerformance();
                }
                var allocated = GC.GetAllocatedBytesForCurrentThread() - start;
                if (pass == 1) Assert.Equal(0, allocated);
            }
        }
    }
}
