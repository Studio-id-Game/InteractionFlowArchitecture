using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using System.Drawing;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Player(GameObjectId objectId) : CharacterObject(objectId, 10)
    {
        private readonly Vector2[] bulletPositions = [new(5f, 2f), new(-5f, 2f)];

        public override float HitRadius => 5;

        public Vector2 Speed { get; set; } = new(100, 100);

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnUpdate(info, additions);
            var world = info.World;
            Position += info.Controll.Move * Speed * world.DeltaSeconds;
            Position = world.GetInsideWorldPosition(Position, new Vector2(HitRadius, HitRadius));

            if (info.Controll.Action1)
            {
                CreateBulletIDs(additions);
            }
        }

        private float bulletTime = 0.0f;

        private void CreateBulletIDs(List<GameObjectId> additions)
        {
            if ((LivingTimer.Time - bulletTime) < 0.1f)
            {
                return;
            }

            for (int i = 0; i < bulletPositions.Length; i++)
            {
                Vector2 position = Position + bulletPositions[i];
                additions.Add(GameObjectId.New<PlayerBullet>(id =>
                {
                    return new(id, this, position, 1);
                }));
            }

            bulletTime = LivingTimer.Time;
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
