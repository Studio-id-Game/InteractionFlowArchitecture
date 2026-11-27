using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using System;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals
{
    internal sealed class PerformanceProfilerBag : SilentExternal, IPerformanceProfilerBag
    {
        private static readonly Lock forceResetLock = new();
        private static Action? forceReset;

        private static class StaticBag<T> where T : PerformanceProfilerCustom, new()
        {
            private static readonly PerformanceProfiler profiler = new();
            private static readonly T customProfiler = new();

            public static PerformanceProfiler Profiler => profiler;
            public static T CustomProfiler => customProfiler;

            public static void SetEnabled(bool value)
            {
                profiler.SetEnabled(value);
                customProfiler.SetEnabled(value);
            }

            static StaticBag()
            {
                using var lockScope = forceResetLock.EnterScope();

                forceReset += () =>
                {
                    SetEnabled(false);
                    profiler.Clear();
                    customProfiler.Clear();
                };
            }
        }

        // The owner must finish all measurements before resetting shared profiler state.
        public override void ForceResetMemoryState()
        {
            Action? reset;
            using (forceResetLock.EnterScope())
                reset = forceReset;

            reset?.Invoke();
        }

        public T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new()
            => StaticBag<T>.CustomProfiler;

        public PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new()
            => StaticBag<T>.Profiler;

        // この呼び出しはSingleスレッドを想定していいと思う
        public void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new()
            => StaticBag<T>.SetEnabled(enabled);
    }
}
