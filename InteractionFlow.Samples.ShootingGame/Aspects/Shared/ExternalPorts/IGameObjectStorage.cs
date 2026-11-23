using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts
{
    public interface IGameObjectStorage : IStoragePort<GameObjectId, GameObject>
    {
        public void GetObjects(List<GameObject> list);
    }
}
