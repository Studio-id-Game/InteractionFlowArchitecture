using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using Raylib_cs;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using System;
using System.IO;
using System.Numerics;
using Xunit;
using ShapeMode = InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer.DrawMode;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class RaylibShapeImageTests
    {
        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_RENDER_IMAGE_TESTS") == "1";

        [Fact(Skip = "Opt-in pixel comparison using a real Raylib window.", SkipUnless = nameof(IsEnabled))]
        public void UnifiedBackendMatchesLegacyAcrossShapesTransformsAndBlending()
        {
            var path = Environment.GetEnvironmentVariable("SHOOTING_RENDER_IMAGE_OUTPUT")!;
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            using var csv = new StreamWriter(path);
            csv.WriteLine("case,shape,matrix,style,normal_differing_pixels,sampled_differing_pixels");
            Raylib.InitWindow(192, 192, "InteractionFlow - Renderer pixel comparison");
            try
            {
                Raylib.SetTargetFPS(0);
                var matrices = new[]
                {
                    Matrix3x2.CreateTranslation(96, 96),
                    Matrix3x2.CreateScale(1.4f, 0.6f) * Matrix3x2.CreateRotation(0.4f) * Matrix3x2.CreateTranslation(96, 96),
                    Matrix3x2.CreateScale(-1.1f, 0.8f) * Matrix3x2.CreateRotation(-0.7f) * Matrix3x2.CreateTranslation(96, 96),
                    Matrix3x2.CreateScale(0.7f, -1.6f) * Matrix3x2.CreateRotation(0.9f) * Matrix3x2.CreateTranslation(96, 96),
                    Matrix3x2.CreateScale(0, 1) * Matrix3x2.CreateTranslation(96, 96),
                    Matrix3x2.CreateScale(0) * Matrix3x2.CreateTranslation(96, 96)
                };
                var shapes = new[]
                {
                    new DrawShape { ShapeMode = ShapeMode.Circle, CircleRadius = 22 },
                    new DrawShape { ShapeMode = ShapeMode.Rect, RectSize = new(48, 36), PositionMode = ShapeMode.LeftTop },
                    new DrawShape { ShapeMode = ShapeMode.Line, LineVector = new(30, 18), Position = new(2, 3) }
                };
                int caseIndex = 0;
                for (int shapeIndex = 0; shapeIndex < shapes.Length; shapeIndex++)
                for (int matrixIndex = 0; matrixIndex < matrices.Length; matrixIndex++)
                for (int styleIndex = 0; styleIndex < 5; styleIndex++)
                {
                    var shape = shapes[shapeIndex] with { BlendMode = styleIndex == 2 ? ShapeMode.Additive : ShapeMode.Alpha };
                    var style = new DrawStyle.Snapshot(
                        new DrawColor(230, 100, 35, styleIndex == 3 ? (byte)0 : styleIndex == 1 || styleIndex == 2 ? (byte)120 : (byte)255),
                        new DrawColor(35, 100, 220, styleIndex == 4 ? (byte)0 : styleIndex == 1 ? (byte)150 : (byte)255),
                        styleIndex == 4 ? 0 : 3);
                    var transform = caseIndex % 2 == 0 ? DrawTransform.Default : new DrawTransform(new(3, -4), 0.8f, 25);
                    var legacy = Render(matrices[matrixIndex], transform, shape, style, 0);
                    try
                    {
                        var normal = Render(matrices[matrixIndex], transform, shape, style, 1);
                        int normalDiff;
                        try { normalDiff = Difference(legacy, normal); }
                        finally { Raylib.UnloadImage(normal); }
                        var sampled = Render(matrices[matrixIndex], transform, shape, style, 2);
                        int sampledDiff;
                        try { sampledDiff = Difference(legacy, sampled); }
                        finally { Raylib.UnloadImage(sampled); }
                        csv.WriteLine($"{caseIndex},{shape.ShapeMode},{matrixIndex},{styleIndex},{normalDiff},{sampledDiff}");
                        csv.Flush();
                        Assert.True(normalDiff == 0 && sampledDiff == 0,
                            $"Case {caseIndex}: shape={shape.ShapeMode}, matrix={matrixIndex}, style={styleIndex}, normal={normalDiff}, sampled={sampledDiff}");
                    }
                    finally { Raylib.UnloadImage(legacy); }
                    caseIndex++;
                }
                Assert.Equal(90, caseIndex);
                using var allocations = new StreamWriter(path + ".allocations.csv");
                allocations.WriteLine("backend,draws,managed_allocated_bytes");
                var allocationShape = new DrawShape { ShapeMode = ShapeMode.Circle, CircleRadius = 22 };
                var allocationStyle = new DrawStyle.Snapshot(new(230, 100, 35, 255), new(35, 100, 220, 255), 3);
                for (int backend = 1; backend <= 2; backend++)
                {
                    using var storage = new GameObjectStorage();
                    var owner = new RayLibWindow(storage, new TestProfilerBag()) { ProfileMode = backend == 1 ? RenderingProfileMode.Off : RenderingProfileMode.SampledCalls };
                    owner.ConfigureProfiling();
                    Raylib.BeginDrawing();
                    for (int i = 0; i < 10; i++)
                        Draw(matrices[0], DrawTransform.Default, allocationShape, allocationStyle, backend, owner);
                    var before = GC.GetAllocatedBytesForCurrentThread();
                    for (int i = 0; i < 64; i++)
                        Draw(matrices[0], DrawTransform.Default, allocationShape, allocationStyle, backend, owner);
                    var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
                    Raylib.EndDrawing();
                    allocations.WriteLine($"{backend},64,{bytes}");
                    Assert.Equal(0, bytes);
                }
            }
            finally { Raylib.CloseWindow(); }
        }

        private static Image Render(Matrix3x2 matrix, DrawTransform transform, DrawShape shape, DrawStyle.Snapshot style, int backend)
        {
            Raylib.BeginDrawing();
            Raylib.ClearBackground(new Color(50, 60, 70, 255));
            using var storage = new GameObjectStorage();
            var owner = new RayLibWindow(storage, new TestProfilerBag()) { ProfileMode = backend == 1 ? RenderingProfileMode.Off : RenderingProfileMode.SampledCalls };
            owner.ConfigureProfiling();
            Draw(matrix, transform, shape, style, backend, owner);
            // An overlapping alpha rectangle checks the restored blend state and retained drawing order.
            var overlay = new DrawShape { ShapeMode = ShapeMode.Rect, Position = new(10, 5), RectSize = new(24, 14) };
            var overlayStyle = new DrawStyle.Snapshot(new(20, 220, 80, 130), new(160, 20, 60, 180), 2);
            Draw(Matrix3x2.CreateTranslation(96, 96), DrawTransform.Default, overlay, overlayStyle, backend, owner);
            Rlgl.DrawRenderBatchActive();
            var image = Raylib.LoadImageFromScreen();
            Raylib.EndDrawing();
            return image;
        }

        private static void Draw(Matrix3x2 matrix, DrawTransform transform, DrawShape shape,
            DrawStyle.Snapshot style, int backend, RayLibWindow owner)
        {
            if (backend == 0) LegacyShapeRendererReference.Draw(in matrix, style, transform, in shape);
            else
            {
                var details = owner.GetShapeProfilers();
                var requests = owner.GetRequestCounts();
                try { RaylibShapeRenderer.Draw(in matrix, style, transform, in shape, in details, backend == 2, ref requests); }
                finally { requests.Dispose(); }
            }
        }

        private static int Difference(Image expected, Image actual)
        {
            Assert.Equal(expected.Width, actual.Width);
            Assert.Equal(expected.Height, actual.Height);
            int different = 0;
            for (int y = 0; y < expected.Height; y++)
            for (int x = 0; x < expected.Width; x++)
            {
                var e = Raylib.GetImageColor(expected, x, y);
                var a = Raylib.GetImageColor(actual, x, y);
                if (e.R != a.R || e.G != a.G || e.B != a.B || e.A != a.A) different++;
            }
            return different;
        }
    }
}
