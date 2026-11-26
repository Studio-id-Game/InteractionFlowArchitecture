using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System;
using System.Collections.Generic;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class PlayerBullet : CharacterObject
    {
        private bool shouldDestroy;
        private bool hitEnemy;
        float drawScale = 1f;

        public PlayerBullet(GameObjectId objectId, Player player, Vector2 position, float damage)
            : base(objectId, 1)
        {
            Player = player;
            Power = damage;
            Position = position;
            DestroyingTimer.MaxTime = 0.5f;
        }

        public override float HitRadius => 2 + Power * 2;

        public Player Player { get; }

        public float Power { get; }

        public override bool ShouldDestroy => shouldDestroy;

        protected override void OnUpdate(GameObjectUpdateInfo state, List<GameObjectId> additions)
        {
            base.OnUpdate(state, additions);
            var view = state.World;
            var speed = new Vector2(0, 200);

            Position += speed * view.DeltaSeconds;

            if (!view.IsInsideWorld(Position, new Vector2(HitRadius, HitRadius)))
            {
                shouldDestroy = true;
            }

        }

        protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnDestroy(info, additions);
            if (hitEnemy)
            {
                drawScale += 0.1f;
            }
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            var time = LivingTimer.Time + DestroyingTimer.Time;
            writer.DrawShape(
                new("PlayerBullet_B"),
                new DrawTransform(default, drawScale, 0),
                new() { ShapeMode = DrawMode.Circle, BlendMode = DrawMode.Additive, CircleRadius = HitRadius }
            );

            writer.DrawShape(
                new("PlayerBullet_A"),
                new DrawTransform(default, drawScale, time * 360 * 3),
                new() { ShapeMode = DrawMode.Rect, BlendMode = DrawMode.Alpha, RectSize = new Vector2(HitRadius * 1f) }
            );

            writer.DrawShape(
                new("PlayerBullet_A"),
                new DrawTransform(default, drawScale, -time * 360 * 1),
                new() { ShapeMode = DrawMode.Rect, BlendMode = DrawMode.Alpha, RectSize = new Vector2(HitRadius * 0.5f) }
            );

        }

        protected override void OnCollision(GameObjectCollisionInfo state, GameObject other)
        {
            if (hitEnemy) return;

            switch (other)
            {
                case Enemy e:
                    if (SendDamage((int)Math.Round(Power), e))
                    {
                        shouldDestroy = true;
                        hitEnemy = true;
                    }
                    break;
            }
        }
    }
}
