using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameSystemReaction(IGameObjectStorage gameObjectStorage) : Reaction(gameObjectStorage), IGameSystemReactionPort
    {
        private readonly List<GameObject> gameObjectsCopy = [];

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
        }


        public ReactionEnd Init()
        {
            Console.WriteLine("Game Init");
            return GetEnd();
        }

        public ReactionEnd GameExit()
        {
            Console.WriteLine("Game Exit");
            return GetEnd();
        }

        public ReactionEnd Update(GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                gameObjectStorage.GetObjects(gameObjectsCopy);
                var result = (updateInfo, collisionInfo).AsResult()
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        return UpdateObjects(updateInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        return UpdateCollision(collisionInfo);
                    });

                return GetEnd(result);
            }
            catch (Exception e)
            {
                return GetEnd(e);
            }


        }

        private Result UpdateObjects(GameObjectUpdateInfo updateInfo)
        {

            try
            {
                foreach (var gameObject in gameObjectsCopy)
                {
                    if (gameObject.State != GameObjectLifeTime.Removed)
                    {
                        gameObject.Update(updateInfo);
                    }

                    if (gameObject.State == GameObjectLifeTime.Removed &&
                        gameObject.DrawState.CurrentState == GameObjectLifeTime.Removed)
                    {
                        gameObjectStorage.RemoveAndDispose(gameObject.ObjectId);
                    }
                }

                return default;
            }
            catch (Exception e)
            {
                return e;
            }


        }

        private Result UpdateCollision(GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                for (int i = 0; i < gameObjectsCopy.Count; i++)
                {
                    var go_i = gameObjectsCopy[i];

                    if (go_i.State != GameObjectLifeTime.Living)
                        continue;

                    for (int j = i + 1; j < gameObjectStorage.Count; j++)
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
