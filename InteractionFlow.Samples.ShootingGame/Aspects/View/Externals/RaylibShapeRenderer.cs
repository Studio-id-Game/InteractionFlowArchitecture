using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Externals;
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
            RenderingProfiler profiler)
        {
            if (shape.ShapeMode == DrawMode.None) return;

            Matrix3x2 matrix;
            using (profiler.Measure(RenderingPhase.ShapeMatrix))
                matrix = CreateShapeMatrix(in objectToWindow, transform, in shape);
            using (profiler.Measure(RenderingPhase.Blend))
                Raylib.BeginBlendMode(shape.BlendMode == DrawMode.Additive ? BlendMode.Additive : BlendMode.Alpha);
            profiler.RecordBlendCalls(2);
            try
            {
                if (shape.ShapeMode == DrawMode.Line)
                {
                    if (style.LineThickness > 0 && style.LineColor.A > 0)
                    {
                        Vector2 a, b;
                        Color color;
                        using (profiler.Measure(RenderingPhase.Geometry))
                        {
                            a = Vector2.Transform(Vector2.Zero, matrix);
                            b = Vector2.Transform(shape.LineVector, matrix);
                            color = ToColor(style.LineColor);
                        }
                        using (profiler.Measure(RenderingPhase.Submission))
                        using (profiler.Measure(RenderingPhase.Line))
                            Raylib.DrawLineEx(a, b, style.LineThickness, color);
                        profiler.RecordGeometry(1, false, true);
                    }
                    return;
                }

                Span<Vector2> vertices = stackalloc Vector2[CircleSegments];
                Vector2[] triangle;
                Vector2 center;
                Color fillColor, lineColor;
                int count;
                using (profiler.Measure(RenderingPhase.Geometry))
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

                using (profiler.Measure(RenderingPhase.Submission))
                {
                    if (profiler.MeasureCalls)
                        DrawEdges(vertices[..count], triangle, center, style, fillColor, lineColor, new ProfiledSubmission(profiler));
                    else
                        DrawEdges(vertices[..count], triangle, center, style, fillColor, lineColor, new Submission());
                }
                profiler.RecordGeometry(count, style.FillColor.A > 0, style.LineThickness > 0 && style.LineColor.A > 0);
            }
            finally
            {
                using (profiler.Measure(RenderingPhase.Blend))
                    Raylib.EndBlendMode();
            }
        }

        internal static Color ToColor(DrawColor color) => new(color.R, color.G, color.B, color.A);

        // Both paths share the same edge traversal and native call order.
        // Struct specialization removes diagnostic hooks from the normal submission path.
        private static void DrawEdges<TSubmission>(ReadOnlySpan<Vector2> vertices, Vector2[] triangle, Vector2 center,
            DrawStyle.Snapshot style, Color fillColor, Color lineColor, TSubmission submission)
            where TSubmission : struct, ISubmission
        {
            for (int i = 0; i < vertices.Length; i++)
            {
                submission.BeginEdge();
                var a = vertices[i];
                var b = vertices[(i + 1) % vertices.Length];
                var edgeA = a - center;
                var edgeB = b - center;
                var fill = style.FillColor.A > 0;
                // Raylib expects counter-clockwise triangles in its Y-down screen coordinates.
                var reverse = fill && edgeA.X * edgeB.Y - edgeA.Y * edgeB.X > 0;
                var line = style.LineThickness > 0 && style.LineColor.A > 0;
                submission.EndEdge();
                if (fill)
                {
                    if (reverse) submission.Fill(triangle, center, b, a, fillColor);
                    else submission.Fill(triangle, center, a, b, fillColor);
                }
                // Thickness stays in screen pixels, independent of object/world scale.
                if (line) submission.Line(a, b, style.LineThickness, lineColor);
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
