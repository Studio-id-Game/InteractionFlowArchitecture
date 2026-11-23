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

        public override float Radius => 2;

        public Player Player { get; }

        public int Damage { get; }

        protected override void OnUpdate(GameObjectUpdateInfo state)
        {
            var view = state.World;
            var speed = new Vector2(0, 100);
            Position += speed * view.DeltaSeconds;

            if (!view.IsInsideWorld(Position, new Vector2(Radius, Radius)))
            {
                State = GameObjectLifeTime.Remove;
            }
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            writer.DrawShape(DrawStyleId.Default, DrawTransform.Default, new() { ShapeMode = DrawMode.Circle, CircleRadius = Radius });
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
