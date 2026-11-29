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
    internal abstract class SystemRectionBase(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers, params IDependencyNode[] dependencies)
        : Reaction([gameObjectStorage, profilers, .. dependencies]), ISystemReactionPort
    {
        private readonly PerformanceProfiler? profiler_Objects = profilers.GetProfiler<GameMetrics.Objects>();
        private readonly PerformanceProfiler? profiler_ObjectUpdate = profilers.GetProfiler<GameMetrics.ObjectUpdate>();
        private readonly PerformanceProfiler? profiler_Collision = profilers.GetProfiler<GameMetrics.Collision>();
        private readonly PerformanceProfiler? profiler_Registration = profilers.GetProfiler<GameMetrics.Registration>();
        private readonly List<GameObject> gameObjectsCopy = [];
        private readonly List<GameObjectId> additions = [];

        public override void ForceResetMemoryState()
        {
            gameObjectsCopy.Clear();
            additions.Clear();
        }

        public virtual ReactionEnd Init(GameSystemControll? systemControll)
        {
            Console.WriteLine($"{SystemName} System Init");

            var result = CreateInitObjects(gameObjectStorage, systemControll);

            if (profiler_Objects is not null)
            {
                using var count = profiler_Objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            return GetEnd(result);
        }

        public virtual ReactionEnd Exit(GameSystemControll? systemControll)
        {
            Console.WriteLine($"{SystemName} System Exit");

            var objects = new List<GameObject>();
            gameObjectStorage.GetObjectsSafe(objects);

            foreach (var item in objects)
            {
                if (item is SceneObejct stageObejct)
                {
                    stageObejct.RemoveSelfFromScene();
                }
            }

            return GetEnd();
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

        protected virtual Result ObjectUpdate(GameObjectUpdateInfo updateInfo)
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

        protected virtual Result Registration()
        {
            foreach (var objectId in additions)
            {
                var result = gameObjectStorage.GetOrCreateSafe(objectId).WithoutValue;
                if (result.HasError(out _))
                    return result;
            }

            additions.Clear();
            return Result.Success;
        }

        public ReactionEnd Update(GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo)
        {
            try
            {
                PreUpdate();

                var result = (this, updateInfo, collisionInfo).AsResult()
                    .Then(arg =>
                    {
                        using var measurement = profiler_ObjectUpdate?.TimeMeasure() ?? default;
                        var (@this, updateInfo, collisionInfo) = arg;
                        return @this.ObjectUpdate(updateInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        using var measurement = profiler_Collision?.TimeMeasure() ?? default;
                        var (@this, updateInfo, collisionInfo) = arg;
                        return @this.Collision(@this.gameObjectsCopy, collisionInfo).WithValue(arg);
                    })
                    .Then(arg =>
                    {
                        using var measurement = profiler_Registration?.TimeMeasure() ?? default;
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

        public abstract string SystemName { get; }

        public abstract Result CreateInitObjects(IGameObjectStorage gameObjectStorage, GameSystemControll? systemControll);

        protected abstract Result Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo);
    }
}
