using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using Raylib_cs;
using System;
using System.Numerics;
using Xunit;
using DrawMode = InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer.DrawMode;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class TextDrawingTests
    {
        [Fact]
        public void MixedCommandsKeepTheirPayloadsInOrderAndClearReferences()
        {
            var layer = new DrawLayer(0);
            var reader = layer.CreateDrawReader();
            var text = new DrawTextData("Hello!", 5);
            layer.Add(default, DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle });
            layer.Add(default, DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Text }, text);
            layer.Add(default, DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Rect });

            Assert.Equal(3, reader.Count);
            Assert.Equal(reader.Count, reader.ExtendData.Count);
            Assert.Null(reader.ExtendData[0]);
            Assert.Same(text, reader.ExtendData[1]);
            Assert.Null(reader.ExtendData[2]);
            Assert.Equal(DrawMode.Text, reader.Shapes[1].ShapeMode);

            layer.Clear();
            Assert.Equal(0, reader.Count);
            Assert.Empty(reader.StyleIds);
            Assert.Empty(reader.Transforms);
            Assert.Empty(reader.Shapes);
            Assert.Empty(reader.ExtendData);
        }

        [Fact]
        public void InvalidPayloadsDoNotLeavePartialCommands()
        {
            var layer = new DrawLayer(0);
            var shape = new DrawShape { ShapeMode = DrawMode.Text };
            foreach (var payload in new object?[]
            {
                null, "wrong type", new DrawTextData(null!, 5), new DrawTextData("Hello", 0),
                new DrawTextData("Hello", -1), new DrawTextData("Hello", float.NaN),
                new DrawTextData("Hello", float.PositiveInfinity)
            })
                Assert.Throws<ArgumentException>(() => layer.Add(default, default, DrawTransform.Default, shape, payload));

            Assert.Throws<ArgumentException>(() => layer.Add(default, default, DrawTransform.Default,
                new() { ShapeMode = DrawMode.Circle }, new DrawTextData("Hello", 5)));
            var reader = layer.CreateDrawReader();
            Assert.Equal(0, reader.Count);
            Assert.Empty(reader.Shapes);
            Assert.Empty(reader.ExtendData);
        }

        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_RENDER_IMAGE_TESTS") == "1";

        [Fact(Skip = "Opt-in text rendering using a real Raylib window.", SkipUnless = nameof(IsEnabled))]
        public void TextUsesGameCoordinatesAndRestoresTransformAndBlendState()
        {
            Raylib.InitWindow(128, 128, "InteractionFlow - Text rendering test");
            try
            {
                var target = Raylib.LoadRenderTexture(128, 128);
                try
                {
                    var expected = Render(target, false);
                    try
                    {
                        var actual = Render(target, true);
                        try
                        {
                            int visible = 0;
                            for (int y = 0; y < 128; y++)
                            for (int x = 0; x < 128; x++)
                            {
                                var a = Raylib.GetImageColor(actual, x, y);
                                var e = Raylib.GetImageColor(expected, x, y);
                                Assert.Equal(e, a);
                                if (a.R != 0 || a.G != 0 || a.B != 0) visible++;
                            }
                            Assert.True(visible > 100, "The text and overlay must be visible.");
                        }
                        finally { Raylib.UnloadImage(actual); }
                    }
                    finally { Raylib.UnloadImage(expected); }
                }
                finally { Raylib.UnloadRenderTexture(target); }
            }
            finally { Raylib.CloseWindow(); }
        }

        private static Image Render(RenderTexture2D target, bool command)
        {
            Raylib.BeginTextureMode(target);
            try
            {
                Raylib.ClearBackground(Color.Black);
                if (command)
                {
                    var matrix = Matrix3x2.CreateScale(1, -1) * Matrix3x2.CreateTranslation(64, 64);
                    var shape = new DrawShape
                    {
                        ShapeMode = DrawMode.Text, PositionMode = DrawMode.LeftTop, Position = new(-40, 20),
                        BlendMode = DrawMode.Additive
                    };
                    var style = new DrawStyle.Snapshot(new(255, 255, 255, 255), default, 0);
                    var profilers = default(RaylibShapeRenderer.ShapeProfilers);
                    var requests = default(RaylibShapeRenderer.RequestCounts);
                    try
                    {
                        RaylibShapeRenderer.Draw(in matrix, style, DrawTransform.Default, in shape,
                            in profilers, ref requests, new DrawTextData("Hello", 20));
                    }
                    finally { requests.Dispose(); }
                }
                else
                    Raylib.DrawTextEx(Raylib.GetFontDefault(), "Hello", new(24, 44), 20, 2, Color.White);

                // A subsequent translucent draw checks that neither transform nor blend state leaked.
                Raylib.DrawRectangle(24, 44, 12, 12, new Color(255, 0, 0, 128));
            }
            finally { Raylib.EndTextureMode(); }
            return Raylib.LoadImageFromTexture(target.Texture);
        }
    }
}
