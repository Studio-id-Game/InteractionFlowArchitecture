using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts
{
    public interface IGameObjectStorage : IStoragePort<GameObjectId, GameObject>
    {
        public int GetCountSafe();
        public Result<GameObject> GetOrCreateSafe(GameObjectId key);
        public Result RemoveAndDisposeSafe(GameObjectId key);
        public void GetObjectsSafe(List<GameObject> list);
    }
}
