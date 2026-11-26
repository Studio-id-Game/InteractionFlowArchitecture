using static InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities.PerformanceProfiler;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities
{
    internal readonly record struct GamePerformanceSnapshot
    {
        public TimeSnapshot Frame { get; init; }
        public TimeSnapshot Wait { get; init; }
        public CountSnapshot Objects { get; init; }
        public TimeSnapshot ObjectUpdate { get; init; }
        public TimeSnapshot Collision { get; init; }
        public TimeSnapshot Registration { get; init; }

        public GamePerformanceSnapshot Add(GamePerformanceSnapshot other) => new()
        {
            Frame = Frame.Add(other.Frame),
            Wait = Wait.Add(other.Wait),
            Objects = Objects.Add(other.Objects),
            ObjectUpdate = ObjectUpdate.Add(other.ObjectUpdate),
            Collision = Collision.Add(other.Collision),
            Registration = Registration.Add(other.Registration)
        };
    }
}
