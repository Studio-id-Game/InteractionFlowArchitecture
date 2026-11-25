using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Externals
{
    internal enum RenderingPhase
    {
        Frame, BeginDrawing, StorageRead, DrawDataBuild, Drawing, EndDrawing, Lookup, ShapeMatrix, Geometry, Submission, Blend, Edge, Fill, Line, Count
    }

    // Per-frame batching and sampling policy; the bag owns the measurements.
    internal sealed class RenderingProfiler(IPerformanceProfilerBag bag)
    {
        private readonly PerformanceProfiler.TimeBatchScope[] timings = new PerformanceProfiler.TimeBatchScope[(int)RenderingPhase.Count];
        private PerformanceProfiler.CountBatchScope commands, fills, lines, blends;
        private RenderingProfileMode? configuredMode;
        private RenderingProfileMode mode;
        private int nextOffset, offset, commandIndex;
        private bool sample;
        public bool Enabled { get; private set; }
        public bool MeasureCalls => sample && mode == RenderingProfileMode.SampledCalls;

        public void BeginFrame(RenderingProfileMode mode)
        {
            if (configuredMode != mode)
            {
                Configure(mode);
                configuredMode = mode;
            }
            this.mode = mode;
            Enabled = false;
            offset = nextOffset;
            nextOffset = (nextOffset + 1) & 63;
            commandIndex = 0;
            sample = false;
            Bind<RenderMetrics.Frame>(RenderingPhase.Frame);
            Bind<RenderMetrics.BeginDrawing>(RenderingPhase.BeginDrawing);
            Bind<RenderMetrics.StorageRead>(RenderingPhase.StorageRead);
            Bind<RenderMetrics.DrawDataBuild>(RenderingPhase.DrawDataBuild);
            Bind<RenderMetrics.Drawing>(RenderingPhase.Drawing);
            Bind<RenderMetrics.EndDrawing>(RenderingPhase.EndDrawing);
            Bind<RenderMetrics.Lookup>(RenderingPhase.Lookup);
            Bind<RenderMetrics.ShapeMatrix>(RenderingPhase.ShapeMatrix);
            Bind<RenderMetrics.Geometry>(RenderingPhase.Geometry);
            Bind<RenderMetrics.Submission>(RenderingPhase.Submission);
            Bind<RenderMetrics.Blend>(RenderingPhase.Blend);
            Bind<RenderMetrics.Edge>(RenderingPhase.Edge);
            Bind<RenderMetrics.Fill>(RenderingPhase.Fill);
            Bind<RenderMetrics.Line>(RenderingPhase.Line);
            commands = BindCount<RenderMetrics.Commands>();
            fills = BindCount<RenderMetrics.FillCalls>();
            lines = BindCount<RenderMetrics.LineCalls>();
            blends = BindCount<RenderMetrics.BlendCalls>();
        }

        private void Bind<T>(RenderingPhase phase) where T : PerformanceProfilerCustom, new()
        {
            var profiler = bag.GetProfiler<T>();
            Enabled |= profiler is not null;
            timings[(int)phase] = profiler?.TimeBatchMeasure() ?? default;
        }

        private PerformanceProfiler.CountBatchScope BindCount<T>() where T : PerformanceProfilerCustom, new()
        {
            var profiler = bag.GetProfiler<T>();
            Enabled |= profiler is not null;
            return profiler?.CountBatchMeasure() ?? default;
        }

        private void Configure(RenderingProfileMode mode)
        {
            var frame = mode != RenderingProfileMode.Off;
            var detailed = mode is RenderingProfileMode.SampledShapes or RenderingProfileMode.SampledCalls or RenderingProfileMode.AllShapes;
            var calls = mode == RenderingProfileMode.SampledCalls;
            bag.SetEnabled<RenderMetrics.Frame>(frame);
            bag.SetEnabled<RenderMetrics.BeginDrawing>(frame);
            bag.SetEnabled<RenderMetrics.StorageRead>(frame);
            bag.SetEnabled<RenderMetrics.DrawDataBuild>(frame);
            bag.SetEnabled<RenderMetrics.Drawing>(frame);
            bag.SetEnabled<RenderMetrics.EndDrawing>(frame);
            bag.SetEnabled<RenderMetrics.Lookup>(detailed);
            bag.SetEnabled<RenderMetrics.ShapeMatrix>(detailed);
            bag.SetEnabled<RenderMetrics.Geometry>(detailed);
            bag.SetEnabled<RenderMetrics.Submission>(detailed);
            bag.SetEnabled<RenderMetrics.Blend>(detailed);
            bag.SetEnabled<RenderMetrics.Edge>(calls);
            bag.SetEnabled<RenderMetrics.Fill>(calls);
            bag.SetEnabled<RenderMetrics.Line>(calls);
            bag.SetEnabled<RenderMetrics.Commands>(frame);
            bag.SetEnabled<RenderMetrics.FillCalls>(frame);
            bag.SetEnabled<RenderMetrics.LineCalls>(frame);
            bag.SetEnabled<RenderMetrics.BlendCalls>(frame);
        }

        public void EndFrame()
        {
            for (int i = 0; i < timings.Length; i++) timings[i].Dispose();
            commands.Dispose();
            fills.Dispose();
            lines.Dispose();
            blends.Dispose();
        }

        public void Reset()
        {
            nextOffset = 0;
            configuredMode = null;
        }

        public bool NextCommand()
        {
            if (!Enabled) return false;
            sample = mode == RenderingProfileMode.AllShapes ||
                (mode is RenderingProfileMode.SampledShapes or RenderingProfileMode.SampledCalls && ((commandIndex + offset) & 63) == 0);
            commandIndex++;
            commands.Set(1);
            return sample;
        }

        public Scope Measure(RenderingPhase phase)
        {
            var measure = phase switch
            {
                RenderingPhase.Frame or RenderingPhase.BeginDrawing or RenderingPhase.StorageRead or RenderingPhase.DrawDataBuild
                    or RenderingPhase.Drawing or RenderingPhase.EndDrawing => Enabled,
                RenderingPhase.Lookup or RenderingPhase.ShapeMatrix or RenderingPhase.Geometry
                    or RenderingPhase.Submission or RenderingPhase.Blend => sample,
                RenderingPhase.Edge or RenderingPhase.Fill or RenderingPhase.Line => MeasureCalls,
                _ => throw new ArgumentOutOfRangeException(nameof(phase))
            };
            if (!measure) return default;
            timings[(int)phase].Start();
            return new Scope(this, phase);
        }

        public void RecordGeometry(int edges, bool fill, bool line)
        {
            if (fill) fills.Set(edges);
            if (line) lines.Set(edges);
        }

        public void RecordBlendCalls(int count) => blends.Set(count);

        public readonly struct Scope(RenderingProfiler? owner, RenderingPhase phase) : IDisposable
        {
            public void Dispose()
            {
                if (owner is not null) owner.timings[(int)phase].Stop();
            }
        }
    }
}
