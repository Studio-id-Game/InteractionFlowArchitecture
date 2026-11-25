using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using Raylib_cs;
using System;
using System.Numerics;
using DrawMode = InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer.DrawMode;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal static partial class RaylibShapeRenderer
    {
        private const int CircleSegments = 32;
        private static readonly Vector2[] unitCircle = CreateUnitCircle();
        [ThreadStatic]
        private static Vector2[]? triangleBuffer;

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
            in ShapeProfilers profilers, bool sample, ref RequestCounts requests)
        {
            if (shape.ShapeMode == DrawMode.None) return;

            Matrix3x2 matrix;
            using ((sample ? profilers.ShapeMatrix : null)?.TimeMeasure() ?? default)
                matrix = CreateShapeMatrix(in objectToWindow, transform, in shape);
            using ((sample ? profilers.Blend : null)?.TimeMeasure() ?? default)
                Raylib.BeginBlendMode(shape.BlendMode == DrawMode.Additive ? BlendMode.Additive : BlendMode.Alpha);
            requests.Blend.Set(2);
            try
            {
                if (shape.ShapeMode == DrawMode.Line)
                {
                    if (style.LineThickness > 0 && style.LineColor.A > 0)
                    {
                        Vector2 a, b;
                        Color color;
                        using ((sample ? profilers.Geometry : null)?.TimeMeasure() ?? default)
                        {
                            a = Vector2.Transform(Vector2.Zero, matrix);
                            b = Vector2.Transform(shape.LineVector, matrix);
                            color = ToColor(style.LineColor);
                        }
                        using ((sample ? profilers.Submission : null)?.TimeMeasure() ?? default)
                        using ((sample ? profilers.Line : null)?.TimeMeasure() ?? default)
                            Raylib.DrawLineEx(a, b, style.LineThickness, color);
                        requests.Line.Set(1);
                    }
                    return;
                }

                Span<Vector2> vertices = stackalloc Vector2[CircleSegments];
                Vector2[] triangle;
                Vector2 center;
                Color fillColor, lineColor;
                int count;
                using ((sample ? profilers.Geometry : null)?.TimeMeasure() ?? default)
                {
                    triangle = triangleBuffer ??= new Vector2[3];
                    var halfSize = shape.Size * 0.5f;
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
                    center = Vector2.Transform(Vector2.Zero, matrix);
                    fillColor = ToColor(style.FillColor);
                    lineColor = ToColor(style.LineColor);
                }

                using ((sample ? profilers.Submission : null)?.TimeMeasure() ?? default)
                {
                    DrawEdges(vertices[..count], triangle, center, style, fillColor, lineColor, in profilers, sample);
                }
                if (style.FillColor.A > 0) requests.Fill.Set(count);
                if (style.LineThickness > 0 && style.LineColor.A > 0) requests.Line.Set(count);
            }
            finally
            {
                using ((sample ? profilers.Blend : null)?.TimeMeasure() ?? default)
                    Raylib.EndBlendMode();
            }
        }

        internal static Color ToColor(DrawColor color) => new(color.R, color.G, color.B, color.A);

        private static void DrawEdges(ReadOnlySpan<Vector2> vertices, Vector2[] triangle, Vector2 center,
            DrawStyle.Snapshot style, Color fillColor, Color lineColor, in ShapeProfilers profilers, bool sample)
        {
            using var edges = (sample ? profilers.Edge : null)?.TimeBatchMeasure() ?? default;
            using var fills = (sample ? profilers.Fill : null)?.TimeBatchMeasure() ?? default;
            using var lines = (sample ? profilers.Line : null)?.TimeBatchMeasure() ?? default;
            if (style.FillColor.A > 0)
            {
                // Edge measures fill winding preparation. Line endpoint reads are not included.
                Span<bool> reversed = stackalloc bool[vertices.Length];
                if (edges.IsEnabled)
                {
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        edges.Start();
                        var edgeA = vertices[i] - center;
                        var edgeB = vertices[(i + 1) % vertices.Length] - center;
                        reversed[i] = edgeA.X * edgeB.Y - edgeA.Y * edgeB.X > 0;
                        edges.Stop();
                    }
                }
                else
                {
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var edgeA = vertices[i] - center;
                        var edgeB = vertices[(i + 1) % vertices.Length] - center;
                        reversed[i] = edgeA.X * edgeB.Y - edgeA.Y * edgeB.X > 0;
                    }
                }
                if (fills.IsEnabled)
                {
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var a = vertices[i];
                        var b = vertices[(i + 1) % vertices.Length];
                        fills.Start();
                        try
                        {
                            if (reversed[i]) DrawFillTriangle(triangle, center, b, a, fillColor);
                            else DrawFillTriangle(triangle, center, a, b, fillColor);
                        }
                        finally { fills.Stop(); }
                    }
                }
                else
                {
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var a = vertices[i];
                        var b = vertices[(i + 1) % vertices.Length];
                        if (reversed[i]) DrawFillTriangle(triangle, center, b, a, fillColor);
                        else DrawFillTriangle(triangle, center, a, b, fillColor);
                    }
                }
            }
            // Each shape completes its fill before its outline; object/layer order stays intact.
            if (style.LineThickness > 0 && style.LineColor.A > 0)
            {
                if (lines.IsEnabled)
                {
                    for (int i = 0; i < vertices.Length; i++)
                    {
                        var a = vertices[i];
                        var b = vertices[(i + 1) % vertices.Length];
                        lines.Start();
                        try { Raylib.DrawLineEx(a, b, style.LineThickness, lineColor); }
                        finally { lines.Stop(); }
                    }
                }
                else
                {
                    for (int i = 0; i < vertices.Length; i++)
                        Raylib.DrawLineEx(vertices[i], vertices[(i + 1) % vertices.Length], style.LineThickness, lineColor);
                }
            }
        }

        // Reuse one array per drawing thread; the native call consumes it synchronously.
        // TRIANGLES and the default white texture match DrawLineEx, preserving batching.
        private static void DrawFillTriangle(Vector2[] triangle,
            Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            triangle[0] = a;
            triangle[1] = b;
            triangle[2] = c;
            Raylib.DrawTriangleStrip(triangle, 3, color);
        }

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
