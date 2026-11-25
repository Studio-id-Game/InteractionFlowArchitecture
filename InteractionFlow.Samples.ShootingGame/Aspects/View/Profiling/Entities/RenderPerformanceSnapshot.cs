using static InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities.PerformanceProfiler;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities
{
    internal readonly record struct RenderPerformanceSnapshot
    {
        public TimeSnapshot Frame { get; init; }
        public TimeSnapshot BeginDrawing { get; init; }
        public TimeSnapshot StorageRead { get; init; }
        public TimeSnapshot DrawDataBuild { get; init; }
        public TimeSnapshot Drawing { get; init; }
        public TimeSnapshot EndDrawing { get; init; }
        public TimeSnapshot Lookup { get; init; }
        public TimeSnapshot ShapeMatrix { get; init; }
        public TimeSnapshot Geometry { get; init; }
        public TimeSnapshot Submission { get; init; }
        public TimeSnapshot Blend { get; init; }
        public TimeSnapshot Edge { get; init; }
        public TimeSnapshot Fill { get; init; }
        public TimeSnapshot Line { get; init; }
        public CountSnapshot Commands { get; init; }
        public CountSnapshot FillCalls { get; init; }
        public CountSnapshot LineCalls { get; init; }
        public CountSnapshot BlendCalls { get; init; }

        public RenderPerformanceSnapshot Add(RenderPerformanceSnapshot other) => new()
        {
            Frame = Frame.Add(other.Frame),
            BeginDrawing = BeginDrawing.Add(other.BeginDrawing),
            StorageRead = StorageRead.Add(other.StorageRead),
            DrawDataBuild = DrawDataBuild.Add(other.DrawDataBuild),
            Drawing = Drawing.Add(other.Drawing),
            EndDrawing = EndDrawing.Add(other.EndDrawing),
            Lookup = Lookup.Add(other.Lookup),
            ShapeMatrix = ShapeMatrix.Add(other.ShapeMatrix),
            Geometry = Geometry.Add(other.Geometry),
            Submission = Submission.Add(other.Submission),
            Blend = Blend.Add(other.Blend),
            Edge = Edge.Add(other.Edge),
            Fill = Fill.Add(other.Fill),
            Line = Line.Add(other.Line),
            Commands = Commands.Add(other.Commands),
            FillCalls = FillCalls.Add(other.FillCalls),
            LineCalls = LineCalls.Add(other.LineCalls),
            BlendCalls = BlendCalls.Add(other.BlendCalls)
        };
    }
}
