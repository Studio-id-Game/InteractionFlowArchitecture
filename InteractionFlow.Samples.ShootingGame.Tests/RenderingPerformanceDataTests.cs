using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class RenderingPerformanceDataTests
    {
        [Fact]
        public void CapturedSnapshotSurvivesSubsequentUpdatesAndReset()
        {
            var data = new RenderingPerformanceData();
            var first = new RenderingPerformanceData.Snapshot
            {
                DrawingTime = TimeSpan.FromMilliseconds(3), Commands = 32, Frames = 1
            };
            data.SetMeasurements(in first);
            var captured = data.GetSnapshot();

            var second = first with { DrawingTime = TimeSpan.FromMilliseconds(8), Commands = 64 };
            data.SetMeasurements(in second);
            Assert.Equal(second, data.GetSnapshot());
            Assert.Equal(first, captured);

            data.SetProfileMode(RenderingPerformanceData.ProfileMode.Off);
            Assert.Equal(default, data.GetSnapshot());
            Assert.Equal(first, captured);
        }

        [Fact]
        public async Task ConcurrentCaptureNeverMixesFrameMeasurements()
        {
            var data = new RenderingPerformanceData();
            var first = new RenderingPerformanceData.Snapshot
            {
                DrawingTime = TimeSpan.FromMilliseconds(1), EndDrawingTime = TimeSpan.FromMilliseconds(2),
                Commands = 3, FillCalls = 4, Frames = 1
            };
            var second = new RenderingPerformanceData.Snapshot
            {
                DrawingTime = TimeSpan.FromMilliseconds(5), EndDrawingTime = TimeSpan.FromMilliseconds(6),
                Commands = 7, FillCalls = 8, Frames = 2
            };
            data.SetMeasurements(in first);
            using var start = new Barrier(2);
            var cancellation = TestContext.Current.CancellationToken;
            await Task.WhenAll(
                Task.Run(() =>
                {
                    start.SignalAndWait(cancellation);
                    for (int i = 0; i < 10000; i++)
                        data.SetMeasurements(i % 2 == 0 ? first : second);
                }, cancellation),
                Task.Run(() =>
                {
                    start.SignalAndWait(cancellation);
                    for (int i = 0; i < 10000; i++)
                    {
                        var captured = data.GetSnapshot();
                        Assert.True(captured == first || captured == second);
                    }
                }, cancellation));
        }

        [Fact]
        public void PublishesAndAccumulatesSnapshotsAndClearsOnModeChange()
        {
            var data = new RenderingPerformanceData();
            Assert.Equal(RenderingPerformanceData.ProfileMode.Frame, data.GetProfileMode());
            Assert.Equal(default, data.GetSnapshot());
            var rendering = new RenderingPerformanceData.Snapshot
            {
                DrawDataBuildTime = TimeSpan.FromMilliseconds(1), DrawingTime = TimeSpan.FromMilliseconds(2),
                EndDrawingTime = TimeSpan.FromMilliseconds(3), SampledSubmissionTime = TimeSpan.FromTicks(50),
                Frames = 1, Commands = 128, SampledCommands = 2, FillCalls = 32, LineCalls = 32, BlendCalls = 2,
                SampledEdgeTime = TimeSpan.FromTicks(1), SampledFillTime = TimeSpan.FromTicks(2),
                SampledLineTime = TimeSpan.FromTicks(3), SampledEdges = 4, SampledFillCalls = 5, SampledLineCalls = 6
            };
            data.SetMeasurements(in rendering);
            var snapshot = data.GetSnapshot();
            Assert.Equal(rendering, snapshot);
            var sum = snapshot.Add(snapshot);
            Assert.Equal(TimeSpan.FromMilliseconds(4), sum.DrawingTime);
            Assert.Equal(TimeSpan.FromTicks(100), sum.SampledSubmissionTime);
            Assert.Equal(256, sum.Commands);
            Assert.Equal(4, sum.SampledCommands);
            Assert.Equal(64, sum.FillCalls);
            Assert.Equal(64, sum.LineCalls);
            Assert.Equal(4, sum.BlendCalls);
            Assert.Equal(2, sum.Frames);
            Assert.Equal(TimeSpan.FromTicks(2), sum.SampledEdgeTime);
            Assert.Equal(TimeSpan.FromTicks(4), sum.SampledFillTime);
            Assert.Equal(TimeSpan.FromTicks(6), sum.SampledLineTime);
            Assert.Equal(8, sum.SampledEdges);
            Assert.Equal(10, sum.SampledFillCalls);
            Assert.Equal(12, sum.SampledLineCalls);

            data.SetProfileMode(RenderingPerformanceData.ProfileMode.Off);
            Assert.Equal(default, data.GetSnapshot());
            Assert.Equal(RenderingPerformanceData.ProfileMode.Off, data.GetProfileMode());
        }
    }
}
