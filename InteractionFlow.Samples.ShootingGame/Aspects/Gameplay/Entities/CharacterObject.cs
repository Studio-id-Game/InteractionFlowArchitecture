using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public abstract class CharacterObject(GameObjectId objectId) : GameObject(objectId)
    {
        private int life = 3;
        public float DamageReactionTimer { get; private set; }
        public float DestroyReactionTimer { get; private set; }
        public bool IsWaitDamageReaction => DamageReactionTimer > 0f;
        public bool IsWaitDestroyReaction => DestroyReactionTimer > 0f;
        public int Life => life;

        public virtual float DamageReactionTime => 1f;
        public virtual float DestroyReactionTime => 1f;

        protected override void OnUpdate(GameObjectUpdateInfo info)
        {
            if (IsWaitDamageReaction)
            {
                DamageReactionTimer -= info.World.DeltaSeconds;
            }
            else
            {
                DamageReactionTimer = 0f;
            }
        }

        protected override void OnDestroy(GameObjectUpdateInfo info)
        {
            if (IsWaitDestroyReaction)
            {
                DestroyReactionTimer -= info.World.DeltaSeconds;
            }
            else
            {
                DestroyReactionTimer = 0f;
                State = GameObjectLifeTime.Remove;
            }
        }

        protected bool GetDamage(int count)
        {
            if (IsWaitDamageReaction)
            {
                return false;
            }

            if (life <= 0)
            {
                return false;
            }

            life = Math.Max(0, life - count);

            if (life == 0)
            {
                State = GameObjectLifeTime.Destroy;
                DestroyReactionTimer = DestroyReactionTime;
            }
            else
            {
                DamageReactionTimer = DamageReactionTime;
            }

            return true;
        }
    }
}
