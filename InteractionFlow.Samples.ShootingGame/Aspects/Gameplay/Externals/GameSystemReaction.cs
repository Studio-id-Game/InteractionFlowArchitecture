using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameSystemReaction(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers) : Reaction(gameObjectStorage, profilers), IGameSystemReactionPort
    {
        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly List<GameObjectId> additions = [];

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            additions.Clear();
        }


        public ReactionEnd Init()
        {
            Console.WriteLine("Game Init");
            var player = gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id))).WithoutValue;
            if (player.HasError(out _))
                return GetEnd(player);

            var enemy = gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Enemy(id))).WithoutValue;
            if (enemy.HasError(out _))
                return GetEnd(enemy);

            var objects = profilers.GetProfiler<GameMetrics.Objects>();
            if (objects is not null)
            {
                using var count = objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            return GetEnd();
        }

        public ReactionEnd Exit(GameSystemControll? systemControll)
        {
            Console.WriteLine("Game Exit");
            if (systemControll != null)
            {
                systemControll.NextStep = GameSystemControll.GameStep.ExitGame;
            }
            return GetEnd();
        }

        public ReactionEnd Update(GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo)
        {
            var updating = profilers.GetProfiler<GameMetrics.ObjectUpdate>();
            var collision = profilers.GetProfiler<GameMetrics.Collision>();
            var registration = profilers.GetProfiler<GameMetrics.Registration>();
            try
            {
                additions.Clear();
                gameObjectStorage.GetObjectsSafe(gameObjectsCopy);
                var result = (updateInfo, collisionInfo).AsResult()
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        using var measurement = updating?.TimeMeasure() ?? default;
                        return UpdateObjects(updateInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        (updateInfo, collisionInfo) = arg;
                        using var measurement = collision?.TimeMeasure() ?? default;
                        return UpdateCollision(collisionInfo).WithValue(arg);
                    })
                    .Then(_ =>
                    {
                        using var measurement = registration?.TimeMeasure() ?? default;
                        return AddObjects();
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
