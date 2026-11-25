using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals;
using InteractionFlow.Standard.Builders;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Builders
{
    internal sealed class ProfilingProfile(bool useNullProfiler = false) : IScopeProfile
    {
        public void Configure(IScopeServices builder)
        {
            if (useNullProfiler)
                builder.UseFunction<IPerformanceProfilerBag, PerformanceProfilerBagNull>();
            else
                builder.UseFunction<IPerformanceProfilerBag, PerformanceProfilerBag>();
        }
    }
}
