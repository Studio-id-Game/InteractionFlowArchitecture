using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public abstract class CharacterObject(GameObjectId objectId, int life) : GameObject(objectId)
    {
        public float DamageReactionTimer { get; private set; }
        public float DestroyReactionTimer { get; private set; }
        public bool IsWaitDamageReaction => DamageReactionTimer > 0f;
        public bool IsWaitDestroyReaction => DestroyReactionTimer > 0f;
        public float DamageReactionStep => DamageReactionTimer / DamageReactionTime;
        public float DestroyReactionStep => DestroyReactionTimer / DestroyReactionTime;

        public int Life { get; protected set; } = life;

        public virtual float DamageReactionTime => 1f;
        public virtual float DestroyReactionTime => 1f;

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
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

        protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions)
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

            if (Life <= 0)
            {
                return false;
            }

            Life = Math.Max(0, Life - count);

            if (Life == 0)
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
