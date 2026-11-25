using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts
{
    internal interface IPerformanceProfilerBag : ISilentExternalPort
    {
        PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new();
        T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new();
        void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new();
    }
}
