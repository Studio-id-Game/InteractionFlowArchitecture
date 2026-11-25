using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals
{
    internal sealed class PerformanceProfilerBagNull : SilentExternal, IPerformanceProfilerBag
    {
        public override void ForceResetMemoryState()
        {
        }

        public T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new()
            => null;

        public PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new()
            => null;

        public void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new()
        {
        }
    }
}
