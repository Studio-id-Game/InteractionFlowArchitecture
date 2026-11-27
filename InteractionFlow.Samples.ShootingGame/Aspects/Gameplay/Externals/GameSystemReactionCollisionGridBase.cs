using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal abstract class GameSystemReactionCollisionGridBase(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers, params IDependencyNode[] dependencies)
        : Reaction([gameObjectStorage, profilers, .. dependencies]), IGameSystemReactionPort
    {
        protected IGameObjectStorage GameObjectStorage => gameObjectStorage;
        protected IPerformanceProfilerBag Profilers => profilers;

        private readonly PerformanceProfiler? profiler_ObjectUpdate = profilers.GetProfiler<GameMetrics.ObjectUpdate>();
        private readonly PerformanceProfiler? profiler_Collision = profilers.GetProfiler<GameMetrics.Collision>();
        private readonly PerformanceProfiler? profiler_Registration = profilers.GetProfiler<GameMetrics.Registration>();

        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly List<GameObjectId> additions = [];
        private readonly CollisionGrid collisionGrid = new();

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            collisionGrid.Clear();
            additions.Clear();
        }

        public abstract ReactionEnd Init();

        public abstract ReactionEnd Exit(GameSystemControll? systemControll);

        public ReactionEnd Update(GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                PreUpdate();

                var result = (this, updateInfo, collisionInfo).AsResult()
                    .Then(arg =>
                    {
                        var (@this, updateInfo, collisionInfo) = arg;
                        return @this.ObjectUpdate(updateInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        var (@this, updateInfo, collisionInfo) = arg;
                        return @this.Collision(collisionInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        var (@this, updateInfo, collisionInfo) = arg;
                        return @this.Registration();
                    });

                return GetEnd(result);
            }
            catch (Exception e)
            {
                return GetEnd(e);
            }
            finally
            {
                PostUpdate();
            }
        }

        protected virtual void PreUpdate()
        {
            additions.Clear();
            gameObjectStorage.GetObjectsSafe(gameObjectsCopy);
        }

        protected virtual void PostUpdate()
        {
            additions.Clear();
        }

        private Result ObjectUpdate(GameObjectUpdateInfo updateInfo)
        {
            using var measurement = profiler_ObjectUpdate?.TimeMeasure() ?? default;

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

        private Result Collision(GameObjectCollisionInfo collisionInfo)
        {
            using var measurement = profiler_Collision?.TimeMeasure() ?? default;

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

        private Result Registration()
        {
            using var measurement = profiler_Registration?.TimeMeasure() ?? default;

            foreach (var objectId in additions)
            {
                var result = gameObjectStorage.GetOrCreateSafe(objectId).WithoutValue;
                if (result.HasError(out _))
                    return result;
            }

            additions.Clear();
            return Result.Success;
        }
    }
}
