using System;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class PerformanceData
    {
        private readonly Lock gate = new();
        private TimeSpan gameFrameTime;
        private TimeSpan viewFrameTime;
        private int gameObjectCount;

        public readonly record struct Snapshot(TimeSpan GameFrameTime, TimeSpan ViewFrameTime, int GameObjectCount)
        {
            public Snapshot Add(Snapshot other)
            {
                return new(
                    GameFrameTime + other.GameFrameTime,
                    ViewFrameTime + other.ViewFrameTime,
                    Math.Max(GameObjectCount, other.GameObjectCount)
                );
            }
        }

        public void SetGameFrameTime(TimeSpan elapsed)
        {
            lock (gate)
                gameFrameTime = elapsed;
        }

        public void SetViewFrameTime(TimeSpan elapsed)
        {
            lock (gate)
                viewFrameTime = elapsed;
        }

        public void SetGameObjectCount(int count)
        {
            lock (gate)
                gameObjectCount = count;
        }

        public Snapshot GetSnapshot()
        {
            lock (gate)
                return new(gameFrameTime, viewFrameTime, gameObjectCount);
        }
    }
}
