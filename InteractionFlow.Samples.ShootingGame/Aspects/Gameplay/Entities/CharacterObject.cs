using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public abstract class CharacterObject(GameObjectId objectId, int life) : SceneObejct(objectId)
    {
        public int MaxLife { get; protected set; } = life;

        public int Life { get; protected set; } = life;

        public float LifeStep => (float)Life / MaxLife;

        public ObjectTimer DamagingTimer { get; } = new() { MaxTime = 0.01f };

        protected override bool ShouldDestroy => Life == 0;

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            var deltaSeconds = info.World.DeltaSeconds;
            if (DamagingTimer.IsRunning)
            {
                DamagingTimer.Update(deltaSeconds);

                if (DamagingTimer.IsEnd)
                {
                    DamagingTimer.Reset();
                }
            }
        }

        protected bool GetDamage(int count)
        {
            if (DamagingTimer.IsRunning)
            {
                return false;
            }

            if (Life <= 0)
            {
                return false;
            }

            Life = Math.Max(0, Life - count);

            if (Life > 0)
            {
                DamagingTimer.Update(float.Epsilon);
            }

            return true;
        }

        protected static bool SendDamage(int count, CharacterObject other)
        {
            return other.GetDamage(count);
        }
    }
}
