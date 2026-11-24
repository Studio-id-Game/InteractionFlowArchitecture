using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System.Collections.Generic;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals
{
    public sealed class GameObjectStorage : Storage<GameObjectId, GameObject>, IGameObjectStorage
    {
        private readonly Lock gate = new();

        public int GetCountSafe()
        {
            lock (gate)
                return Count;
        }

        public Result<GameObject> GetOrCreateSafe(GameObjectId key)
        {
            lock (gate)
                return base.GetOrCreate(key);
        }

        public Result RemoveAndDisposeSafe(GameObjectId key)
        {
            lock (gate)
                return base.RemoveAndDispose(key);
        }

        public void GetObjectsSafe(List<GameObject> list)
        {
            lock (gate)
            {
                list.Clear();
                list.AddRange(MemoryValues);
            }
        }

        protected override Result CanRemoveValue(GameObjectId key, GameObject value)
        {
            return value.IsCompletelyRemoved ?
                Result.Success : new System.InvalidOperationException();
        }

        protected override Result<GameObject> CreateNewValue(GameObjectId key)
        {
            return key.CreateGameObject();
        }
    }
}
