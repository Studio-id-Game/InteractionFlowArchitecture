using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities
{
    internal static class RenderMetrics
    {
        public sealed class Frame() : PerformanceProfilerCustom { }
        public sealed class BeginDrawing() : PerformanceProfilerCustom { }
        public sealed class StorageRead() : PerformanceProfilerCustom { }
        public sealed class DrawDataBuild() : PerformanceProfilerCustom { }
        public sealed class Drawing() : PerformanceProfilerCustom { }
        public sealed class EndDrawing() : PerformanceProfilerCustom { }
        public sealed class Lookup() : PerformanceProfilerCustom { }
        public sealed class ShapeMatrix() : PerformanceProfilerCustom { }
        public sealed class Geometry() : PerformanceProfilerCustom { }
        public sealed class Submission() : PerformanceProfilerCustom { }
        public sealed class Blend() : PerformanceProfilerCustom { }
        public sealed class Edge() : PerformanceProfilerCustom { }
        public sealed class Fill() : PerformanceProfilerCustom { }
        public sealed class Line() : PerformanceProfilerCustom { }
        public sealed class Commands() : PerformanceProfilerCustom { }
        public sealed class FillCalls() : PerformanceProfilerCustom { }
        public sealed class LineCalls() : PerformanceProfilerCustom { }
        public sealed class BlendCalls() : PerformanceProfilerCustom { }
    }
}
