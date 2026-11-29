using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Player(GameObjectId objectId, GameSystemControll? systemControll = null, bool restartOnRemove = false) : CharacterObject(objectId, 10)
    {
        private static readonly Vector2[] bulletPositions = [new(5f, 2f), new(-5f, 2f)];
        private float bulletTime = 0.0f;
        private float bulletHeat = 0.0f;

        public override float HitRadius => 5;

        public Vector2 Speed { get; set; } = new(100, 100);

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnUpdate(info, additions);
            var world = info.World;
            var input = info.Input;
            Position += input.Move * Speed * world.DeltaSeconds;
            Position = world.GetInsideWorldPosition(Position, new Vector2(HitRadius, HitRadius));

            if (input.Action1)
            {
                CreateBulletIDs(additions);
            }
            else
            {
                bulletHeat = Math.Max(0f, bulletHeat - 4 * world.DeltaSeconds);
            }

            /*
            if (input.Action2)
            {
                CreateStressTest(additions);
            }
            */

            info.Output?.Write(playerPosition: Position);
        }

        protected override void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            if (restartOnRemove)
            {
                systemControll?.SetNextScene(GameSystemControll.GameScene.StartMenu);
            }
        }

        private void CreateBulletIDs(List<GameObjectId> additions)
        {
            if ((LivingTimer.Time - bulletTime) < 0.1f)
            {
                return;
            }


            var bulletPower = Math.Max(1f, 4f - bulletHeat);

            for (int i = 0; i < bulletPositions.Length; i++)
            {
                Vector2 position = Position + bulletPositions[i];
                additions.Add(GameObjectId.New<PlayerBullet>(id =>
                {
                    return new(id, this, position, Math.Max(1, bulletPower));
                }));
            }

            bulletHeat = Math.Min(4f, bulletHeat + 1f);
            bulletTime = LivingTimer.Time;
        }

        private float stressTime = 0.0f;

        private void CreateStressTest(List<GameObjectId> additions)
        {
            if ((LivingTimer.Time - stressTime) < 1f)
            {
                return;
            }

            for (int i = 0; i < 100; i++)
            {
                var xr = (float)Random.Shared.NextDouble() - 0.5f;
                var yr = (float)Random.Shared.NextDouble() - 0.5f;
                var x = xr * 50;
                var y = 100 + yr * 50;

                additions.Add(GameObjectId.New<Enemy>(id =>
                {
                    return new(id) { Speed = 0.1f, Position = new Vector2(x, y) };
                }));
            }

            stressTime = LivingTimer.Time;
        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("PlayerBullet_A"), new DrawStyle(new DrawColor(Color.Red, 32)).GetSnapshot());
            writer.SetStyle(new("PlayerBullet_B"), new DrawStyle(new DrawColor(Color.Yellow, 10)).GetSnapshot());
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            writer.DrawShape(DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = HitRadius });
        }

        protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
        {
            switch (other)
            {
                case Enemy:
                    GetDamage(1);
                    break;
            }
        }
    }
}
