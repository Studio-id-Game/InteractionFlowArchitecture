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
        private static readonly UnitMesh unitCircle = CreateUnitCircle();
        private static readonly UnitMesh unitRect = CreateUnitRect();
        [ThreadStatic]
        private static Vector2[]? stripBuffer;

        private readonly record struct UnitMesh(Vector2[] StripVertices, int[] OutlineIndices);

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
            in ShapeProfilers profilers, ref RequestCounts requests, object? extendData = null)
        {
            if (shape.ShapeMode == DrawMode.None) return;
            if (shape.ShapeMode == DrawMode.Text)
            {
                DrawText(in objectToWindow, style, transform, in shape, (DrawTextData)extendData!, in profilers, ref requests);
                return;
            }

            Span<Vector2> vertices = stackalloc Vector2[CircleSegments + 1];
            Vector2[]? strip = null;
            Color fillColor, lineColor;
            int count = 0, stripCount = 0;
            using (profilers.Geometry?.TimeMeasure() ?? default)
            {
                var matrix = CreateShapeMatrix(in objectToWindow, transform, in shape);
                fillColor = ToColor(style.FillColor);
                lineColor = ToColor(style.LineColor);
                if (shape.ShapeMode == DrawMode.Line)
                {
                    vertices[0] = Vector2.Transform(Vector2.Zero, matrix);
                    vertices[1] = Vector2.Transform(shape.LineVector, matrix);
                }
                else
                {
                    var mesh = shape.ShapeMode switch
                    {
                        DrawMode.Rect => unitRect,
                        DrawMode.Circle => unitCircle,
                        _ => default
                    };
                    if (mesh.StripVertices is null) return;
                    strip = stripBuffer ??= new Vector2[CircleSegments + 1];
                    var halfSize = shape.Size * 0.5f;
                    count = mesh.StripVertices.Length;
                    for (var i = 0; i < count; i++)
                        strip[i] = Vector2.Transform(mesh.StripVertices[i] * halfSize, matrix);
                    // Preserve the perimeter order independently of the fill's strip order.
                    for (var i = 0; i < count; i++)
                        vertices[i] = strip[mesh.OutlineIndices[i]];
                    vertices[count] = vertices[0];
                    stripCount = count;
                    if (style.FillColor.A > 0)
                    {
                        var a = strip[1] - strip[0];
                        var b = strip[2] - strip[0];
                        if (a.X * b.Y - a.Y * b.X > 0)
                        {
                            // A repeated first vertex adds a degenerate triangle and flips strip parity.
                            Array.Copy(strip, 0, strip, 1, stripCount);
                            stripCount++;
                        }
                    }
                }
            }

            using var submission = profilers.Submission?.TimeMeasure() ?? default;
            Raylib.BeginBlendMode(shape.BlendMode == DrawMode.Additive ? BlendMode.Additive : BlendMode.Alpha);
            requests.Blend.Set(2);
            try
            {
                if (shape.ShapeMode == DrawMode.Line)
                {
                    if (style.LineThickness > 0 && style.LineColor.A > 0)
                    {
                        using (profilers.Line?.TimeMeasure() ?? default)
                            Raylib.DrawLineEx(vertices[0], vertices[1], style.LineThickness, lineColor);
                        requests.Line.Set(1);
                    }
                    return;
                }

                DrawEdges(vertices[..(count + 1)], strip!, stripCount, style, fillColor, lineColor, in profilers);
                if (style.FillColor.A > 0) requests.Fill.Set(1);
                if (style.LineThickness > 0 && style.LineColor.A > 0) requests.Line.Set(count);
            }
            finally
            {
                Raylib.EndBlendMode();
            }
        }

        internal static Color ToColor(DrawColor color) => new(color.R, color.G, color.B, color.A);

        private static void DrawText(in Matrix3x2 objectToWindow, DrawStyle.Snapshot style, DrawTransform transform,
            in DrawShape shape, DrawTextData text, in ShapeProfilers profilers, ref RequestCounts requests)
        {
            if (text.Text.Length == 0 || style.FillColor.A == 0) return;

            var font = Raylib.GetFontDefault();
            var spacing = text.FontSize / 10f;
            Vector2 size;
            Matrix3x2 matrix;
            using (profilers.Geometry?.TimeMeasure() ?? default)
            {
                size = Raylib.MeasureTextEx(font, text.Text, text.FontSize, spacing);
                var measuredShape = shape with { Size = size };
                // Glyph coordinates point downwards, while game coordinates point upwards.
                matrix = Matrix3x2.CreateScale(1, -1) * CreateShapeMatrix(in objectToWindow, transform, in measuredShape);
            }

            using var submission = profilers.Submission?.TimeMeasure() ?? default;
            Raylib.BeginBlendMode(shape.BlendMode == DrawMode.Additive ? BlendMode.Additive : BlendMode.Alpha);
            requests.Blend.Set(2);
            try
            {
                Rlgl.PushMatrix();
                try
                {
                    // Raylib's Matrix4x4 overload uses the transpose of System.Numerics' row-vector convention.
                    Rlgl.MultMatrixf(Matrix4x4.Transpose(new Matrix4x4(matrix)));
                    using (profilers.Fill?.TimeMeasure() ?? default)
                        Raylib.DrawTextEx(font, text.Text, -size * 0.5f, text.FontSize, spacing, ToColor(style.FillColor));
                    requests.Fill.Set(1);
                }
                finally { Rlgl.PopMatrix(); }
            }
            finally { Raylib.EndBlendMode(); }
        }

        private static void DrawEdges(ReadOnlySpan<Vector2> vertices, Vector2[] strip, int stripCount,
            DrawStyle.Snapshot style, Color fillColor, Color lineColor, in ShapeProfilers profilers)
        {
            var edgeCount = vertices.Length - 1;
            if (style.FillColor.A > 0)
            {
                using (profilers.Fill?.TimeMeasure() ?? default)
                    Raylib.DrawTriangleStrip(strip, stripCount, fillColor);
            }
            // Each shape completes its fill before its outline; object/layer order stays intact.
            if (style.LineThickness > 0 && style.LineColor.A > 0)
            {
                using var lines = profilers.Line?.TimeBatchMeasure() ?? default;
                if (lines.IsEnabled)
                {
                    for (int i = 0; i < edgeCount; i++)
                    {
                        lines.Start();
                        Raylib.DrawLineEx(vertices[i], vertices[i + 1], style.LineThickness, lineColor);
                        lines.Stop();
                    }
                }
                else
                {
                    for (int i = 0; i < edgeCount; i++)
                        Raylib.DrawLineEx(vertices[i], vertices[i + 1], style.LineThickness, lineColor);
                }
            }
        }

        private static UnitMesh CreateUnitCircle()
        {
            var vertices = new Vector2[CircleSegments];
            for (var i = 0; i < vertices.Length; i++)
            {
                var angle = MathF.Tau * i / vertices.Length;
                vertices[i] = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
            }
            return CreateUnitMesh(vertices);
        }

        private static UnitMesh CreateUnitRect()
        {
            return CreateUnitMesh([new(-1, -1), new(1, -1), new(1, 1), new(-1, 1)]);
        }

        private static UnitMesh CreateUnitMesh(Vector2[] perimeter)
        {
            var strip = new Vector2[perimeter.Length];
            var outlineIndices = new int[perimeter.Length];
            // Alternate between the two ends of the convex perimeter to form one triangle strip.
            for (var i = 0; i < strip.Length; i++)
            {
                var index = (i & 1) == 0 ? (perimeter.Length - i / 2) % perimeter.Length : (i + 1) / 2;
                strip[i] = perimeter[index];
                outlineIndices[index] = i;
            }
            return new UnitMesh(strip, outlineIndices);
        }
    }
}
