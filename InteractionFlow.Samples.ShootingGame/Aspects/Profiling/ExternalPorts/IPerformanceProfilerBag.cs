using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts
{
    internal interface IPerformanceProfilerBag : ISilentExternalPort
    {
        /// <summary>Returns a stable profiler reference regardless of IsEnabled, or null if unsupported.</summary>
        PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new();
        /// <summary>Returns a stable custom profiler reference regardless of IsEnabled, or null if unsupported.</summary>
        T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new();
        /// <summary>Enables both profilers for future measurements. Accumulated data and active scopes are retained.</summary>
        void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new();
    }
}
