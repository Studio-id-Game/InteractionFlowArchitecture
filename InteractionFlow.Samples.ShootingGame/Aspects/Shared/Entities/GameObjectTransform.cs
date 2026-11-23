using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public class GameObjectTransform
    {
        public required GameObjectId ObjectId { get; init; }
        public sbyte Layer { get; set; }
        public Vector2 WorldPosition { get; set; }
        public Vector2 ObjectScale { get; set; } = Vector2.One;
        public float ObjectAngleDegree { get; set; }

        public readonly record struct Snapshot(GameObjectId ObjectID, sbyte LayerId, Vector2 WorldPosition, Vector2 ObjectScale, float ObjectAngleDegree);

        public Snapshot GetSnapshot() => new(ObjectId, Layer, WorldPosition, ObjectScale, ObjectAngleDegree);
    }
}
