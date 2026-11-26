using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities
{
    internal static class GameMetrics
    {
        public sealed class Frame() : PerformanceProfilerCustom { }
        public sealed class Wait() : PerformanceProfilerCustom { }
        public sealed class Objects() : PerformanceProfilerCustom { }
        public sealed class ObjectUpdate() : PerformanceProfilerCustom { }
        public sealed class Collision() : PerformanceProfilerCustom { }
        public sealed class Registration() : PerformanceProfilerCustom { }

    }
}
