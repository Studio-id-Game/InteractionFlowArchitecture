global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
global using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals;
global using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
global using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;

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
        }
        private readonly ConcurrentDictionary<Type, Entry> entries = new();
        private Entry Get<T>() where T : PerformanceProfilerCustom, new() => entries.GetOrAdd(typeof(T), static _ => new Entry(new T()));
        public PerformanceProfiler? GetProfiler<T>() where T : PerformanceProfilerCustom, new()
        {
            var entry = Get<T>();
            return entry.Profiler;
        }
        public T? GetCustomProfiler<T>() where T : PerformanceProfilerCustom, new()
        {
            var entry = Get<T>();
            return (T)entry.Custom;
        }
        public void SetEnabled<T>(bool enabled) where T : PerformanceProfilerCustom, new()
        {
            var entry = Get<T>();
            entry.Profiler.SetEnabled(enabled);
            entry.Custom.SetEnabled(enabled);
        }
        public override void ForceResetMemoryState()
        {
            foreach (var entry in entries.Values)
            {
                entry.Profiler.SetEnabled(false);
                entry.Custom.SetEnabled(false);
                entry.Profiler.Clear();
                entry.Custom.Clear();
            }
        }
        public void EnableGame()
        {
            SetEnabled<GameMetrics.Frame>(true);
            SetEnabled<GameMetrics.Wait>(true);
            SetEnabled<GameMetrics.Objects>(true);
            SetEnabled<GameMetrics.ObjectUpdate>(true);
            SetEnabled<GameMetrics.Collision>(true);
            SetEnabled<GameMetrics.Registration>(true);
        }
    }
}
