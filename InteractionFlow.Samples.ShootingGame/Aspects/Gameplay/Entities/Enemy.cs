using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class Enemy(GameObjectId objectId) : CharacterObject(objectId)
    {
        public override float Radius => 5;

        public float Speed { get; init; } = 10;

        protected override void OnUpdate(GameObjectUpdateInfo info)
        {
            var world = info.World;
            Position = Position with { Y = Position.Y - Speed * world.DeltaSeconds };

            if (!world.IsInsideWorld(Position, new Vector2(Radius, Radius)))
            {
                State = GameObjectLifeTime.Remove;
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
