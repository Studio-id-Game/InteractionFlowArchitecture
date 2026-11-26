using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities;
using System.Diagnostics.CodeAnalysis;
using static InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities.PerformanceProfiler;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal readonly record struct PerformanceSnapshot
    {
        public required GameSnapshot Game { get; init; }
        public required RenderSnapshot Render { get; init; }

        [SetsRequiredMembers]
        public PerformanceSnapshot(IPerformanceProfilerBag bag)
        {
            Game = new(bag);
            Render = new(bag);
        }

        public PerformanceSnapshot Add(PerformanceSnapshot other) => new()
        {
            Game = Game.Add(other.Game),
            Render = Render.Add(other.Render)
        };

        private static TimeSnapshot Time<T>(IPerformanceProfilerBag bag) where T : PerformanceProfilerCustom, new()
            => bag.GetProfiler<T>()?.GetTimeSnapshot() ?? default;

        private static CountSnapshot Count<T>(IPerformanceProfilerBag bag) where T : PerformanceProfilerCustom, new()
            => bag.GetProfiler<T>()?.GetCountSnapshot() ?? default;

        internal readonly record struct GameSnapshot
        {
            public required TimeSnapshot Frame { get; init; }
            public required TimeSnapshot Wait { get; init; }
            public required CountSnapshot Objects { get; init; }
            public required TimeSnapshot ObjectUpdate { get; init; }
            public required TimeSnapshot Collision { get; init; }
            public required TimeSnapshot Registration { get; init; }

            [SetsRequiredMembers]
            public GameSnapshot(IPerformanceProfilerBag bag)
            {
                Frame = Time<GameMetrics.Frame>(bag);
                Wait = Time<GameMetrics.Wait>(bag);
                Objects = Count<GameMetrics.Objects>(bag);
                ObjectUpdate = Time<GameMetrics.ObjectUpdate>(bag);
                Collision = Time<GameMetrics.Collision>(bag);
                Registration = Time<GameMetrics.Registration>(bag);
            }

            public GameSnapshot Add(GameSnapshot other) => new()
            {
                Frame = Frame.Add(other.Frame),
                Wait = Wait.Add(other.Wait),
                Objects = Objects.Add(other.Objects),
                ObjectUpdate = ObjectUpdate.Add(other.ObjectUpdate),
                Collision = Collision.Add(other.Collision),
                Registration = Registration.Add(other.Registration)
            };
        }

        internal readonly record struct RenderSnapshot
        {
            public required TimeSnapshot Frame { get; init; }
            public required TimeSnapshot BeginDrawing { get; init; }
            public required TimeSnapshot StorageRead { get; init; }
            public required TimeSnapshot DrawDataBuild { get; init; }
            public required TimeSnapshot Drawing { get; init; }
            public required TimeSnapshot EndDrawing { get; init; }
            public required TimeSnapshot Lookup { get; init; }
            public required TimeSnapshot ShapeMatrix { get; init; }
            public required TimeSnapshot Geometry { get; init; }
            public required TimeSnapshot Submission { get; init; }
            public required TimeSnapshot Blend { get; init; }
            public required TimeSnapshot Edge { get; init; }
            public required TimeSnapshot Fill { get; init; }
            public required TimeSnapshot Line { get; init; }
            public required CountSnapshot Commands { get; init; }
            public required CountSnapshot FillCalls { get; init; }
            public required CountSnapshot LineCalls { get; init; }
            public required CountSnapshot BlendCalls { get; init; }

            [SetsRequiredMembers]
            public RenderSnapshot(IPerformanceProfilerBag bag)
            {
                Frame = Time<RenderMetrics.Frame>(bag);
                BeginDrawing = Time<RenderMetrics.BeginDrawing>(bag);
                StorageRead = Time<RenderMetrics.StorageRead>(bag);
                DrawDataBuild = Time<RenderMetrics.DrawDataBuild>(bag);
                Drawing = Time<RenderMetrics.Drawing>(bag);
                EndDrawing = Time<RenderMetrics.EndDrawing>(bag);
                Lookup = Time<RenderMetrics.Lookup>(bag);
                ShapeMatrix = Time<RenderMetrics.ShapeMatrix>(bag);
                Geometry = Time<RenderMetrics.Geometry>(bag);
                Submission = Time<RenderMetrics.Submission>(bag);
                Blend = Time<RenderMetrics.Blend>(bag);
                Edge = Time<RenderMetrics.Edge>(bag);
                Fill = Time<RenderMetrics.Fill>(bag);
                Line = Time<RenderMetrics.Line>(bag);
                Commands = Count<RenderMetrics.Commands>(bag);
                FillCalls = Count<RenderMetrics.FillCalls>(bag);
                LineCalls = Count<RenderMetrics.LineCalls>(bag);
                BlendCalls = Count<RenderMetrics.BlendCalls>(bag);
            }

            public RenderSnapshot Add(RenderSnapshot other) => new()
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
}
