using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using Raylib_cs;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Numerics;
using System.Runtime.InteropServices;
using Xunit;
using ShapeMode = InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer.DrawMode;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    // Diagnostic native replay: freeze engine-generated geometry, retain 32 segments and fill/line order.
    // This isolates the backend; it is not a concurrent GameLoop capacity measurement.
    public sealed class RaylibBackendProbeTests
    {
        public static bool IsEnabled => Environment.GetEnvironmentVariable("SHOOTING_BACKEND_PROBE") == "1";
        private enum Variant { Baseline59, Uncapped, Flush, Finish, UnifiedTriangles }
        private sealed record Polygon(Vector2 Center, Vector2[] Vertices, DrawStyle.Snapshot Style);

        [Fact(Skip = "Opt-in Release native backend diagnosis with a Raylib window.", SkipUnless = nameof(IsEnabled))]
        public void ProbeBackend()
        {
#if DEBUG
            throw new InvalidOperationException("Run in Release configuration.");
#else
            var path = Environment.GetEnvironmentVariable("SHOOTING_BACKEND_PROBE_OUTPUT")!;
            var frames = int.Parse(Environment.GetEnvironmentVariable("SHOOTING_BACKEND_PROBE_FRAMES") ?? "120");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            Raylib.InitWindow(600, 600, "InteractionFlow - Raylib backend diagnosis");
            try
            {
                using var native = new NativeApi();
                var scene = CreateScene();
                using (var counts = new StreamWriter(path + ".batches.csv"))
                {
                    counts.WriteLine("variant,api_calls,nonempty_records,automatic_flushes,tail_records,triangle_mode,line_mode,triangle_texture,line_texture");
                    ProbeRecords(scene, false, native, counts);
                    ProbeRecords(scene, true, native, counts);
                }
                VerifyPixels(scene, path + ".pixels.csv");
                using var csv = new StreamWriter(path);
                csv.WriteLine("trial,variant,frame,drawing_ms,flush_ms,finish_ms,end_ms,total_ms");
                for (int trial = 0; trial < 2; trial++)
                {
                    var variants = Enum.GetValues<Variant>();
                    if (trial == 1) Array.Reverse(variants);
                    foreach (var variant in variants)
                    {
                        Raylib.SetTargetFPS(variant == Variant.Baseline59 ? 59 : 0);
                        for (int frame = -30; frame < frames; frame++)
                        {
                            if (Raylib.WindowShouldClose()) throw new OperationCanceledException("Probe window closed.");
                            var start = Stopwatch.GetTimestamp();
                            Raylib.BeginDrawing();
                            Raylib.ClearBackground(Color.LightGray);
                            var drawStart = Stopwatch.GetTimestamp();
                            Replay(scene, variant == Variant.UnifiedTriangles);
                            var drawing = Stopwatch.GetElapsedTime(drawStart).TotalMilliseconds;
                            double flush = 0, finish = 0;
                            if (variant is Variant.Flush or Variant.Finish)
                            {
                                var t = Stopwatch.GetTimestamp();
                                Rlgl.DrawRenderBatchActive();
                                flush = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                            }
                            if (variant == Variant.Finish)
                            {
                                var t = Stopwatch.GetTimestamp();
                                native.Finish();
                                finish = Stopwatch.GetElapsedTime(t).TotalMilliseconds;
                            }
                            var endStart = Stopwatch.GetTimestamp();
                            Raylib.EndDrawing();
                            var end = Stopwatch.GetElapsedTime(endStart).TotalMilliseconds;
                            var total = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                            if (frame >= 0)
                                csv.WriteLine(FormattableString.Invariant($"{trial},{variant},{frame},{drawing:F6},{flush:F6},{finish:F6},{end:F6},{total:F6}"));
                        }
                        csv.Flush();
                    }
                }
            }
            finally
            {
                Raylib.CloseWindow();
            }
#endif
        }

        private static List<Polygon> CreateScene()
        {
            var objects = new List<GameObject>();
            var random = new Random(20261124);
            var playerId = GameObjectId.New<Player>(id => new Player(id));
            objects.Add(playerId.CreateGameObject().Value!);
            for (int i = 0; i < 2000; i++)
            {
                var position = new Vector2((random.NextSingle() - 0.5f) * 50, 100 + (random.NextSingle() - 0.5f) * 50);
                var id = GameObjectId.New<Enemy>(id => new Enemy(id) { Position = position, Speed = 0.1f });
                objects.Add(id.CreateGameObject().Value!);
            }
            var world = new WorldData(new(200, 200), new(0.5f, 0.1f), 1f / 60);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var additions = new List<GameObjectId>();
            foreach (var obj in objects) obj.Update(info, additions);
            var draw = new DrawSystem();
            using var data = draw.EnterRendering(objects);
            var worldMatrix = RaylibShapeRenderer.CreateWorldToWindow(world, new(600, 600));
            var result = new List<Polygon>();
            var textCommands = 0;
            foreach (var layer in data.LayerReaders.Span)
            {
                for (int i = 0; i < layer.Count; i++)
                {
                    var shape = layer.Shapes[i];
                    // 円の塗りと輪郭線のバッチ処理を比較する診断なので、Enemyの名前は除外する。
                    if (shape.ShapeMode == ShapeMode.Text)
                    {
                        textCommands++;
                        continue;
                    }
                    Assert.Equal(ShapeMode.Circle, shape.ShapeMode);
                    Assert.Equal(ShapeMode.Alpha, shape.BlendMode);
                    var objectMatrix = RaylibShapeRenderer.CreateObjectMatrix(data.ObjectTransforms[layer.ObjectIds[i]]) * worldMatrix;
                    var matrix = RaylibShapeRenderer.CreateShapeMatrix(in objectMatrix, layer.Transforms[i], in shape);
                    var vertices = new Vector2[32];
                    for (int j = 0; j < vertices.Length; j++)
                    {
                        var angle = MathF.Tau * j / vertices.Length;
                        vertices[j] = Vector2.Transform(new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * shape.Size * 0.5f, matrix);
                    }
                    result.Add(new(Vector2.Transform(Vector2.Zero, matrix), vertices, data.Styles[layer.StyleIds[i]]));
                }
            }
            Assert.Equal(2000, textCommands);
            Assert.Equal(2001, result.Count);
            return result;
        }

        private static void Replay(List<Polygon> scene, bool unified, NativeBatch? observe = null)
        {
            // Reused array overload pins these three vertices for one native call, without allocation per edge.
            var triangle = new Vector2[3];
            foreach (var polygon in scene)
            {
                Raylib.BeginBlendMode(BlendMode.Alpha);
                var fill = RaylibShapeRenderer.ToColor(polygon.Style.FillColor);
                var line = RaylibShapeRenderer.ToColor(polygon.Style.LineColor);
                var vertices = polygon.Vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    var a = vertices[i];
                    var b = vertices[(i + 1) % vertices.Length];
                    var edgeA = a - polygon.Center;
                    var edgeB = b - polygon.Center;
                    var reverse = edgeA.X * edgeB.Y - edgeA.Y * edgeB.X > 0;
                    triangle[0] = polygon.Center;
                    triangle[1] = reverse ? b : a;
                    triangle[2] = reverse ? a : b;
                    if (unified) Raylib.DrawTriangleStrip(triangle, 3, fill);
                    else Raylib.DrawTriangle(triangle[0], triangle[1], triangle[2], fill);
                    observe?.Observe(true);
                    Raylib.DrawLineEx(a, b, polygon.Style.LineThickness, line);
                    observe?.Observe(false);
                }
                Raylib.EndBlendMode();
            }
        }

        private static void VerifyPixels(List<Polygon> scene, string path)
        {
            Image first = default, second = default;
            try
            {
                Raylib.SetTargetFPS(0);
                Raylib.BeginDrawing();
                Raylib.ClearBackground(Color.LightGray);
                Replay(scene, false);
                Rlgl.DrawRenderBatchActive();
                first = Raylib.LoadImageFromScreen();
                Raylib.EndDrawing();
                Raylib.BeginDrawing();
                Raylib.ClearBackground(Color.LightGray);
                Replay(scene, true);
                Rlgl.DrawRenderBatchActive();
                second = Raylib.LoadImageFromScreen();
                Raylib.EndDrawing();
                Assert.Equal(600, first.Width);
                Assert.Equal(600, first.Height);
                Assert.Equal(first.Width, second.Width);
                Assert.Equal(first.Height, second.Height);
                for (int y = 0; y < 600; y++)
                    for (int x = 0; x < 600; x++)
                        Assert.Equal(Raylib.GetImageColor(first, x, y), Raylib.GetImageColor(second, x, y));
                File.WriteAllText(path, "width,height,differing_pixels\n600,600,0\n");
            }
            finally
            {
                if (first.Width > 0) Raylib.UnloadImage(first);
                if (second.Width > 0) Raylib.UnloadImage(second);
            }
        }

        private static void ProbeRecords(List<Polygon> scene, bool unified, NativeApi native, StreamWriter csv)
        {
            Raylib.SetTargetFPS(0);
            using var batch = new NativeBatch(native);
            Raylib.BeginDrawing();
            Raylib.ClearBackground(Color.LightGray);
            Replay(scene, unified, batch);
            var tail = batch.State().Count;
            Rlgl.DrawRenderBatchActive();
            Raylib.EndDrawing();
            csv.WriteLine($"{(unified ? "UnifiedTriangles" : "Original")},{batch.Calls},{batch.Records},{batch.Flushes},{tail},{batch.TriangleMode},{batch.LineMode},{batch.TriangleTexture},{batch.LineTexture}");
            Assert.Equal(2001L * 32 * 2, batch.Calls);
        }

        private sealed class NativeApi : IDisposable
        {
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            private delegate IntPtr GetProc([MarshalAs(UnmanagedType.LPStr)] string name);
            [UnmanagedFunctionPointer(CallingConvention.Winapi)]
            public delegate void FinishCall();
            [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
            public delegate void SetBatchCall(IntPtr batch);
            private readonly IntPtr library;
            public FinishCall Finish { get; }
            public SetBatchCall SetBatch { get; }
            public NativeApi()
            {
                library = NativeLibrary.Load(Raylib.GetLibraryPath(Raylib.NativeLibName));
                var get = Marshal.GetDelegateForFunctionPointer<GetProc>(NativeLibrary.GetExport(library, "rlGetProcAddress"));
                var finish = get("glFinish");
                Assert.NotEqual(IntPtr.Zero, finish);
                Finish = Marshal.GetDelegateForFunctionPointer<FinishCall>(finish);
                SetBatch = Marshal.GetDelegateForFunctionPointer<SetBatchCall>(NativeLibrary.GetExport(library, "rlSetRenderBatchActive"));
            }
            public void Dispose() => NativeLibrary.Free(library);
        }

        private sealed class NativeBatch : IDisposable
        {
            private readonly NativeApi native;
            private readonly IntPtr pointer;
            private BatchState previous;
            public long Calls, Records, Flushes;
            public int TriangleMode, LineMode;
            public uint TriangleTexture, LineTexture;
            public readonly record struct BatchState(int Count, int Vertices, int Mode, uint Texture);

            public NativeBatch(NativeApi native)
            {
                this.native = native;
                pointer = Marshal.AllocHGlobal(Marshal.SizeOf<RenderBatch>());
                Marshal.StructureToPtr(Rlgl.LoadRenderBatch(1, Rlgl.DEFAULT_BATCH_BUFFER_ELEMENTS), pointer, false);
                native.SetBatch(pointer);
                previous = State();
            }
            public BatchState State()
            {
                var batch = Marshal.PtrToStructure<RenderBatch>(pointer);
                var draws = Marshal.ReadIntPtr(pointer, Marshal.OffsetOf<RenderBatch>(nameof(RenderBatch.Draws)).ToInt32());
                var draw = Marshal.PtrToStructure<DrawCall>(draws + (batch.DrawCounter - 1) * Marshal.SizeOf<DrawCall>());
                return new(batch.DrawCounter, draw.VertexCount, (int)draw.Mode, draw.TextureId);
            }
            public void Observe(bool triangle)
            {
                var current = State();
                if (current.Count < previous.Count || (current.Count == previous.Count && current.Vertices < previous.Vertices)) Flushes++;
                if (previous.Vertices == 0 || current.Count != previous.Count || current.Mode != previous.Mode ||
                    current.Texture != previous.Texture || current.Vertices < previous.Vertices) Records++;
                if (triangle) { TriangleMode = current.Mode; TriangleTexture = current.Texture; }
                else { LineMode = current.Mode; LineTexture = current.Texture; }
                Calls++;
                previous = current;
            }
            public void Dispose()
            {
                native.SetBatch(IntPtr.Zero);
                Rlgl.UnloadRenderBatch(Marshal.PtrToStructure<RenderBatch>(pointer));
                Marshal.FreeHGlobal(pointer);
            }
        }
    }
}
