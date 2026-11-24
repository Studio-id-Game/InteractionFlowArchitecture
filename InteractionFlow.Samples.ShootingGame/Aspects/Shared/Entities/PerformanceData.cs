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
        private TimeSpan objectUpdateTime;
        private TimeSpan collisionTime;
        private TimeSpan objectRegistrationTime;

        public readonly record struct Snapshot(
            TimeSpan GameFrameTime, TimeSpan ViewFrameTime, int GameObjectCount,
            TimeSpan ObjectUpdateTime = default, TimeSpan CollisionTime = default,
            TimeSpan ObjectRegistrationTime = default)
        {
            public Snapshot Add(Snapshot other)
            {
                return new(
                    GameFrameTime + other.GameFrameTime,
                    ViewFrameTime + other.ViewFrameTime,
                    Math.Max(GameObjectCount, other.GameObjectCount),
                    ObjectUpdateTime + other.ObjectUpdateTime,
                    CollisionTime + other.CollisionTime,
                    ObjectRegistrationTime + other.ObjectRegistrationTime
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
                return new(gameFrameTime, viewFrameTime, gameObjectCount,
                    objectUpdateTime, collisionTime, objectRegistrationTime);
        }

        public void SetGameProcessingTimes(TimeSpan objectUpdate, TimeSpan collision, TimeSpan objectRegistration)
        {
            lock (gate)
            {
                objectUpdateTime = objectUpdate;
                collisionTime = collision;
                objectRegistrationTime = objectRegistration;
            }
        }
    }
}
