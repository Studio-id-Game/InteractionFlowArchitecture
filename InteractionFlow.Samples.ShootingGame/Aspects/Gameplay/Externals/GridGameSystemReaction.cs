using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GridGameSystemReaction(IGameObjectStorage gameObjectStorage) : Reaction(gameObjectStorage), IGameSystemReactionPort
    {
        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly List<GameObjectId> additions = [];
        private readonly CollisionGrid collisionGrid = new();

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            collisionGrid.Clear();
            additions.Clear();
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

        public ReactionEnd Update(GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo, PerformanceData performance)
        {
            TimeSpan objectUpdateTime = default;
            TimeSpan collisionTime = default;
            TimeSpan objectRegistrationTime = default;
            try
            {
                additions.Clear();
                gameObjectStorage.GetObjectsSafe(gameObjectsCopy);
                var result = (updateInfo, collisionInfo).AsResult()
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        var started = Stopwatch.GetTimestamp();
                        try
                        {
                            return UpdateObjects(updateInfo).WithValue(arg);
                        }
                        finally
                        {
                            objectUpdateTime = Stopwatch.GetElapsedTime(started);
                        }
                    })
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        var started = Stopwatch.GetTimestamp();
                        try
                        {
                            return UpdateCollision(collisionInfo).WithValue(arg);
                        }
                        finally
                        {
                            collisionTime = Stopwatch.GetElapsedTime(started);
                        }
                    })
                    .Then(_ =>
                    {
                        var started = Stopwatch.GetTimestamp();
                        try
                        {
                            return AddObjects();
                        }
                        finally
                        {
                            objectRegistrationTime = Stopwatch.GetElapsedTime(started);
                        }
                    });

                return GetEnd(result);
            }
            catch (Exception e)
            {
                return GetEnd(e);
            }
            finally
            {
                additions.Clear();
                performance.SetGameProcessingTimes(objectUpdateTime, collisionTime, objectRegistrationTime);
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
                        gameObject.Update(updateInfo, additions);
                    }

                    if (gameObject.IsCompletelyRemoved)
                    {
                        gameObjectStorage.RemoveAndDisposeSafe(gameObject.ObjectId);
                    }
                }

                return default;
            }
            catch (Exception e)
            {
                return e;
            }


        }

        private Result AddObjects()
        {
            foreach (var objectId in additions)
            {
                var result = gameObjectStorage.GetOrCreateSafe(objectId).WithoutValue;
                if (result.HasError(out _))
                    return result;
            }

            return Result.Success;
        }

        private Result UpdateCollision(GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                var useGrid = collisionGrid.Build(gameObjectsCopy, collisionInfo.World);
                Span<int> candidateCursors = stackalloc int[10];
                for (int i = 0; i < gameObjectsCopy.Count; i++)
                {
                    var go_i = gameObjectsCopy[i];

                    if (useGrid)
                    {
                        if (!collisionGrid.IsParticipating(i))
                            continue;
                        foreach (var j in collisionGrid.FindCandidates(i, candidateCursors))
                        {
                            GameObject.Collision(collisionInfo, go_i, gameObjectsCopy[j]);
                        }
                        continue;
                    }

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
