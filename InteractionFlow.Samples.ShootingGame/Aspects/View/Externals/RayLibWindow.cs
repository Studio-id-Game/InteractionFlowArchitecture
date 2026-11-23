using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using Raylib_cs;
using System.Collections.Generic;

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

        public ReactionEnd NextFrame(DrawColor background, DrawSystem draw)
        {
            //float deltaTime = Raylib.GetFrameTime();

            // 描画開始
            Raylib.BeginDrawing();

            try
            {
                Rendering(C(background), draw);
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

        private void Rendering(Color background, DrawSystem draw)
        {
            Raylib.ClearBackground(background);
            gameObjectStorage.GetObjectsSafe(gameObjectsCopy);

            using var renderingData = draw.EnterRendering(gameObjectsCopy);

            var objectTransforms = renderingData.ObjectTransforms;
            var styles = renderingData.Styles;
            var layerReaders = renderingData.LayerReaders.Span;

            foreach (var layer in layerReaders)
            {
                var count = layer.Count;
                if (count == 0) continue;

                DrawObjectId objectId = default;
                DrawStyleId styleId = default;
                GameObjectTransform.Snapshot objectTransform = default;
                DrawStyle.Snapshot style = default;

                for (int i = 0; i < count; i++)
                {
                    var newObjectId = layer.ObjectIds[i];
                    if (newObjectId != objectId)
                    {
                        objectId = newObjectId;
                        objectTransform = objectTransforms[objectId];
                    }

                    var newStyleId = layer.StyleIds[i];
                    if (newStyleId != styleId)
                    {
                        styleId = newStyleId;
                        style = styles[styleId];
                    }

                    Draw(objectTransform, style, layer.Transforms[i], layer.Shapes[i]);
                }
            }
        }

        private static void Draw(GameObjectTransform.Snapshot objectTransform, DrawStyle.Snapshot style, DrawTransform transform, DrawShape shape)
        {
            // 仮描画
            var transformPosition = objectTransform.WorldPosition + transform.LocalPosition;
            var position = transformPosition + shape.Position;

            switch (shape.ShapeMode)
            {
                case Shared.Entities.Drawer.DrawMode.Circle:
                    Raylib.DrawCircleV(position, shape.CircleRadius, C(style.FillColor));
                    break;
                case Shared.Entities.Drawer.DrawMode.Rect:
                    Raylib.DrawRectangleV(position - shape.RectSize * 0.5f, shape.RectSize, C(style.FillColor));
                    break;
                case Shared.Entities.Drawer.DrawMode.Line:
                    Raylib.DrawLineEx(position, position + shape.LineVector, 1, C(style.FillColor));
                    break;
                default:
                    break;
            }


            //throw new NotImplementedException();
        }

        private static Color C(DrawColor drawColor)
        {
            return new(drawColor.R, drawColor.G, drawColor.B, drawColor.A);
        }


    }
}
