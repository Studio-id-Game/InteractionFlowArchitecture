using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using Raylib_cs;
using System.Collections.Generic;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    public sealed class RayLibWindow(IGameObjectStorage gameObjectStorage) : Reaction(gameObjectStorage), IWindowPort
    {
        private class PerformanceChecker
        {
            private PerformanceData.Snapshot performanceDataCache = default;
            private int performanceDataCount = 0;
            private float performanceTextUpdateTime = 1f;
            private string performanceText = string.Empty;

            public string Update(WorldData world, PerformanceData performanceData)
            {
                performanceDataCache = performanceDataCache.Add(performanceData.GetSnapshot());
                performanceDataCount++;
                performanceTextUpdateTime -= world.DeltaSeconds;

                if (performanceTextUpdateTime <= 0f)
                {
                    var n = performanceDataCache.GameObjectCount;
                    var v = performanceDataCache.ViewFrameTime / performanceDataCount;
                    var g = performanceDataCache.GameFrameTime / performanceDataCount;
                    var u = performanceDataCache.ObjectUpdateTime / performanceDataCount;
                    var r = performanceDataCache.ObjectRegistrationTime / performanceDataCount;
                    var c = performanceDataCache.CollisionTime / performanceDataCount;

                    Clear();

                    performanceText =
                        $"Objects: {n:0000}\n" +
                        $"View: {v.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                        $"Game: {g.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                        $"Game.Update: {u.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                        $"Game.Registration: {r.TotalSeconds / world.DeltaSeconds:0.00}\n" +
                        $"Game.Collision: {c.TotalSeconds / world.DeltaSeconds:0.00}\n";
                }

                return performanceText;
            }

            public void Clear()
            {
                performanceDataCache = default;
                performanceDataCount = 0;
                performanceTextUpdateTime = 1f;
                performanceText = string.Empty;
            }
        }

        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly PerformanceChecker performanceChecker = new();

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            performanceChecker.Clear();
        }


        public ReactionEnd Open(int targetFPS, int windowWidth, int windowHeight, string windowName)
        {
            Raylib.InitWindow(windowWidth, windowHeight, windowName);
            Raylib.SetTargetFPS(targetFPS);
            return GetEnd();
        }

        public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world, PerformanceData performanceData)
        {
            // 描画開始
            Raylib.BeginDrawing();


            try
            {
                Rendering(RaylibShapeRenderer.ToColor(background), draw, world);
#if DEBUG
                var performanceText = performanceChecker.Update(world, performanceData);
                Raylib.DrawText(performanceText, 5, 5, 18, Color.Black);
#endif
            }
            finally
            {
                // 描画終了
                Raylib.EndDrawing();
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
            gameObjectStorage.GetObjectsSafe(gameObjectsCopy);

            using var renderingData = draw.EnterRendering(gameObjectsCopy);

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
                    }

                    RaylibShapeRenderer.Draw(in objectToWindow, style, layer.Transforms[i], layer.Shapes[i]);
                }
            }
        }


    }
}
