using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Profiling.Entities
{
    internal readonly record struct PerformanceSnapshot(GamePerformanceSnapshot Game, RenderPerformanceSnapshot Rendering)
    {
        public PerformanceSnapshot Add(PerformanceSnapshot other) => new(Game.Add(other.Game), Rendering.Add(other.Rendering));
    }

    public enum RenderingProfileMode { Off, Frame, SampledShapes, SampledCalls, AllShapes }
}
