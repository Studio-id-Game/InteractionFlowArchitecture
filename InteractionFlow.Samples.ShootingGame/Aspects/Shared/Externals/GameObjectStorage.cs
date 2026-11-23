using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals
{
    public sealed class GameObjectStorage : Storage<GameObjectId, GameObject>, IGameObjectStorage
    {
        public void GetObjects(List<GameObject> list)
        {
            list.Clear();
            list.AddRange(MemoryValues);
        }

        protected override Result CanRemoveValue(GameObjectId key, GameObject value)
        {
            return value.State == GameObjectLifeTime.Removed && value.DrawState.CurrentState == GameObjectLifeTime.Removed ?
                Result.Success : new System.InvalidOperationException();
        }

        protected override Result<GameObject> CreateNewValue(GameObjectId key)
        {
            return key.CreateGameObject();
        }
    }
}
