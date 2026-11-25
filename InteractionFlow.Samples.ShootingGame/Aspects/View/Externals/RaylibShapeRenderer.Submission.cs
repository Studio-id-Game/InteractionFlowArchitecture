using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Externals;
using Raylib_cs;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal static partial class RaylibShapeRenderer
    {
        private interface ISubmission
        {
            void BeginEdge();
            void EndEdge();
            void Fill(Vector2[] triangle, Vector2 a, Vector2 b, Vector2 c, Color color);
            void Line(Vector2 a, Vector2 b, float thickness, Color color);
        }

        private readonly struct Submission : ISubmission
        {
            public void BeginEdge() { }
            public void EndEdge() { }
            public void Fill(Vector2[] triangle, Vector2 a, Vector2 b, Vector2 c, Color color) =>
                DrawFillTriangle(triangle, a, b, c, color);
            public void Line(Vector2 a, Vector2 b, float thickness, Color color) =>
                Raylib.DrawLineEx(a, b, thickness, color);
        }

        private struct ProfiledSubmission(RenderingProfiler profiler) : ISubmission
        {
            private RenderingProfiler.Scope edge;
            public void BeginEdge() => edge = profiler.Measure(RenderingPhase.Edge);
            public void EndEdge() => edge.Dispose();
            public void Fill(Vector2[] triangle, Vector2 a, Vector2 b, Vector2 c, Color color)
            {
                using var timing = profiler.Measure(RenderingPhase.Fill);
                DrawFillTriangle(triangle, a, b, c, color);
            }
            public void Line(Vector2 a, Vector2 b, float thickness, Color color)
            {
                using var timing = profiler.Measure(RenderingPhase.Line);
                Raylib.DrawLineEx(a, b, thickness, color);
            }
        }

    }
}
