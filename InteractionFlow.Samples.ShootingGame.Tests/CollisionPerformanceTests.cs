using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Opt in explicitly; ordinary regression runs do not execute a load test.
    public sealed class CollisionPerformanceTests
    {
        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_COLLISION_BENCHMARK") == "1";
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.1f), 1f / 60);

        [Fact(Skip = "Set SHOOTING_COLLISION_BENCHMARK=1 to run this Release benchmark.", SkipUnless = nameof(IsEnabled))]
        public void CompareImplementations()
        {
#if DEBUG
            throw new InvalidOperationException("Run this benchmark in Release configuration.");
#else
            var path = Environment.GetEnvironmentVariable("SHOOTING_COLLISION_BENCHMARK_OUTPUT")
                ?? throw new InvalidOperationException("Specify SHOOTING_COLLISION_BENCHMARK_OUTPUT.");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            using var csv = new StreamWriter(path);
            csv.WriteLine("scenario,objects,round,implementation,frames,collision_ms,update_ms,allocated_bytes_per_frame");
            File.WriteAllText(path + ".environment.txt",
                $"{RuntimeInformation.FrameworkDescription}\n{RuntimeInformation.OSDescription}\n" +
                $"Architecture: {RuntimeInformation.ProcessArchitecture}\nLogical processors: {Environment.ProcessorCount}\n" +
                $"CPU: {Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER")}\n" +
                $"Stopwatch frequency: {Stopwatch.Frequency}\n");
            foreach (var scenario in new[] { "uniform", "stress50", "dense", "outside10pct" })
            {
                foreach (var count in new[] { 100, 1000, 3000 })
                {
                    var positions = CreatePositions(scenario, count);
                    using var reference = new Fixture(false, positions);
                    using var grid = new Fixture(true, positions);
                    reference.Step();
                    grid.Step();
                    Assert.Equal(reference.Hits, grid.Hits);
                    var hitsPerFrame = reference.Hits;
                    Warm(reference);
                    Warm(grid);
                    var referenceCalibration = Measure(reference, 3);
                    var gridCalibration = Measure(grid, 3);
                    var slowest = Math.Max(referenceCalibration.UpdateMs, gridCalibration.UpdateMs);
                    var frames = Math.Clamp((int)(40 / Math.Max(slowest, 0.001)), 1, 1024);
                    for (int round = 0; round < 11; round++)
                    {
                        if (round % 2 == 0)
                        {
                            Write(csv, scenario, count, round, "reference", frames, Measure(reference, frames));
                            Write(csv, scenario, count, round, "grid", frames, Measure(grid, frames));
                        }
                        else
                        {
                            Write(csv, scenario, count, round, "grid", frames, Measure(grid, frames));
                            Write(csv, scenario, count, round, "reference", frames, Measure(reference, frames));
                        }
                    }
                    Assert.Equal(hitsPerFrame * reference.Frames, reference.Hits);
                    Assert.Equal(hitsPerFrame * grid.Frames, grid.Hits);
                    csv.Flush();
                }
            }
#endif
        }

        private static Vector2[] CreatePositions(string scenario, int count)
        {
            var random = new Random(20261124);
            var positions = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                var x = random.NextSingle();
                var y = random.NextSingle();
                positions[i] = scenario switch
                {
                    "stress50" => new((x - 0.5f) * 50, 100 + (y - 0.5f) * 50),
                    "dense" => new(x, y),
                    "outside10pct" when i % 10 == 0 => new(1000 + x * 200, 1000 + y * 200),
                    _ => new((x - 0.5f) * 200, (y - 0.1f) * 200)
                };
            }
            return positions;
        }

        private static void Warm(Fixture fixture)
        {
            var started = Stopwatch.GetTimestamp();
            do { fixture.Step(); }
            while (Stopwatch.GetElapsedTime(started).TotalMilliseconds < 350);
        }

        private readonly record struct Measurement(double CollisionMs, double UpdateMs, double AllocatedBytes);

        private static Measurement Measure(Fixture fixture, int frames)
        {
            fixture.Collect();
            double collisionMs = 0;
            double updateMs = 0;
            var allocated = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < frames; i++)
            {
                var started = Stopwatch.GetTimestamp();
                fixture.Step();
                updateMs += Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                collisionMs += fixture.Collect().Game.Collision.AverageTime.TotalMilliseconds;
            }
            return new(collisionMs / frames, updateMs / frames,
                (GC.GetAllocatedBytesForCurrentThread() - allocated) / (double)frames);
        }

        private static void Write(StreamWriter csv, string scenario, int count, int round,
            string implementation, int frames, Measurement measurement)
        {
            csv.WriteLine(FormattableString.Invariant(
                $"{scenario},{count},{round},{implementation},{frames},{measurement.CollisionMs:F9},{measurement.UpdateMs:F9},{measurement.AllocatedBytes:F2}"));
        }

        private sealed class Fixture : IDisposable
        {
            private readonly GameObjectStorage storage = new();
            private readonly ISystemReactionPort system;
            private readonly GameSystemControll systemControll = GameplayTestSupport.CreateSystemControll();
            private readonly GameObjectUpdateInfo update = new(world, new Controll());
            private readonly GameObjectCollisionInfo collision = new(world);
            private readonly List<Probe> objects = [];
            private readonly PerformanceProfilerBag bag = new();
            private readonly RayLibWindow window;
            public PerformanceSnapshot Collect() => window.CollectPerformance();
            public long Frames { get; private set; }
            public long Hits
            {
                get
                {
                    long total = 0;
                    foreach (var obj in objects) total += obj.Hits;
                    return total;
                }
            }

            public Fixture(bool grid, Vector2[] positions)
            {
                foreach (var position in positions)
                {
                    var id = GameObjectId.New<Probe>(id => new Probe(id) { Position = position });
                    objects.Add((Probe)storage.GetOrCreateSafe(id).Value!);
                }
                bag.SetEnabled<GameMetrics.ObjectUpdate>(true);
                bag.SetEnabled<GameMetrics.Collision>(true);
                bag.SetEnabled<GameMetrics.Registration>(true);
                window = new RayLibWindow(storage, bag);
                system = grid ? new GameplayCollisionGridReaction(storage, bag) : new GameplayReaction(storage, bag);
            }

            public void Step()
            {
                var end = system.Update(systemControll, update, collision);
                if (end.HasException) throw new InvalidOperationException("Benchmark update failed.", end.Exception);
                Frames++;
            }

            public void Dispose() => storage.Dispose();
        }

        private sealed class Probe(GameObjectId id) : GameObject(id)
        {
            public long Hits;
            public override float HitRadius => 5;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) { }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) => Hits++;
        }
    }
}
