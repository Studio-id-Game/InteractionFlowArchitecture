using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Diagnostics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    internal enum RenderingPhase
    {
        BeginDrawing, StorageRead, DrawDataBuild, Drawing, EndDrawing,
        Lookup, ShapeMatrix, Geometry, Submission, Blend,
        Edge, Fill, Line,
        Count
    }

    // Owned and reused by the drawing thread. Only snapshots cross the thread boundary.
    internal sealed class RenderingProfiler
    {
        private readonly long[] ticks = new long[(int)RenderingPhase.Count];
        private RenderingPerformanceData.ProfileMode mode;
        private int nextSampleOffset, sampleOffset;
        private bool sample;
        private long commands, sampledCommands, fillCalls, lineCalls, blendCalls;
        private long sampledEdges, sampledFillCalls, sampledLineCalls;

        public bool Enabled => mode != RenderingPerformanceData.ProfileMode.Off;
        public bool MeasureCalls => sample && mode == RenderingPerformanceData.ProfileMode.SampledCalls;

        public void BeginFrame(RenderingPerformanceData.ProfileMode mode)
        {
            Array.Clear(ticks);
            commands = sampledCommands = fillCalls = lineCalls = blendCalls = 0;
            sampledEdges = sampledFillCalls = sampledLineCalls = 0;
            sample = false;
            this.mode = mode;
            sampleOffset = nextSampleOffset;
            nextSampleOffset = (nextSampleOffset + 1) & 63;
        }

        public void Reset()
        {
            BeginFrame(RenderingPerformanceData.ProfileMode.Off);
            nextSampleOffset = 0;
        }

        public bool NextCommand()
        {
            if (!Enabled) return false;
            sample = mode == RenderingPerformanceData.ProfileMode.AllShapes ||
                ((mode is RenderingPerformanceData.ProfileMode.SampledShapes or RenderingPerformanceData.ProfileMode.SampledCalls)
                    && ((commands + sampleOffset) & 63) == 0);
            commands++;
            if (sample) sampledCommands++;
            return sample;
        }

        public Scope Measure(RenderingPhase phase)
        {
            var enabled = phase switch
            {
                RenderingPhase.BeginDrawing or RenderingPhase.StorageRead or RenderingPhase.DrawDataBuild
                    or RenderingPhase.Drawing or RenderingPhase.EndDrawing => Enabled,
                RenderingPhase.Lookup or RenderingPhase.ShapeMatrix or RenderingPhase.Geometry
                    or RenderingPhase.Submission or RenderingPhase.Blend => sample,
                RenderingPhase.Edge or RenderingPhase.Fill or RenderingPhase.Line => MeasureCalls,
                _ => throw new ArgumentOutOfRangeException(nameof(phase), phase, "Unknown rendering phase.")
            };
            return enabled ? new Scope(this, phase) : default;
        }

        public void RecordBlendCalls(int count)
        {
            if (Enabled) blendCalls += count;
        }

        public void RecordGeometry(int edges, bool fill, bool line)
        {
            if (!Enabled) return;
            if (fill) fillCalls += edges;
            if (line) lineCalls += edges;
        }

        public RenderingPerformanceData.Snapshot GetSnapshot() => new()
        {
            BeginDrawingTime = Time(RenderingPhase.BeginDrawing),
            StorageReadTime = Time(RenderingPhase.StorageRead),
            DrawDataBuildTime = Time(RenderingPhase.DrawDataBuild),
            DrawingTime = Time(RenderingPhase.Drawing),
            EndDrawingTime = Time(RenderingPhase.EndDrawing),
            SampledLookupTime = Time(RenderingPhase.Lookup),
            SampledShapeMatrixTime = Time(RenderingPhase.ShapeMatrix),
            SampledGeometryTime = Time(RenderingPhase.Geometry),
            SampledSubmissionTime = Time(RenderingPhase.Submission),
            SampledBlendTime = Time(RenderingPhase.Blend),
            Commands = commands,
            SampledCommands = sampledCommands,
            FillCalls = fillCalls,
            LineCalls = lineCalls,
            BlendCalls = blendCalls,
            Frames = Enabled ? 1 : 0,
            SampledEdgeTime = Time(RenderingPhase.Edge),
            SampledFillTime = Time(RenderingPhase.Fill),
            SampledLineTime = Time(RenderingPhase.Line),
            SampledEdges = sampledEdges,
            SampledFillCalls = sampledFillCalls,
            SampledLineCalls = sampledLineCalls
        };

        private TimeSpan Time(RenderingPhase phase) =>
            TimeSpan.FromSeconds(ticks[(int)phase] / (double)Stopwatch.Frequency);

        public readonly struct Scope : IDisposable
        {
            private readonly RenderingProfiler? owner;
            private readonly RenderingPhase phase;
            private readonly long started;

            internal Scope(RenderingProfiler owner, RenderingPhase phase)
            {
                this.owner = owner;
                this.phase = phase;
                started = Stopwatch.GetTimestamp();
            }

            public void Dispose()
            {
                if (owner is null) return;
                owner.ticks[(int)phase] += Stopwatch.GetTimestamp() - started;
                switch (phase)
                {
                    case RenderingPhase.Edge: owner.sampledEdges++; break;
                    case RenderingPhase.Fill: owner.sampledFillCalls++; break;
                    case RenderingPhase.Line: owner.sampledLineCalls++; break;
                }
            }
        }
    }
}
