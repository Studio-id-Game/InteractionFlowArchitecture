using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using System;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class RenderingProfilerTests
    {
        [Theory]
        [InlineData(RenderingPerformanceData.ProfileMode.Off, false, false, false)]
        [InlineData(RenderingPerformanceData.ProfileMode.Frame, true, false, false)]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledShapes, true, true, false)]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledCalls, true, true, true)]
        [InlineData(RenderingPerformanceData.ProfileMode.AllShapes, true, true, false)]
        public void MeasuresFrameCommandAndCallPhasesAccordingToMode(
            RenderingPerformanceData.ProfileMode mode, bool frameEnabled, bool commandEnabled, bool callEnabled)
        {
            var profiler = new RenderingProfiler();
            profiler.BeginFrame(mode);
            profiler.NextCommand();
            using (profiler.Measure(RenderingPhase.StorageRead))
                System.Threading.Thread.SpinWait(1000);
            using (profiler.Measure(RenderingPhase.Geometry))
                System.Threading.Thread.SpinWait(1000);
            using (profiler.Measure(RenderingPhase.Fill))
                System.Threading.Thread.SpinWait(1000);

            var first = profiler.GetSnapshot();
            Assert.Equal(frameEnabled, first.StorageReadTime > TimeSpan.Zero);
            Assert.Equal(commandEnabled, first.SampledGeometryTime > TimeSpan.Zero);
            Assert.Equal(callEnabled, first.SampledFillTime > TimeSpan.Zero);
            Assert.Equal(callEnabled ? 1 : 0, first.SampledFillCalls);

            // The next command is unsampled, except in AllShapes mode.
            profiler.NextCommand();
            using (profiler.Measure(RenderingPhase.Geometry))
                System.Threading.Thread.SpinWait(1000);
            using (profiler.Measure(RenderingPhase.Fill))
                System.Threading.Thread.SpinWait(1000);
            var second = profiler.GetSnapshot();
            Assert.Equal(mode == RenderingPerformanceData.ProfileMode.AllShapes,
                second.SampledGeometryTime > first.SampledGeometryTime);
            Assert.Equal(first.SampledFillTime, second.SampledFillTime);
            Assert.Equal(first.SampledFillCalls, second.SampledFillCalls);
        }

        [Fact]
        public void ScopesRecordNestedTimeAndUnwindOnException()
        {
            var profiler = new RenderingProfiler();
            profiler.BeginFrame(RenderingPerformanceData.ProfileMode.SampledCalls);
            Assert.True(profiler.NextCommand());
            Assert.Throws<InvalidOperationException>((Action)(() =>
            {
                using var drawing = profiler.Measure(RenderingPhase.Drawing);
                using var fill = profiler.Measure(RenderingPhase.Fill);
                System.Threading.Thread.SpinWait(1000);
                throw new InvalidOperationException();
            }));
            var result = profiler.GetSnapshot();
            Assert.True(result.SampledFillTime > TimeSpan.Zero);
            Assert.True(result.DrawingTime >= result.SampledFillTime);
            Assert.Equal(1, result.SampledFillCalls);
        }

        [Theory]
        [InlineData(RenderingPerformanceData.ProfileMode.Off)]
        [InlineData(RenderingPerformanceData.ProfileMode.Frame)]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledShapes)]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledCalls)]
        [InlineData(RenderingPerformanceData.ProfileMode.AllShapes)]
        public void ReusingProfilerAndScopesDoesNotAllocate(RenderingPerformanceData.ProfileMode mode)
        {
            var profiler = new RenderingProfiler();
            for (int pass = 0; pass < 2; pass++)
            {
                var before = GC.GetAllocatedBytesForCurrentThread();
                for (int frame = 0; frame < 128; frame++)
                {
                    profiler.BeginFrame(mode);
                    using var drawing = profiler.Measure(RenderingPhase.Drawing);
                    for (int command = 0; command < 64; command++)
                    {
                        profiler.NextCommand();
                        using var geometry = profiler.Measure(RenderingPhase.Geometry);
                        profiler.RecordGeometry(32, true, true);
                    }
                }
                var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                if (pass == 1) Assert.Equal(0, allocated);
            }
        }

        [Fact]
        public void DetailedCallCountersOnlyIncludeSelectedCommands()
        {
            var profiler = new RenderingProfiler();
            profiler.BeginFrame(RenderingPerformanceData.ProfileMode.SampledCalls);
            for (int i = 0; i < 128; i++)
            {
                profiler.NextCommand();
                using (profiler.Measure(RenderingPhase.Edge)) { }
                using (profiler.Measure(RenderingPhase.Fill)) { }
                using (profiler.Measure(RenderingPhase.Line)) { }
                profiler.RecordGeometry(1, true, true);
            }
            var result = profiler.GetSnapshot();
            Assert.Equal(128, result.FillCalls);
            Assert.Equal(128, result.LineCalls);
            Assert.Equal(2, result.SampledEdges);
            Assert.Equal(2, result.SampledFillCalls);
            Assert.Equal(2, result.SampledLineCalls);
        }

        [Fact]
        public void FrameBoundaryClearsResultsAndOffIgnoresRecording()
        {
            var profiler = new RenderingProfiler();
            profiler.BeginFrame(RenderingPerformanceData.ProfileMode.SampledCalls);
            profiler.NextCommand();
            profiler.RecordGeometry(32, true, true);
            profiler.RecordBlendCalls(2);
            using (profiler.Measure(RenderingPhase.Edge)) { }
            Assert.Equal(32, profiler.GetSnapshot().FillCalls);
            Assert.Equal(1, profiler.GetSnapshot().SampledEdges);

            profiler.BeginFrame(RenderingPerformanceData.ProfileMode.Frame);
            var frame = profiler.GetSnapshot();
            Assert.Equal(1, frame.Frames);
            Assert.Equal(0, frame.Commands);
            Assert.Equal(0, frame.FillCalls);
            Assert.Equal(0, frame.SampledEdges);

            profiler.Reset();
            Assert.False(profiler.NextCommand());
            using (profiler.Measure(RenderingPhase.Drawing)) { }
            profiler.RecordGeometry(32, true, true);
            profiler.RecordBlendCalls(2);
            Assert.Equal(default, profiler.GetSnapshot());
            profiler.BeginFrame(RenderingPerformanceData.ProfileMode.SampledCalls);
            Assert.True(profiler.NextCommand());
        }

        [Fact]
        public void AllShapesProfilesEveryCommandWithoutSwitchingToMeasuredEdgeLoop()
        {
            var frame = new RenderingProfiler();
            frame.BeginFrame(RenderingPerformanceData.ProfileMode.AllShapes);
            for (int i = 0; i < 128; i++) Assert.True(frame.NextCommand());
            Assert.Equal(128, frame.GetSnapshot().Commands);
            Assert.Equal(128, frame.GetSnapshot().SampledCommands);
            Assert.False(frame.MeasureCalls);
        }

        [Theory]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledShapes)]
        [InlineData(RenderingPerformanceData.ProfileMode.SampledCalls)]
        public void RotatingSamplingCoversEveryCommandWithoutSamplingEveryShape(RenderingPerformanceData.ProfileMode mode)
        {
            var sampled = new int[128];
            var frame = new RenderingProfiler();
            for (int offset = 0; offset < 64; offset++)
            {
                frame.BeginFrame(mode);
                for (int i = 0; i < sampled.Length; i++)
                    if (frame.NextCommand()) sampled[i]++;
                Assert.Equal(128, frame.GetSnapshot().Commands);
                Assert.Equal(2, frame.GetSnapshot().SampledCommands);
            }
            Assert.All(sampled, count => Assert.Equal(1, count));
        }

    }
}
