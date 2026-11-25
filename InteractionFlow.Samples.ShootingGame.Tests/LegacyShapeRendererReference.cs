using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using Raylib_cs;
using System;
using System.Numerics;
using DrawMode = InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer.DrawMode;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Frozen DrawTriangle renderer from faea223, used only as an independent pixel reference.
    internal static class LegacyShapeRendererReference
    {
        private const int CircleSegments = 32;
        private static readonly Vector2[] unitCircle = CreateUnitCircle();

        internal static Matrix3x2 CreateWorldToWindow(WorldData world, Vector2 windowSize)
        {
            if (world.Size.X <= 0 || world.Size.Y <= 0)
                throw new ArgumentOutOfRangeException(nameof(world), "World size must be positive.");

            var scale = MathF.Min(windowSize.X / world.Size.X, windowSize.Y / world.Size.Y);
            var margin = (windowSize - world.Size * scale) * 0.5f;
            return Matrix3x2.CreateTranslation(world.Size * world.Pivot)
                * Matrix3x2.CreateScale(scale, -scale)
                * Matrix3x2.CreateTranslation(margin.X, margin.Y + world.Size.Y * scale);
        }

        internal static Matrix3x2 CreateObjectMatrix(in GameObjectTransform.Snapshot transform)
        {
            return Matrix3x2.CreateScale(transform.ObjectScale)
                * Matrix3x2.CreateRotation(transform.ObjectAngleDegree * MathF.PI / 180f)
                * Matrix3x2.CreateTranslation(transform.WorldPosition);
        }

        internal static Matrix3x2 CreateShapeMatrix(
            in Matrix3x2 objectToWindow, DrawTransform transform, in DrawShape shape)
        {
            var halfSize = shape.Size * 0.5f;
            // Anchor names use game coordinates: positive Y points upwards.
            var centerOffset = shape.ShapeMode == DrawMode.Line ? Vector2.Zero : shape.PositionMode switch
            {
                DrawMode.LeftTop => new Vector2(halfSize.X, -halfSize.Y),
                DrawMode.CenterLeft => new Vector2(halfSize.X, 0),
                DrawMode.CenterRight => new Vector2(-halfSize.X, 0),
                DrawMode.CenterBottom => new Vector2(0, halfSize.Y),
                DrawMode.CenterTop => new Vector2(0, -halfSize.Y),
                _ => Vector2.Zero
            };

            return Matrix3x2.CreateTranslation(shape.Position + centerOffset)
                * Matrix3x2.CreateScale(transform.DrawScale)
                * Matrix3x2.CreateRotation(transform.DrawAngleDegree * MathF.PI / 180f)
                * Matrix3x2.CreateTranslation(transform.LocalPosition)
                * objectToWindow;
        }

        internal static void Draw(
            in Matrix3x2 objectToWindow, DrawStyle.Snapshot style, DrawTransform transform, in DrawShape shape,
            bool fillThenLine = false)
        {
            if (shape.ShapeMode == DrawMode.None)
                return;

            var matrix = CreateShapeMatrix(in objectToWindow, transform, in shape);
            Raylib.BeginBlendMode(shape.BlendMode == DrawMode.Additive ? BlendMode.Additive : BlendMode.Alpha);
            try
            {
                if (shape.ShapeMode == DrawMode.Line)
                {
                    if (style.LineThickness > 0 && style.LineColor.A > 0)
                    {
                        Raylib.DrawLineEx(Vector2.Transform(Vector2.Zero, matrix),
                            Vector2.Transform(shape.LineVector, matrix), style.LineThickness, ToColor(style.LineColor));
                    }
                    return;
                }

                Span<Vector2> vertices = stackalloc Vector2[CircleSegments];
                var halfSize = shape.Size * 0.5f;
                int count;
                switch (shape.ShapeMode)
                {
                    case DrawMode.Rect:
                        count = 4;
                        vertices[0] = Vector2.Transform(new Vector2(-halfSize.X, -halfSize.Y), matrix);
                        vertices[1] = Vector2.Transform(new Vector2(halfSize.X, -halfSize.Y), matrix);
                        vertices[2] = Vector2.Transform(new Vector2(halfSize.X, halfSize.Y), matrix);
                        vertices[3] = Vector2.Transform(new Vector2(-halfSize.X, halfSize.Y), matrix);
                        break;
                    case DrawMode.Circle:
                        count = CircleSegments;
                        for (var i = 0; i < count; i++)
                            vertices[i] = Vector2.Transform(unitCircle[i] * halfSize, matrix);
                        break;
                    default:
                        return;
                }

                var center = Vector2.Transform(Vector2.Zero, matrix);
                var fillColor = ToColor(style.FillColor);
                var lineColor = ToColor(style.LineColor);
                for (var i = 0; i < count; i++)
                {
                    var a = vertices[i];
                    var b = vertices[(i + 1) % count];
                    var edgeA = a - center;
                    var edgeB = b - center;
                    // Raylib expects counter-clockwise triangles in its Y-down screen coordinates.
                    if (style.FillColor.A > 0)
                    {
                        if (edgeA.X * edgeB.Y - edgeA.Y * edgeB.X > 0)
                            Raylib.DrawTriangle(center, b, a, fillColor);
                        else
                            Raylib.DrawTriangle(center, a, b, fillColor);
                    }

                    // Thickness stays in screen pixels, independent of object/world scale.
                    if (!fillThenLine && style.LineThickness > 0 && style.LineColor.A > 0)
                        Raylib.DrawLineEx(a, b, style.LineThickness, lineColor);
                }
                if (fillThenLine && style.LineThickness > 0 && style.LineColor.A > 0)
                    for (var i = 0; i < count; i++)
                        Raylib.DrawLineEx(vertices[i], vertices[(i + 1) % count], style.LineThickness, lineColor);
            }
            finally
            {
                Raylib.EndBlendMode();
            }
        }

        internal static Color ToColor(DrawColor color) => new(color.R, color.G, color.B, color.A);

        private static Vector2[] CreateUnitCircle()
        {
            var vertices = new Vector2[CircleSegments];
            for (var i = 0; i < vertices.Length; i++)
            {
                var angle = MathF.Tau * i / vertices.Length;
                vertices[i] = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            }
            return vertices;
        }
    }
}
