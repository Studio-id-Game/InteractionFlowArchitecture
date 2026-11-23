using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class PlayerBullet : CharacterObject
    {
        public PlayerBullet(GameObjectId objectId, Player player, Vector2 bulletPosition, int damage)
            : base(objectId)
        {
            Player = player;
            Damage = damage;
            Position = player.Position + bulletPosition;
        }

        public override float Radius => 4;

        public Player Player { get; }

        public int Damage { get; }

        private float time = 0;

        protected override void OnUpdate(GameObjectUpdateInfo state)
        {
            var view = state.World;
            var speed = new Vector2(0, 200);
            Position += speed * view.DeltaSeconds;
            time += state.World.DeltaSeconds;

            if (!view.IsInsideWorld(Position, new Vector2(Radius, Radius)))
            {
                State = GameObjectLifeTime.Remove;
            }
        }


        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            writer.DrawShape(
                new("PlayerBullet_A"),
                new DrawTransform(default, 1, time * 360 * 8),
                new() { ShapeMode = DrawMode.Rect, BlendMode = DrawMode.Alpha, RectSize = new Vector2(Radius * 0.2f, Radius * 1.8f) }
            );

            writer.DrawShape(
                new("PlayerBullet_A"),
                new DrawTransform(default, 1, -time * 360 * 8),
                new() { ShapeMode = DrawMode.Rect, BlendMode = DrawMode.Alpha, RectSize = new Vector2(Radius * 0.4f, Radius) }
            );

            writer.DrawShape(
                new("PlayerBullet_B"),
                DrawTransform.Default,
                new() { ShapeMode = DrawMode.Circle, BlendMode = DrawMode.Additive, CircleRadius = Radius }
            );
        }

        protected override void OnCollision(GameObjectCollisionInfo state, GameObject other)
        {
            if (other is Enemy)
            {
                State = GameObjectLifeTime.Remove;
            }
        }
    }
}
