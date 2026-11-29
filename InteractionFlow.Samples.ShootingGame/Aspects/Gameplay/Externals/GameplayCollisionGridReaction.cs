using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameplayCollisionGridReaction(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers)
        : GameplayBaseReaction(gameObjectStorage, profilers), IGameplayReactionPort
    {
        public override string SystemName => $"{base.SystemName} (CollisionGrid)";

        private readonly CollisionGrid collisionGrid = new();

        public override void ForceResetMemoryState()
        {
            base.ForceResetMemoryState();
            collisionGrid.Clear();
        }

        protected override Result Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                collisionGrid.Collision(gameObjectsCopy, collisionInfo);
                return Result.Success;
            }
            catch (Exception e)
            {
                return e;
            }
        }
    }
}
