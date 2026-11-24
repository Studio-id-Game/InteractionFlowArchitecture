using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Enemy : CharacterObject
    {
        const int MaxLife = 5;

        public override float Radius => 5;

        public float Speed { get; init; } = 50;

        public override float DamageReactionTime => 0.1f;


        public Enemy(GameObjectId objectId) : base(objectId, MaxLife)
        {
            Transform.WorldPosition = new Vector2(0, 170);
        }

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnUpdate(info, additions);
            var world = info.World;
            Position = Position with { Y = Position.Y - Speed * world.DeltaSeconds };

            if (!world.IsInsideWorld(Position, new Vector2(Radius, Radius)))
            {
                State = GameObjectLifeTime.Remove;
            }

        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("Enemy"), new DrawStyle(new DrawColor(Color.Orange)).GetSnapshot());
            writer.SetStyle(new("Enemy_Damage"), new DrawStyle(new DrawColor(Color.Yellow)).GetSnapshot());
            writer.SetStyle(new("Enemy_Destroy"), new DrawStyle(new DrawColor(Color.DarkRed)).GetSnapshot());
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            DrawStyleId styleId;

            if (IsWaitDestroyReaction || drawState.CurrentState == GameObjectLifeTime.Destroy)
            {
                styleId = new("Enemy_Destroy");
                writer.DrawShape(styleId, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius * DestroyReactionStep });
            }
            else if (IsWaitDamageReaction)
            {
                styleId = new("Enemy_Damage");
                writer.DrawShape(styleId, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius });
                if (IsWaitDamageReaction)
                {
                    writer.DrawShape(new("Enemy_Destroy"), DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius * DamageReactionStep * (MaxLife - Life) / MaxLife });
                }
            }
            else
            {
                styleId = new("Enemy");
                writer.DrawShape(styleId, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius });
            }

        }

        protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
        {
            switch (other)
            {
                case Player:
                    GetDamage(1);
                    break;

                case PlayerBullet playerBullet:
                    GetDamage(playerBullet.Damage);
                    break;
            }
        }
    }
}
