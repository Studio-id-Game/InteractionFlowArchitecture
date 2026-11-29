using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameplayReaction(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers)
        : GameplayBaseReaction(gameObjectStorage, profilers), IGameplayReactionPort
    {
        protected override Result Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                for (int i = 0; i < gameObjectsCopy.Count; i++)
                {
                    var go_i = gameObjectsCopy[i];

                    if (go_i.State != GameObjectLifeTime.Living)
                        continue;

                    for (int j = i + 1; j < gameObjectsCopy.Count; j++)
                    {
                        var go_j = gameObjectsCopy[j];

                        if (go_j.State != GameObjectLifeTime.Living)
                            continue;

                        GameObject.Collision(collisionInfo, go_i, go_j);
                    }
                }

                return Result.Success;
            }
            catch (Exception e)
            {
                return e;
            }
        }
    }
}
