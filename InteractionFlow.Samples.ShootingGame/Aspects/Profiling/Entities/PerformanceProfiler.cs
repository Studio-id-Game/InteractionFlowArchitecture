using System;
using System.Diagnostics;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities
{
    internal sealed class PerformanceProfiler
    {
        public struct TimeScope : IDisposable
        {
            private PerformanceProfiler? data;

            private readonly long start;

            public TimeScope(PerformanceProfiler data)
            {
                this.data = data;
                start = Stopwatch.GetTimestamp();
            }

            public readonly bool IsEnabled => data != null;

            public void Dispose()
            {
                var target = data;
                data = null;
                target?.Update(Stopwatch.GetTimestamp() - start);
            }
        }

        public struct CountScope : IDisposable
        {
            private PerformanceProfiler? data;

            public CountScope(PerformanceProfiler data)
            {
                this.data = data;
            }

            public readonly bool IsEnabled => data != null;

            public readonly void Set(long value)
            {
                data?.Update(value);
            }

            public void Dispose()
            {
                data = null;
            }
        }

        /// <summary>
        /// Single-owner local accumulator. Do not copy; use ref when passing to helpers.
        /// </summary>
        public struct TimeBatchScope : IDisposable
        {
            private PerformanceProfiler? data;
            private long start;
            private bool running;
            private long sampleCount;
            private long totalTicks;
            private long minTicks;
            private long maxTicks;

            public TimeBatchScope(PerformanceProfiler data)
            {
                this.data = data;
                start = 0;
                running = false;
                sampleCount = 0;
                totalTicks = 0;
                minTicks = long.MaxValue;
                maxTicks = long.MinValue;
            }

            public readonly bool IsEnabled => data != null;

            public void Start()
            {
                if (data is null) return;
                if (running)
                    throw new InvalidOperationException("Stop the current interval before starting another.");

                start = Stopwatch.GetTimestamp();
                running = true;
            }

            public void Stop()
            {
                if (data is null || !running) return;

                var elapsed = Stopwatch.GetTimestamp() - start;
                running = false;
                totalTicks += elapsed;
                minTicks = Math.Min(minTicks, elapsed);
                maxTicks = Math.Max(maxTicks, elapsed);
                sampleCount++;
            }

            public void Dispose()
            {
                Stop();
                var target = data;
                data = null;
                if (sampleCount > 0)
                    target?.Merge(sampleCount, totalTicks, minTicks, maxTicks);
            }
        }

        /// <summary>
        /// Single-owner local accumulator. Do not copy; use ref when passing to helpers.
        /// </summary>
        public struct CountBatchScope : IDisposable
        {
            private PerformanceProfiler? data;
            private long sampleCount;
            private long total;
            private long min;
            private long max;

            public CountBatchScope(PerformanceProfiler data)
            {
                this.data = data;
                sampleCount = 0;
                total = 0;
                min = long.MaxValue;
                max = long.MinValue;
            }

            public readonly bool IsEnabled => data != null;

            public void Set(long value)
            {
                if (data is null) return;

                total += value;
                min = Math.Min(min, value);
                max = Math.Max(max, value);
                sampleCount++;
            }

            public void Dispose()
            {
                var target = data;
                data = null;
                if (sampleCount > 0)
                    target?.Merge(sampleCount, total, min, max);
            }
        }

        public readonly record struct TimeSnapshot(long SampleCount, long MinTicks, long MaxTicks, long TotalTicks)
        {
            public TimeSnapshot Add(TimeSnapshot other) => SampleCount == 0 ? other : other.SampleCount == 0 ? this : new(
                SampleCount + other.SampleCount, Math.Min(MinTicks, other.MinTicks),
                Math.Max(MaxTicks, other.MaxTicks), TotalTicks + other.TotalTicks);

            private static readonly double spt = 1.0 / Stopwatch.Frequency;

            public TimeSpan TotalTime => TimeSpan.FromSeconds(TotalTicks * spt);
            public TimeSpan MinTime => TimeSpan.FromSeconds(MinTicks * spt);
            public TimeSpan MaxTime => TimeSpan.FromSeconds(MaxTicks * spt);
            public TimeSpan AverageTime => SampleCount == 0 ? TimeSpan.Zero : TotalTime / SampleCount;
        }

        public readonly record struct CountSnapshot(long SampleCount, long Min, long Max, long Total)
        {
            public CountSnapshot Add(CountSnapshot other) => SampleCount == 0 ? other : other.SampleCount == 0 ? this : new(
                SampleCount + other.SampleCount, Math.Min(Min, other.Min), Math.Max(Max, other.Max), Total + other.Total);

            public double Average => SampleCount == 0 ? 0.0 : (double)Total / SampleCount;
        }

        private readonly Lock gate = new();
        private long updateCount;
        private long total;
        private long min = long.MaxValue;
        private long max = long.MinValue;

        private void Update(long newTicks)
            => Merge(1, newTicks, newTicks, newTicks);

        private void Merge(long sampleCount, long sampleTotal, long sampleMin, long sampleMax)
        {
            using var lockScope = gate.EnterScope();

            total += sampleTotal;
            min = Math.Min(min, sampleMin);
            max = Math.Max(max, sampleMax);
            updateCount += sampleCount;
        }

        public TimeSnapshot GetTimeSnapshot()
        {
            using var lockScope = gate.EnterScope();

            if (updateCount == 0)
                return default;

            var ret = new TimeSnapshot(updateCount, min, max, total);

            updateCount = 0;
            total = 0;
            min = long.MaxValue;
            max = long.MinValue;

            return ret;
        }

        public CountSnapshot GetCountSnapshot()
        {
            using var lockScope = gate.EnterScope();

            if (updateCount == 0)
                return default;

            var ret = new CountSnapshot(updateCount, min, max, total);

            updateCount = 0;
            total = 0;
            min = long.MaxValue;
            max = long.MinValue;

            return ret;
        }

        public void Clear()
        {
            using var lockScope = gate.EnterScope();

            updateCount = 0;
            total = 0;
            min = long.MaxValue;
            max = long.MinValue;
        }

        public TimeScope TimeMeasure()
        {
            return new TimeScope(this);
        }

        public CountScope CountMeasure()
        {
            return new CountScope(this);
        }

        public TimeBatchScope TimeBatchMeasure()
        {
            // Start/Stop delimit intervals. Dispose closes an active interval and publishes the batch.
            return new TimeBatchScope(this);
        }

        public CountBatchScope CountBatchMeasure()
        {
            return new CountBatchScope(this);
        }
    }
}
