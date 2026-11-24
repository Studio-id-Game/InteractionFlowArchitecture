using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    public sealed class RayLibWindow(IGameObjectStorage gameObjectStorage) : Reaction(gameObjectStorage), IWindowPort
    {
        private readonly List<GameObject> gameObjectsCopy = [];

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
        }


        public ReactionEnd Open(int targetFPS, int windowWidth, int windowHeight, string windowName)
        {
            Raylib.InitWindow(windowWidth, windowHeight, windowName);
            Raylib.SetTargetFPS(targetFPS);
            return GetEnd();
        }

        public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world)
        {
            Console.WriteLine(gameObjectStorage.Count);
            // 描画開始
            Raylib.BeginDrawing();

            try
            {
                Rendering(RaylibShapeRenderer.ToColor(background), draw, world);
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
