using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Drawing;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Player(GameObjectId objectId) : CharacterObject(objectId)
    {
        private readonly Vector2[] bulletPositions = [new(5f, 2f), new(-5f, 2f)];

        private Vector2 moveValue = Vector2.Zero;

        public override float Radius => 5;

        public Vector2 Speed { get; set; } = new(100, 100);

        protected override void OnUpdate(GameObjectUpdateInfo info)
        {
            var world = info.World;
            Position += moveValue * Speed * world.DeltaSeconds;
            Position = world.GetInsideWorldPosition(Position, new Vector2(Radius, Radius));
            moveValue = Vector2.Zero;
        }

        public void Move(Vector2 move)
        {
            moveValue = move;
        }

        public GameObjectId[] CreateBulletIDs()
        {
            GameObjectId[] bullets = new GameObjectId[bulletPositions.Length];

            for (int i = 0; i < bulletPositions.Length; i++)
            {
                Vector2 pos = bulletPositions[i];
                bullets[i] = GameObjectId.New<PlayerBullet>(id =>
                {
                    return new(id, this, pos, 1);
                });
            }

            return bullets;
        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("PlayerBullet"), new DrawStyle(new DrawColor(Color.OrangeRed)).GetSnapshot());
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
