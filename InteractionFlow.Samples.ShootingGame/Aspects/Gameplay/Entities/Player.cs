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

        public override float Radius => 5;

        public Vector2 Speed { get; set; } = new(100, 100);

        private float time = 0.0f;

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            base.OnUpdate(info, additions);
            var world = info.World;
            Position += info.Controll.Move * Speed * world.DeltaSeconds;
            Position = world.GetInsideWorldPosition(Position, new Vector2(Radius, Radius));
            time += info.World.DeltaSeconds;

            if (info.Controll.Action1)
            {
                CreateBulletIDs(additions);
            }
        }

        private float bulletTime = 0.0f;

        private void CreateBulletIDs(List<GameObjectId> additions)
        {
            if ((time - bulletTime) < 0.1f)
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

            bulletTime = time;

        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("PlayerBullet_A"), new DrawStyle(new DrawColor(Color.Red, 32)).GetSnapshot());
            writer.SetStyle(new("PlayerBullet_B"), new DrawStyle(new DrawColor(Color.Yellow, 10)).GetSnapshot());
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            writer.DrawShape(DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius });
        }

        protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
        {
            if (other is Enemy)
            {
                GetDamage(1);
            }
        }
    }
}
