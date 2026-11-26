using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
using Raylib_cs;
using System.Collections.Generic;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal sealed class RayLibWindow(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers) : Reaction(gameObjectStorage, profilers), IWindowPort
    {
        // Internal diagnosis only: leave source commands intact and mask a copied style.
        internal enum DiagnosticRequestFilter { All, FillOnly, LineOnly, None }

        private sealed class PerformanceChecker(IPerformanceProfilerBag bag)
        {
            private PerformanceSnapshot accumulated;
            private float remaining = 1f;
            public string Text { get; private set; } = string.Empty;

            // This is the sole consumer of destructive profiler reads.
            public PerformanceSnapshot Collect() => new(
                new GamePerformanceSnapshot
                {
                    Frame = Time<GameMetrics.Frame>(),
                    Wait = Time<GameMetrics.Wait>(),
                    Objects = Count<GameMetrics.Objects>(),
                    ObjectUpdate = Time<GameMetrics.ObjectUpdate>(),
                    Collision = Time<GameMetrics.Collision>(),
                    Registration = Time<GameMetrics.Registration>(),
                },
                new RenderPerformanceSnapshot
                {
                    Frame = Time<RenderMetrics.Frame>(),
                    BeginDrawing = Time<RenderMetrics.BeginDrawing>(),
                    StorageRead = Time<RenderMetrics.StorageRead>(),
                    DrawDataBuild = Time<RenderMetrics.DrawDataBuild>(),
                    Drawing = Time<RenderMetrics.Drawing>(),
                    EndDrawing = Time<RenderMetrics.EndDrawing>(),
                    Lookup = Time<RenderMetrics.Lookup>(),
                    ShapeMatrix = Time<RenderMetrics.ShapeMatrix>(),
                    Geometry = Time<RenderMetrics.Geometry>(),
                    Submission = Time<RenderMetrics.Submission>(),
                    Blend = Time<RenderMetrics.Blend>(),
                    Edge = Time<RenderMetrics.Edge>(),
                    Fill = Time<RenderMetrics.Fill>(),
                    Line = Time<RenderMetrics.Line>(),
                    Commands = Count<RenderMetrics.Commands>(),
                    FillCalls = Count<RenderMetrics.FillCalls>(),
                    LineCalls = Count<RenderMetrics.LineCalls>(),
                    BlendCalls = Count<RenderMetrics.BlendCalls>(),
                });

            private PerformanceProfiler.TimeSnapshot Time<T>() where T : PerformanceProfilerCustom, new()
                => bag.GetProfiler<T>()?.GetTimeSnapshot() ?? default;
            private PerformanceProfiler.CountSnapshot Count<T>() where T : PerformanceProfilerCustom, new()
                => bag.GetProfiler<T>()?.GetCountSnapshot() ?? default;

            public void Update(WorldData world, PerformanceSnapshot snapshot)
            {
                accumulated = accumulated.Add(snapshot);
                remaining -= world.DeltaSeconds;
                if (remaining > 0) return;
                var game = accumulated.Game;
                var view = accumulated.Rendering;
                Text =
                    $"Objects: {game.Objects.Max:0000}\n" +
                    $"View: {view.Frame.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tCollect: {(view.StorageRead.AverageTime + view.DrawDataBuild.AverageTime).TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tDraw: {view.Drawing.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tEnd: {view.EndDrawing.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"Game: {game.Frame.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tUpdate: {game.ObjectUpdate.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tRegistration: {game.Registration.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tCollision: {game.Collision.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                    $"\tWait: {game.Wait.AverageTime.TotalSeconds / world.DeltaSeconds:0.00}\n";
                accumulated = default;
                remaining = 1f;
            }

            public void Clear()
            {
                accumulated = default;
                remaining = 1f;
                Text = string.Empty;
            }
        }

        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly PerformanceChecker performanceChecker = new(profilers);
        private RenderingProfileMode? configuredMode;
        private int sampleOffset;

        internal RenderingProfileMode ProfileMode { get; set; } = RenderingProfileMode.Frame;
        internal PerformanceSnapshot LastPerformance { get; private set; }

        internal DiagnosticRequestFilter RequestFilter { get; init; }

        internal PerformanceSnapshot CollectPerformance() => LastPerformance = performanceChecker.Collect();

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            performanceChecker.Clear();
            configuredMode = null;
            sampleOffset = 0;
            LastPerformance = default;
        }

        public ReactionEnd Open(int targetFPS, int windowWidth, int windowHeight, string windowName)
        {
            Raylib.InitWindow(windowWidth, windowHeight, windowName);
            Raylib.SetTargetFPS(targetFPS);
            return GetEnd();
        }

        public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world)
        {
            ConfigureProfiling();
            try
            {
                using var frame = profilers.GetProfiler<RenderMetrics.Frame>()?.TimeMeasure() ?? default;
                using (profilers.GetProfiler<RenderMetrics.BeginDrawing>()?.TimeMeasure() ?? default)
                    Raylib.BeginDrawing();
                try
                {
                    Rendering(RaylibShapeRenderer.ToColor(background), draw, world);
                    Raylib.DrawText(performanceChecker.Text, 5, 5, 18, Color.Black);
                }
                finally
                {
                    using (profilers.GetProfiler<RenderMetrics.EndDrawing>()?.TimeMeasure() ?? default)
                        Raylib.EndDrawing();
                }
            }
            finally
            {
                var snapshot = CollectPerformance();
                performanceChecker.Update(world, snapshot);
            }
            return GetEnd();
        }

        public ReactionEnd Close(DrawSystem draw)
        {
            // 終了処理
            Raylib.CloseWindow();
            return GetEnd();
        }

        private void Rendering(Color background, DrawSystem draw, WorldData world)
        {
            Raylib.ClearBackground(background);
            var worldToWindow = RaylibShapeRenderer.CreateWorldToWindow(
                world, new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight()));
            using (profilers.GetProfiler<RenderMetrics.StorageRead>()?.TimeMeasure() ?? default)
                gameObjectStorage.GetObjectsSafe(gameObjectsCopy);

            using var renderingData = Collect(draw);
            var details = GetShapeProfilers();
            var noDetails = default(RaylibShapeRenderer.ShapeProfilers);
            using var commands = profilers.GetProfiler<RenderMetrics.Commands>()?.CountBatchMeasure() ?? default;
            var requests = GetRequestCounts();
            var offset = sampleOffset;
            sampleOffset = (sampleOffset + 1) & 63;
            int commandIndex = 0;
            try
            {
                using var drawing = profilers.GetProfiler<RenderMetrics.Drawing>()?.TimeMeasure() ?? default;

                var objectTransforms = renderingData.ObjectTransforms;
                var styles = renderingData.Styles;
                var layerReaders = renderingData.LayerReaders.Span;

                foreach (ref readonly var layer in layerReaders)
                {
                    var count = layer.Count;
                    if (count == 0) continue;

                    DrawObjectId objectId = default;
                    DrawStyleId styleId = default;
                    Matrix3x2 objectToWindow = default;
                    DrawStyle.Snapshot style = default;

                    for (int i = 0; i < count; i++)
                    {
                        ref readonly var commandProfilers = ref (
                            ShouldSample(ProfileMode, commandIndex++, offset) ? ref details : ref noDetails);
                        commands.Set(1);
                        DrawTransform transform;
                        DrawShape shape;
                        using (commandProfilers.Lookup?.TimeMeasure() ?? default)
                        {
                            var newObjectId = layer.ObjectIds[i];
                            if (i == 0 || newObjectId != objectId)
                            {
                                objectId = newObjectId;
                                objectToWindow = RaylibShapeRenderer.CreateObjectMatrix(objectTransforms[objectId]) * worldToWindow;
                            }

                            var newStyleId = layer.StyleIds[i];
                            if (i == 0 || newStyleId != styleId)
                            {
                                styleId = newStyleId;
                                style = styles[styleId];
                                if (RequestFilter is DiagnosticRequestFilter.LineOnly or DiagnosticRequestFilter.None)
                                    style = style with { FillColor = new(style.FillColor.R, style.FillColor.G, style.FillColor.B, 0) };
                                if (RequestFilter is DiagnosticRequestFilter.FillOnly or DiagnosticRequestFilter.None)
                                    style = style with { LineColor = new(style.LineColor.R, style.LineColor.G, style.LineColor.B, 0) };
                            }
                            transform = layer.Transforms[i];
                            shape = layer.Shapes[i];
                        }
                        RaylibShapeRenderer.Draw(in objectToWindow, style, transform, in shape, in commandProfilers, ref requests);
                    }
                }
            }
            finally { requests.Dispose(); }
        }

        private RenderingScope Collect(DrawSystem draw)
        {
            using var collecting = profilers.GetProfiler<RenderMetrics.DrawDataBuild>()?.TimeMeasure() ?? default;
            return draw.EnterRendering(gameObjectsCopy);
        }

        internal void ConfigureProfiling()
        {
            if (configuredMode == ProfileMode) return;
            var frame = ProfileMode != RenderingProfileMode.Off;
            var detailed = ProfileMode is RenderingProfileMode.SampledShapes or RenderingProfileMode.SampledCalls or RenderingProfileMode.AllShapes;
            var calls = ProfileMode == RenderingProfileMode.SampledCalls;
            profilers.SetEnabled<RenderMetrics.Frame>(frame);
            profilers.SetEnabled<RenderMetrics.BeginDrawing>(frame);
            profilers.SetEnabled<RenderMetrics.StorageRead>(frame);
            profilers.SetEnabled<RenderMetrics.DrawDataBuild>(frame);
            profilers.SetEnabled<RenderMetrics.Drawing>(frame);
            profilers.SetEnabled<RenderMetrics.EndDrawing>(frame);
            profilers.SetEnabled<RenderMetrics.Lookup>(detailed);
            profilers.SetEnabled<RenderMetrics.ShapeMatrix>(detailed);
            profilers.SetEnabled<RenderMetrics.Geometry>(detailed);
            profilers.SetEnabled<RenderMetrics.Submission>(detailed);
            profilers.SetEnabled<RenderMetrics.Blend>(detailed);
            profilers.SetEnabled<RenderMetrics.Edge>(calls);
            profilers.SetEnabled<RenderMetrics.Fill>(calls);
            profilers.SetEnabled<RenderMetrics.Line>(calls);
            profilers.SetEnabled<RenderMetrics.Commands>(frame);
            profilers.SetEnabled<RenderMetrics.FillCalls>(frame);
            profilers.SetEnabled<RenderMetrics.LineCalls>(frame);
            profilers.SetEnabled<RenderMetrics.BlendCalls>(frame);
            configuredMode = ProfileMode;
        }

        internal static bool ShouldSample(RenderingProfileMode mode, int commandIndex, int offset) =>
            mode == RenderingProfileMode.AllShapes ||
            (mode is RenderingProfileMode.SampledShapes or RenderingProfileMode.SampledCalls && ((commandIndex + offset) & 63) == 0);

        internal RaylibShapeRenderer.ShapeProfilers GetShapeProfilers() => new()
        {
            Lookup = profilers.GetProfiler<RenderMetrics.Lookup>(),
            ShapeMatrix = profilers.GetProfiler<RenderMetrics.ShapeMatrix>(),
            Geometry = profilers.GetProfiler<RenderMetrics.Geometry>(),
            Submission = profilers.GetProfiler<RenderMetrics.Submission>(),
            Blend = profilers.GetProfiler<RenderMetrics.Blend>(),
            Edge = profilers.GetProfiler<RenderMetrics.Edge>(),
            Fill = profilers.GetProfiler<RenderMetrics.Fill>(),
            Line = profilers.GetProfiler<RenderMetrics.Line>()
        };

        internal RaylibShapeRenderer.RequestCounts GetRequestCounts() => new()
        {
            Fill = profilers.GetProfiler<RenderMetrics.FillCalls>()?.CountBatchMeasure() ?? default,
            Line = profilers.GetProfiler<RenderMetrics.LineCalls>()?.CountBatchMeasure() ?? default,
            Blend = profilers.GetProfiler<RenderMetrics.BlendCalls>()?.CountBatchMeasure() ?? default
        };
    }
}
