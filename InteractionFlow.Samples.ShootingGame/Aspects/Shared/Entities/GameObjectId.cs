using InteractionFlow.Core.ResultAPI.Entities;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public class GameObjectId : IEquatable<GameObjectId?>
    {
        public static GameObjectId New<T>(Func<GameObjectId, T> create)
            where T : GameObject
        {
            return new GameObjectId(typeof(T), Guid.NewGuid(), create);
        }

        private readonly record struct State(Type Type, Guid Guid);

        private readonly State state;

        private readonly Func<GameObjectId, GameObject> create;

        private bool isCreated;

        private GameObjectId(Type type, Guid guid, Func<GameObjectId, GameObject> create)
        {
            state = new State(type, guid);
            this.create = create;
        }

        public Type Type => state.Type;

        public Guid Guid => state.Guid;

        public Result<GameObject> CreateGameObject()
        {
            if (isCreated)
            {
                return new InvalidOperationException("Already created");
            }
            else
            {
                isCreated = true;
                return create(this);
            }
        }

        public override bool Equals(object? obj)
        {
            return Equals(obj as GameObjectId);
        }

        public bool Equals(GameObjectId? other)
        {
            return other is not null &&
                   state.Equals(other.state);
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(state);
        }

        public static bool operator ==(GameObjectId? left, GameObjectId? right)
        {
            if (ReferenceEquals(left, right)) return true;
            if (left is null || right is null) return false;
            return left.state.Equals(right.state);
        }

        public static bool operator !=(GameObjectId? left, GameObjectId? right)
        {
            return !(left == right);
        }
    }
}
