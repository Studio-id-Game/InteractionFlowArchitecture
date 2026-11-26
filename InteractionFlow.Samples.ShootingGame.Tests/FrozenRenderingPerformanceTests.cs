using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Same rendering path and commands as the live test, with no concurrent GameLoop.
    public sealed class FrozenRenderingPerformanceTests
    {
        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_FROZEN_RENDERING") == "1";

        [Fact(Skip = "Opt-in Release rendering measurement with a real Raylib window.", SkipUnless = nameof(IsEnabled))]
        public void MeasureFrozenScene()
        {
#if DEBUG
            throw new InvalidOperationException("Run in Release configuration.");
#else
            var path = Environment.GetEnvironmentVariable("SHOOTING_FROZEN_RENDERING_OUTPUT")!;
            var frameCount = int.Parse(Environment.GetEnvironmentVariable("SHOOTING_FROZEN_RENDERING_FRAMES") ?? "300");
            var modes = (Environment.GetEnvironmentVariable("SHOOTING_RENDER_MODES") ?? "Off,Frame,SampledCalls").Split(',');
            var world = new WorldData(new(200, 200), new(0.5f, 0.1f), 1f / 60);
            using var storage = new GameObjectStorage();
            storage.GetOrCreateSafe(GameObjectId.New<Player>(id => new Player(id))).ThrowIfError();
            var random = new Random(20261124);
            for (int i = 0; i < 2000; i++)
            {
                var position = new Vector2((random.NextSingle() - 0.5f) * 50, 100 + (random.NextSingle() - 0.5f) * 50);
                storage.GetOrCreateSafe(GameObjectId.New<Enemy>(id => new Enemy(id) { Position = position, Speed = 0.1f })).ThrowIfError();
            }
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var additions = new List<GameObjectId>();
            foreach (var obj in objects) obj.Update(info, additions);
            var draw = new DrawSystem();
            var window = new RayLibWindow(storage, new PerformanceProfilerBag());
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            using var summary = new StreamWriter(path);
            using var raw = new StreamWriter(path + ".frames.csv");
            summary.WriteLine("mode,frames,view_fps,view_p90_ms,drawing_ms,end_ms");
            raw.WriteLine("mode,frame,elapsed_ms,drawing_ms,end_ms");
            window.Open(0, 600, 600, "InteractionFlow - Frozen rendering comparison");
            try
            {
                foreach (var modeName in modes)
                {
                    window.ProfileMode = Enum.Parse<RenderingProfileMode>(modeName);
                    for (int i = 0; i < 120; i++) window.NextFrame(new(220, 220, 220, 255), draw, world);
                    var durations = new double[frameCount];
                    var snapshots = new PerformanceSnapshot.RenderSnapshot[frameCount];
                    for (int frame = 0; frame < frameCount; frame++)
                    {
                        var started = Stopwatch.GetTimestamp();
                        window.NextFrame(new(220, 220, 220, 255), draw, world);
                        durations[frame] = Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                        snapshots[frame] = window.LastPerformance.Render;
                    }
                    double elapsed = 0, drawing = 0, end = 0;
                    for (int frame = 0; frame < frameCount; frame++)
                    {
                        var r = snapshots[frame];
                        if (window.ProfileMode == RenderingProfileMode.Off) Assert.Equal(default, r);
                        else
                        {
                            Assert.Equal(2001, r.Commands.Total);
                            Assert.Equal(2001, r.FillCalls.Total);
                            Assert.Equal(2001 * 32, r.LineCalls.Total);
                        }
                        if (window.ProfileMode == RenderingProfileMode.SampledCalls)
                        {
                            Assert.Equal(r.Lookup.SampleCount, r.Geometry.SampleCount);
                            Assert.Equal(r.Lookup.SampleCount, r.Fill.SampleCount);
                            Assert.Equal(r.Lookup.SampleCount * 32, r.Line.SampleCount);
                        }
                        elapsed += durations[frame];
                        drawing += r.Drawing.TotalTime.TotalMilliseconds;
                        end += r.EndDrawing.TotalTime.TotalMilliseconds;
                        raw.WriteLine(FormattableString.Invariant($"{modeName},{frame},{durations[frame]:F6},{r.Drawing.TotalTime.TotalMilliseconds:F6},{r.EndDrawing.TotalTime.TotalMilliseconds:F6}"));
                    }
                    Array.Sort(durations);
                    summary.WriteLine(FormattableString.Invariant($"{modeName},{frameCount},{1000 * frameCount / elapsed:F6},{durations[(int)Math.Ceiling(frameCount * 0.9) - 1]:F6},{drawing / frameCount:F6},{end / frameCount:F6}"));
                    summary.Flush();
                }
            }
            finally { window.Close(draw); }
#endif
        }
    }
}
