using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class EnemyCapacityTests
    {
        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_ENEMY_CAPACITY") == "1";
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.1f), 1f / 60);
        private readonly record struct GameFrame(double ElapsedMs, double CollisionMs);
        private readonly record struct ViewFrame(long Start, long End, PerformanceSnapshot Performance);

        [Fact(Skip = "Opt-in Release test with a real Raylib window.", SkipUnless = nameof(IsEnabled))]
        public async Task MeasureCapacity()
        {
#if DEBUG
            await Task.CompletedTask;
            throw new InvalidOperationException("Run in Release configuration.");
#else
            var path = Environment.GetEnvironmentVariable("SHOOTING_ENEMY_CAPACITY_OUTPUT")!;
            var counts = Environment.GetEnvironmentVariable("SHOOTING_ENEMY_COUNTS")!.Split(',');
            var frames = int.Parse(Environment.GetEnvironmentVariable("SHOOTING_ENEMY_FRAMES") ?? "300");
            var trials = int.Parse(Environment.GetEnvironmentVariable("SHOOTING_ENEMY_TRIALS") ?? "1");
            var modes = (Environment.GetEnvironmentVariable("SHOOTING_RENDER_MODES") ?? "Frame").Split(',');
            var filters = (Environment.GetEnvironmentVariable("SHOOTING_RENDER_REQUEST_FILTERS") ?? "All").Split(',');
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            WriteClockCalibration(path + ".clock.csv");
            using var summary = new StreamWriter(path);
            using var raw = new StreamWriter(path + ".frames.csv");
            using var rendering = new StreamWriter(path + ".rendering.csv");
            rendering.WriteLine("enemies,trial,profile_mode,frame,storage_ms,build_ms,drawing_ms,end_ms,lookup_sample_ms,geometry_sample_ms,submission_sample_ms,commands,sampled_commands,fill_calls,line_calls,blend_calls,fill_sample_ms,line_sample_ms,sampled_fill_calls,sampled_line_calls,request_filter,game_frames,game_collision_samples,game_collision_ms");
            summary.WriteLine("enemies,trial,game_frames,game_fps,game_p90_ms,game_budget_pass_percent,collision_mean_ms,view_frames,view_fps,view_p90_ms,pass54,profile_mode,view_target_fps,request_filter");
            raw.WriteLine("enemies,trial,loop,frame,elapsed_ms,collision_ms");
            for (int trial = 0; trial < trials; trial++)
                for (int modeIndex = 0; modeIndex < modes.Length; modeIndex++)
                for (int filterIndex = 0; filterIndex < filters.Length; filterIndex++)
                    foreach (var text in counts)
                        await RunCase(int.Parse(text), trial, frames, summary, raw, rendering,
                            Enum.Parse<RenderingProfileMode>(modes[(modeIndex + trial) % modes.Length]),
                            Enum.Parse<RayLibWindow.DiagnosticRequestFilter>(filters[(filterIndex + trial) % filters.Length]));
#endif
        }

        private static void WriteClockCalibration(string path)
        {
            static long MeasureEmptyInterval()
            {
                var started = Stopwatch.GetTimestamp();
                return Stopwatch.GetTimestamp() - started;
            }
            for (int i = 0; i < 1000; i++)
                MeasureEmptyInterval();
            var values = new long[100000];
            long sum = 0;
            int zeros = 0;
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = MeasureEmptyInterval();
                sum += values[i];
                if (values[i] == 0) zeros++;
            }
            Array.Sort(values);
            File.WriteAllText(path, "samples,frequency,mean_ns,p90_ns,p99_ns,zero_percent\n" +
                FormattableString.Invariant($"{values.Length},{Stopwatch.Frequency},{sum * 1e9 / Stopwatch.Frequency / values.Length:F6},{values[89999] * 1e9 / Stopwatch.Frequency:F6},{values[98999] * 1e9 / Stopwatch.Frequency:F6},{zeros * 100d / values.Length:F6}\n"));
        }

        private static async Task RunCase(int count, int trial, int sampleCount, StreamWriter summary, StreamWriter raw,
            StreamWriter rendering, RenderingProfileMode mode, RayLibWindow.DiagnosticRequestFilter filter)
        {
            using var storage = new GameObjectStorage();
            var playerId = GameObjectId.New<Player>(id => new Player(id));
            storage.GetOrCreateSafe(playerId).ThrowIfError();
            var random = new Random(20261124);
            for (int i = 0; i < count; i++)
            {
                var position = new Vector2((random.NextSingle() - 0.5f) * 50, 100 + (random.NextSingle() - 0.5f) * 50);
                storage.GetOrCreateSafe(GameObjectId.New<Enemy>(id => new Enemy(id) { Position = position, Speed = 0.1f })).ThrowIfError();
            }

            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            var useNullProfiler = Environment.GetEnvironmentVariable("SHOOTING_PROFILER_NULL") == "1";
            IPerformanceProfilerBag bag = useNullProfiler ? new PerformanceProfilerBagNull() : new PerformanceProfilerBag();
            bag.SetEnabled<GameMetrics.Frame>(true);
            bag.SetEnabled<GameMetrics.Wait>(true);
            bag.SetEnabled<GameMetrics.Objects>(true);
            bag.SetEnabled<GameMetrics.ObjectUpdate>(true);
            bag.SetEnabled<GameMetrics.Collision>(true);
            bag.SetEnabled<GameMetrics.Registration>(true);
            var input = new Controll();
            var viewInput = new ControllView();
            var updateInfo = new GameObjectUpdateInfo(world, input, viewInput);
            var viewUpdateInfo = new ViewUpdateInfo(world, viewInput, input);
            // ViewLoopを介さない測定なので、共有コンテキストと入力更新をここで準備する。
            using var context = new FlowContext().With(world).With(input).With(viewInput)
                .With(GameplayTestSupport.CreateSystemControll())
                .With(updateInfo).With(viewUpdateInfo).With(new GameObjectCollisionInfo(world)).With(new DrawSystem());
            var update = new GameUpdate(exceptions, cancellation, new GameplayCollisionGridReaction(storage, bag), storage, bag);
            var window = new RayLibWindow(storage, bag) { RequestFilter = filter, ProfileMode = mode };
            var open = new ViewOpen(exceptions, cancellation, window);
            var view = new ViewUpdate(exceptions, cancellation, new BenchmarkInput(), window);
            var close = new ViewClose(exceptions, cancellation, window);
            var gameFrames = new GameFrame[sampleCount];
            var viewFrames = new List<ViewFrame>(sampleCount * (filter == RayLibWindow.DiagnosticRequestFilter.None ? 128 : 16));
            var viewTargetFps = int.Parse(Environment.GetEnvironmentVariable("SHOOTING_VIEW_TARGET_FPS")
                ?? ((int)(1f / world.DeltaSeconds)).ToString());
            long measurementStart = 0;
            long measurementEnd = 0;
            Task? gameTask = null;
            try
            {
                var opened = await open.ExecuteAsync(context);
                Assert.False(opened.HasException, opened.Exception?.ToString());
                Raylib.SetTargetFPS(viewTargetFps);
                gameTask = Task.Run(async () =>
                {
                    for (int frame = -60; frame < sampleCount; frame++)
                    {
                        var started = Stopwatch.GetTimestamp();
                        if (frame == 0)
                            Volatile.Write(ref measurementStart, started);
                        updateInfo.UpdateControll();
                        if (updateInfo.Input.Exit)
                            throw new OperationCanceledException("Capacity window closed.");
                        var end = await update.ExecuteAsync(context);
                        if (end.HasException)
                            throw new InvalidOperationException("Game update failed.", end.Exception);
                        var elapsed = Stopwatch.GetElapsedTime(started);
                        if (frame >= 0)
                            gameFrames[frame] = new(elapsed.TotalMilliseconds, 0);
                    }
                    Volatile.Write(ref measurementEnd, Stopwatch.GetTimestamp());
                });
                while (!gameTask.IsCompleted)
                {
                    var started = Stopwatch.GetTimestamp();
                    viewUpdateInfo.UpdateInput();
                    var end = await view.ExecuteAsync(context);
                    var finished = Stopwatch.GetTimestamp();
                    if (end.HasException)
                        throw new InvalidOperationException("View update failed.", end.Exception);
                    var sampleStart = Volatile.Read(ref measurementStart);
                    if (sampleStart > 0 && started >= sampleStart)
                        viewFrames.Add(new(started, finished, window.LastPerformance));
                }
                await gameTask;
            }
            finally
            {
                input.Write(default, false, false, false, true);
                try
                {
                    if (gameTask is not null)
                        await gameTask;
                }
                finally
                {
                    var closed = await close.ExecuteAsync(context);
                    Assert.False(closed.HasException, closed.Exception?.ToString());
                }
            }

            var gameDurations = new double[sampleCount];
            double collisions = 0;
            long collisionSamples = 0;
            int withinBudget = 0;
            for (int i = 0; i < gameFrames.Length; i++)
            {
                var frame = gameFrames[i];
                gameDurations[i] = frame.ElapsedMs;
                if (frame.ElapsedMs <= 1000d / 60) withinBudget++;
                raw.WriteLine(FormattableString.Invariant($"{count},{trial},game,{i},{frame.ElapsedMs:F6},{frame.CollisionMs:F6}"));
            }
            var viewDurations = new List<double>();
            var hasFill = filter is RayLibWindow.DiagnosticRequestFilter.All or RayLibWindow.DiagnosticRequestFilter.FillOnly;
            var hasLine = filter is RayLibWindow.DiagnosticRequestFilter.All or RayLibWindow.DiagnosticRequestFilter.LineOnly;
            // Playerは円1命令、Enemyは円と名前の2命令。文字には輪郭線がない。
            var shapeCommands = count + 1;
            var textCommands = count;
            var totalCommands = shapeCommands + textCommands;
            foreach (var frame in viewFrames)
            {
                if (frame.End > measurementEnd) continue;
                var r = frame.Performance.Render;
                collisions += frame.Performance.Game.Collision.TotalTime.TotalMilliseconds;
                collisionSamples += frame.Performance.Game.Collision.SampleCount;
                if (!useNullProfiler && mode == RenderingProfileMode.AllShapes)
                    Assert.Equal(r.Commands.Total, r.Lookup.SampleCount);
                if (!useNullProfiler && mode == RenderingProfileMode.SampledCalls)
                {
                    // 非表示の文字は描画を省略するため、参照した命令すべてが詳細計測されるとは限らない。
                    if (hasFill) Assert.Equal(r.Lookup.SampleCount, r.Geometry.SampleCount);
                    else Assert.InRange(r.Geometry.SampleCount, 0, r.Lookup.SampleCount);
                    Assert.Equal(r.Geometry.SampleCount, r.Submission.SampleCount);
                    Assert.Equal(hasFill ? r.Geometry.SampleCount : 0, r.Fill.SampleCount);
                    Assert.InRange(r.Line.SampleCount, 0, hasLine ? r.Geometry.SampleCount * 32 : 0);
                    Assert.Equal(0, r.Line.SampleCount % 32);
                    Assert.True(r.Submission.TotalTime >= r.Fill.TotalTime + r.Line.TotalTime);
                }
                if (!useNullProfiler && mode != RenderingProfileMode.Off)
                {
                    Assert.Equal(1, r.Frame.SampleCount);
                    Assert.Equal(totalCommands, r.Commands.Total);
                    Assert.Equal(hasFill ? totalCommands : 0, r.FillCalls.Total);
                    Assert.Equal(hasLine ? shapeCommands * 32 : 0, r.LineCalls.Total);
                    Assert.Equal((shapeCommands + (hasFill ? textCommands : 0)) * 2, r.BlendCalls.Total);
                }
                if (useNullProfiler || mode == RenderingProfileMode.Off) Assert.Equal(default, r);
                rendering.WriteLine(FormattableString.Invariant(
                    $"{count},{trial},{mode},{viewDurations.Count},{r.StorageRead.TotalTime.TotalMilliseconds:F6},{r.DrawDataBuild.TotalTime.TotalMilliseconds:F6},{r.Drawing.TotalTime.TotalMilliseconds:F6},{r.EndDrawing.TotalTime.TotalMilliseconds:F6},{r.Lookup.TotalTime.TotalMilliseconds:F6},{r.Geometry.TotalTime.TotalMilliseconds:F6},{r.Submission.TotalTime.TotalMilliseconds:F6},{r.Commands.Total},{r.Lookup.SampleCount},{r.FillCalls.Total},{r.LineCalls.Total},{r.BlendCalls.Total},{r.Fill.TotalTime.TotalMilliseconds:F6},{r.Line.TotalTime.TotalMilliseconds:F6},{r.Fill.SampleCount},{r.Line.SampleCount},{filter},{frame.Performance.Game.Frame.SampleCount},{frame.Performance.Game.Collision.SampleCount},{frame.Performance.Game.Collision.TotalTime.TotalMilliseconds:F6}"));
                var elapsed = Stopwatch.GetElapsedTime(frame.Start, frame.End).TotalMilliseconds;
                raw.WriteLine(FormattableString.Invariant($"{count},{trial},view,{viewDurations.Count},{elapsed:F6},0"));
                viewDurations.Add(elapsed);
            }
            var gameFps = sampleCount / Stopwatch.GetElapsedTime(measurementStart, measurementEnd).TotalSeconds;
            Assert.NotEmpty(viewDurations);
            double viewElapsed = 0;
            foreach (var elapsed in viewDurations) viewElapsed += elapsed;
            var viewFps = viewDurations.Count * 1000 / viewElapsed;
            Array.Sort(gameDurations);
            viewDurations.Sort();
            summary.WriteLine(FormattableString.Invariant(
                $"{count},{trial},{sampleCount},{gameFps:F6},{gameDurations[(int)Math.Ceiling(sampleCount * 0.9) - 1]:F6},{withinBudget * 100d / sampleCount:F3},{(collisionSamples == 0 ? 0 : collisions / collisionSamples):F6},{viewDurations.Count},{viewFps:F6},{viewDurations[(int)Math.Ceiling(viewDurations.Count * 0.9) - 1]:F6},{gameFps >= 54 && viewFps >= 54},{mode},{viewTargetFps},{filter}"));
            summary.Flush();
            raw.Flush();
            rendering.Flush();
            Assert.Equal(count + 1, storage.GetCountSafe());
        }

        private sealed class BenchmarkInput : Operation, IPlayerControllPort
        {
            public override void ForceResetMemoryState() { }
            public Result UpdateControll(ViewUpdateInfo viewUpdateInfo)
            {
                viewUpdateInfo.Output?.Write(default, false, false, false, Raylib.WindowShouldClose());
                return Result.Success;
            }
        }
    }
}
