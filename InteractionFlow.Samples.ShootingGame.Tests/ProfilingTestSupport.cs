global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals;
global using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
global using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
global using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Externals;

using System;
using System.Collections.Concurrent;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Production bag intentionally shares metric state process-wide; ordinary tests need isolated state.
    internal sealed class TestProfilerBag : InteractionFlow.Core.Externals.SilentExternal, IPerformanceProfilerBag
    {
        private sealed class Entry(PerformanceProfilerCustom custom)
        {
            public readonly PerformanceProfiler Profiler = new();
            public readonly PerformanceProfilerCustom Custom = custom;
            public volatile bool Enabled;
        }
        private readonly ConcurrentDictionary<Type, Entry> entries = new();
        private Entry Get<T>() where T : PerformanceProfilerCustom, new() => entries.GetOrAdd(typeof(T), static _ => new Entry(new T()));
        public PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new()
        {
            var entry = Get<T>();
            return entry.Enabled ? entry.Profiler : null;
        }
        public T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new()
        {
            var entry = Get<T>();
            return entry.Enabled ? (T)entry.Custom : null;
        }
        public void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new() => Get<T>().Enabled = enabled;
        public override void ForceResetMemoryState()
        {
            foreach (var entry in entries.Values) { entry.Profiler.Clear(); entry.Custom.Clear(); entry.Enabled = false; }
        }
        public void EnableGame()
        {
            SetEnabled<GameMetrics.Frame>(true);
            SetEnabled<GameMetrics.Objects>(true);
            SetEnabled<GameMetrics.ObjectUpdate>(true);
            SetEnabled<GameMetrics.Collision>(true);
            SetEnabled<GameMetrics.Registration>(true);
        }
    }
}
