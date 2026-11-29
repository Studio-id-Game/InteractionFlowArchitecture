using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Enemy : CharacterObject
    {
        bool createdNew = false;

        public override float HitRadius => 5;

        public float Speed { get; init; } = 50;

        protected override bool ShouldRemove => base.ShouldRemove || Position.Y < -50;

        public Enemy(GameObjectId objectId) : base(objectId, 20)
        {
            var x = ((float)Random.Shared.NextDouble() - 0.5f) * 100f;
            Transform.WorldPosition = new Vector2(x, 220);
            DestroyingTimer.MaxTime = 1f;
        }

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnUpdate(info, additions);
            var world = info.World;
            Position = Position with { Y = Position.Y - Speed * world.DeltaSeconds };
        }


        protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            if (!createdNew)
            {
                additions.Add(GameObjectId.New(id => new Enemy(id)));
                createdNew = true;
            }
        }

        protected override void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            if (!createdNew && !base.ShouldRemove)
            {
                additions.Add(GameObjectId.New(id => new Enemy(id)));
                createdNew = true;
            }
        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("Enemy"), new DrawStyle(new DrawColor(Color.Orange)).GetSnapshot());
            writer.SetStyle(new("Enemy_Damage"), new DrawStyle(new DrawColor(Color.Yellow)).GetSnapshot());
            writer.SetStyle(new("Enemy_Destroy"), new DrawStyle(new DrawColor(Color.DarkRed)).GetSnapshot());
            writer.SetStyle(new("Enemy_Text"), new DrawStyle(new DrawColor(Color.IndianRed)).GetSnapshot());
            writer.SetStyle(new("Enemy_Text2"), new DrawStyle(new DrawColor(Color.Yellow, 128)).GetSnapshot());
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            DrawStyleId styleId;

            if (DestroyingTimer.IsRunning || drawState.CurrentState == GameObjectLifeTime.Destroy)
            {
                styleId = new("Enemy_Destroy");
                var t = 3 * (float)Math.Pow(1f - DestroyingTimer.Step, 4);
                writer.DrawShape(styleId, DrawTransform.Default, new()
                {
                    ShapeMode = DrawMode.Circle,
                    BlendMode = DrawMode.Additive,
                    CircleRadius = (float)(HitRadius * t)
                });

                var text_t = Math.Clamp(1f - DestroyingTimer.Step, 0, 1);
                var text_y = (1 - text_t * text_t) * 10;
                writer.DrawText(
                    new("Enemy"),
                    DrawTransform.Default,
                    new() { Mode = DrawMode.Text, Position = new(0, text_y), Size = new Vector2(1, 1) },
                    new("100pt", 5)
                );

                writer.DrawText(
                    new("Enemy_Text2"),
                    DrawTransform.Default,
                    new() { Mode = DrawMode.Text, Position = new(0.5f, 0.5f + text_y), Size = new Vector2(1, 1) },
                    new("100pt", 5)
                );
            }
            else if (DamagingTimer.IsStarted)
            {
                styleId = new("Enemy_Damage");
                writer.DrawShape(styleId, DrawTransform.Default, new()
                {
                    ShapeMode = DrawMode.Circle,
                    CircleRadius = HitRadius
                });

                var t = (1f - DamagingTimer.Step) * (1f - LifeStep);
                writer.DrawShape(new("Enemy_Destroy"), DrawTransform.Default, new()
                {
                    ShapeMode = DrawMode.Circle,
                    CircleRadius = HitRadius * t
                });
            }
            else
            {
                styleId = new("Enemy");
                writer.DrawShape(styleId, DrawTransform.Default, new()
                {
                    ShapeMode = DrawMode.Circle,
                    CircleRadius = HitRadius
                });

                writer.DrawText(
                    new("Enemy_Text"),
                    DrawTransform.Default,
                    new() { Mode = DrawMode.Text, Position = new(0, 5f), Size = new Vector2(1, 1f), PositionMode = DrawMode.CenterBottom },
                    new("Enemy", 5)
                );
            }



        }

        protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
        {
            switch (other)
            {
                case Player:
                    GetDamage(1);
                    break;
            }
        }
    }
}
