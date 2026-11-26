using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal static partial class RaylibShapeRenderer
    {
        // Read-only handles, acquired once for the frame and passed by in.
        internal readonly struct ShapeProfilers
        {
            public PerformanceProfiler? Lookup { get; init; }
            public PerformanceProfiler? ShapeMatrix { get; init; }
            public PerformanceProfiler? Geometry { get; init; }
            public PerformanceProfiler? Submission { get; init; }
            public PerformanceProfiler? Blend { get; init; }
            public PerformanceProfiler? Edge { get; init; }
            public PerformanceProfiler? Fill { get; init; }
            public PerformanceProfiler? Line { get; init; }
        }

        // One local owner per frame. Pass by ref so shapes add to the same batches.
        internal struct RequestCounts : IDisposable
        {
            public PerformanceProfiler.CountBatchScope Fill;
            public PerformanceProfiler.CountBatchScope Line;
            public PerformanceProfiler.CountBatchScope Blend;
            public void Dispose()
            {
                Fill.Dispose();
                Line.Dispose();
                Blend.Dispose();
            }
        }
    }
}
