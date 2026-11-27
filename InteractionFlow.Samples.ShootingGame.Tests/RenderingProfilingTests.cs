using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class RenderingProfilingTests
    {
        [Theory]
        [InlineData(RenderingProfileMode.Off, false, false, false)]
        [InlineData(RenderingProfileMode.Frame, true, false, false)]
        [InlineData(RenderingProfileMode.SampledShapes, true, true, false)]
        [InlineData(RenderingProfileMode.SampledCalls, true, true, true)]
        [InlineData(RenderingProfileMode.AllShapes, true, true, false)]
        public void ModesSelectCoarseDetailedAndCallMeasurements(RenderingProfileMode mode, bool coarse, bool detail, bool calls)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag) { ProfileMode = mode };
            owner.ConfigureProfiling();
            Assert.Equal(coarse, bag.GetProfiler<RenderMetrics.Drawing>()!.IsEnabled);
            var handles = owner.GetShapeProfilers();
            Assert.Equal(detail, handles.Lookup!.IsEnabled);
            Assert.Equal(detail, handles.Geometry!.IsEnabled);
            Assert.Equal(detail, handles.Submission!.IsEnabled);
            Assert.Equal(calls, handles.Fill!.IsEnabled);
            Assert.Equal(calls, handles.Line!.IsEnabled);
        }

        [Theory]
        [InlineData(RenderingProfileMode.SampledShapes)]
        [InlineData(RenderingProfileMode.SampledCalls)]
        public void RotatingSamplingCoversEveryCommand(RenderingProfileMode mode)
        {
            var hits = new int[128];
            for (int offset = 0; offset < 64; offset++)
            {
                int samples = 0;
                for (int i = 0; i < hits.Length; i++)
                    if (RayLibWindow.ShouldSample(mode, i, offset)) { samples++; hits[i]++; }
                Assert.Equal(2, samples);
            }
            Assert.All(hits, value => Assert.Equal(1, value));
            for (int i = 0; i < 128; i++)
            {
                Assert.True(RayLibWindow.ShouldSample(RenderingProfileMode.AllShapes, i, 0));
                Assert.False(RayLibWindow.ShouldSample(RenderingProfileMode.Frame, i, 0));
                Assert.False(RayLibWindow.ShouldSample(RenderingProfileMode.Off, i, 0));
            }
        }

        [Fact]
        public void RequestCountsAreOneRefOwnedBatchAndPublishOnDispose()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag);
            owner.ConfigureProfiling();
            var requests = owner.GetRequestCounts();
            Record(ref requests);
            Record(ref requests);
            Assert.Equal(default, owner.CollectPerformance());
            requests.Dispose();
            var snapshot = owner.CollectPerformance().Render;
            Assert.Equal(6, snapshot.FillCalls.Total);
            Assert.Equal(4, snapshot.LineCalls.Total);
            Assert.Equal(4, snapshot.BlendCalls.Total);
            Assert.Equal(2, snapshot.FillCalls.SampleCount);
            requests.Dispose();
            Assert.Equal(default, owner.CollectPerformance());
        }

        private static void Record(ref RaylibShapeRenderer.RequestCounts requests)
        {
            requests.Fill.Set(3);
            requests.Line.Set(2);
            requests.Blend.Set(2);
        }

        [Fact]
        public void DisablingOneMetricDoesNotDisableOtherMeasurements()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag);
            owner.ConfigureProfiling();
            bag.SetEnabled<RenderMetrics.Frame>(false);
            using (bag.GetProfiler<RenderMetrics.Drawing>()?.TimeMeasure() ?? default) Thread.SpinWait(1000);
            var requests = owner.GetRequestCounts();
            requests.Fill.Set(32);
            requests.Dispose();
            var result = owner.CollectPerformance().Render;
            Assert.Equal(0, result.Frame.SampleCount);
            Assert.Equal(1, result.Drawing.SampleCount);
            Assert.Equal(32, result.FillCalls.Total);
        }

        [Fact]
        public void ExceptionalWorkStillPublishesItsMeasurements()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag) { ProfileMode = RenderingProfileMode.SampledCalls };
            owner.ConfigureProfiling();
            var handles = owner.GetShapeProfilers();
            var requests = owner.GetRequestCounts();
            try
            {
                Assert.Throws<InvalidOperationException>((Action)(() =>
                {
                    using var geometry = handles.Geometry?.TimeMeasure() ?? default;
                    Thread.SpinWait(1000);
                    throw new InvalidOperationException();
                }));
                requests.Fill.Set(3);
            }
            finally { requests.Dispose(); }
            var result = owner.CollectPerformance().Render;
            Assert.Equal(1, result.Geometry.SampleCount);
            Assert.True(result.Geometry.TotalTime > TimeSpan.Zero);
            Assert.Equal(3, result.FillCalls.Total);
        }

        [Fact]
        public void ReconfigurationChangesOnlyTheRequestedMode()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag) { ProfileMode = RenderingProfileMode.SampledCalls };
            owner.ConfigureProfiling();
            Assert.True(owner.GetShapeProfilers().Fill!.IsEnabled);
            owner.ProfileMode = RenderingProfileMode.Off;
            owner.ConfigureProfiling();
            Assert.False(owner.GetShapeProfilers().Fill!.IsEnabled);
            Assert.False(bag.GetProfiler<RenderMetrics.Drawing>()!.IsEnabled);
            owner.ProfileMode = RenderingProfileMode.AllShapes;
            owner.ConfigureProfiling();
            Assert.True(owner.GetShapeProfilers().Geometry!.IsEnabled);
            Assert.False(owner.GetShapeProfilers().Fill!.IsEnabled);
        }

        [Theory]
        [InlineData(RenderingProfileMode.Off)]
        [InlineData(RenderingProfileMode.Frame)]
        [InlineData(RenderingProfileMode.SampledShapes)]
        [InlineData(RenderingProfileMode.SampledCalls)]
        [InlineData(RenderingProfileMode.AllShapes)]
        public async Task WarmScopeUseAndConsumptionDoNotAllocate(RenderingProfileMode mode)
        {
            var result = await AllocationTestProcess.RunAsync(mode, TestContext.Current.CancellationToken);
            Assert.True(result.ExitCode == 0, result.Output);
            Assert.Contains(AllocationTestProcess.SuccessMessage, result.Output);
        }

        [Fact]
        public async Task IsolatedMeasurementRejectsAllocationsAfterWarmup()
        {
            var result = await AllocationTestProcess.RunAsync(RenderingProfileMode.Frame,
                TestContext.Current.CancellationToken, allocateDuringMeasurement: true);
            Assert.NotEqual(0, result.ExitCode);
            Assert.Contains("Measurement block 1 allocated", result.Output);
        }

        internal static void MeasureAllocations(RenderingProfileMode mode, bool allocateDuringMeasurement)
        {
            const int requiredStableBlocks = 5;
            const int maximumWarmupBlocks = 100;
            const int measurementBlocks = 10;
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            var owner = new RayLibWindow(storage, bag) { ProfileMode = mode };
            owner.ConfigureProfiling();
            var stableBlocks = 0;
            for (int block = 0; block < maximumWarmupBlocks && stableBlocks < requiredStableBlocks; block++)
            {
                stableBlocks = MeasureBlock(bag, owner, mode, false) == 0 ? stableBlocks + 1 : 0;
            }

            if (stableBlocks < requiredStableBlocks)
                throw new InvalidOperationException($"Warmup did not stabilize within {maximumWarmupBlocks} blocks.");

            // Warmup may adapt; every subsequent measurement must pass without retries.
            for (int block = 1; block <= measurementBlocks; block++)
            {
                var allocated = MeasureBlock(bag, owner, mode, allocateDuringMeasurement);
                if (allocated != 0)
                    throw new InvalidOperationException($"Measurement block {block} allocated {allocated} bytes ({mode}).");
            }
        }

        private static long MeasureBlock(IPerformanceProfilerBag bag, RayLibWindow owner,
            RenderingProfileMode mode, bool allocate)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            for (int frame = 0; frame < 128; frame++)
            {
                Produce(bag, owner, mode, frame & 63);
                owner.CollectPerformance();
                // Negative control: allocations introduced after warmup must still fail the test.
                if (allocate) GC.KeepAlive(new byte[32]);
            }
            return GC.GetAllocatedBytesForCurrentThread() - before;
        }

        private static void Produce(IPerformanceProfilerBag bag, RayLibWindow owner, RenderingProfileMode mode, int offset)
        {
            using var frame = bag.GetProfiler<RenderMetrics.Frame>()?.TimeMeasure() ?? default;
            var handles = owner.GetShapeProfilers();
            var noHandles = default(RaylibShapeRenderer.ShapeProfilers);
            using var commands = bag.GetProfiler<RenderMetrics.Commands>()?.CountBatchMeasure() ?? default;
            var requests = owner.GetRequestCounts();
            try
            {
                for (int i = 0; i < 64; i++)
                {
                    commands.Set(1);
                    ref readonly var commandProfilers = ref (
                        RayLibWindow.ShouldSample(mode, i, offset) ? ref handles : ref noHandles);
                    using var geometry = commandProfilers.Geometry?.TimeMeasure() ?? default;
                    Record(ref requests);
                }
            }
            finally { requests.Dispose(); }
        }
    }
}
