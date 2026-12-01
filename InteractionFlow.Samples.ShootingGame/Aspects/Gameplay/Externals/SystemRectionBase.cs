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

        public virtual ReactionEnd Init(GameSystemControll systemControll)
        {
            systemControll.BeginScene();
            Console.WriteLine($"{SystemName} System Init");

            var result = CreateInitObjects(gameObjectStorage, systemControll);
            if (result.HasError(out _))
                return GetEnd(result);

            if (profiler_Objects is not null)
            {
                using var count = profiler_Objects.CountMeasure();
                count.Set(gameObjectStorage.GetCountSafe());
            }

            return GetEnd(result);
        }

        public virtual ReactionEnd Exit(GameSystemControll systemControll)
        {
            Console.WriteLine($"{SystemName} System Exit");

            // 終了開始時の対象を固定し、次の場面や常駐オブジェクトを終了更新へ巻き込まない。
            systemControll.BeginExit();
            gameObjectStorage.GetObjectsSafe(gameObjectsCopy);
            gameObjectsCopy.RemoveAll(static obj => obj is not SceneObejct);

            foreach (var item in gameObjectsCopy)
            {
                if (item is SceneObejct stageObejct)
                {
                    stageObejct.RemoveSelfFromScene();
                }
            }

            if (IsAllRemoved(gameObjectsCopy))
            {
                systemControll.CompleteExit();
            }

            return GetEnd();
        }

        protected virtual void PreUpdate(List<GameObject> gameObjectsCopy, GameSystemControll systemControll)
        {
        }

        protected virtual void PostUpdate(List<GameObject> gameObjectsCopy, GameSystemControll systemControll)
        {
        }

        protected virtual Result ObjectUpdate(List<GameObject> gameObjectsCopy, GameObjectUpdateInfo updateInfo)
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
                        var result = gameObjectStorage.RemoveAndDisposeSafe(gameObject.ObjectId);
                        if (result.HasError(out _))
                            return result;
                    }
                }

                return default;
            }
            catch (Exception e)
            {
                return e;
            }
        }

        protected virtual Result Registration(List<GameObjectId> additions)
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

        private static bool IsAllRemoved(List<GameObject> gameObjectsCopy)
        {
            return gameObjectsCopy.TrueForAll(static obj => obj.State == GameObjectLifeTime.Removed);
        }

        public ReactionEnd Update(GameSystemControll systemControll, GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo)
        {
            ReactionEnd? end = null;
            try
            {
                additions.Clear();

                if (systemControll.IsExiting)
                {
                    try
                    {
                        PreUpdate(gameObjectsCopy, systemControll);
                    }
                    catch (Exception e)
                    {
                        return end = GetEnd(e);
                    }

                    // 終了コールバックは実行するが、衝突判定と生成要求の登録は行わない。
                    return end = GetEnd(
                        (@this: this, updateInfo, systemControll).AsResult()
                        .Then(static arg =>
                        {
                            var @this = arg.@this;
                            using var measurement = @this.profiler_ObjectUpdate?.TimeMeasure() ?? default;
                            return @this.ObjectUpdate(@this.gameObjectsCopy, arg.updateInfo).WithValue(arg);
                        })
                        .IfSuccess(static arg =>
                        {
                            var @this = arg.@this;
                            if (IsAllRemoved(@this.gameObjectsCopy))
                            {
                                arg.systemControll.CompleteExit();
                            }
                        })
                        .WithoutValue
                    );
                }
                else
                {
                    gameObjectStorage.GetObjectsSafe(gameObjectsCopy);

                    try
                    {
                        PreUpdate(gameObjectsCopy, systemControll);
                    }
                    catch (Exception e)
                    {
                        return end = GetEnd(e);
                    }

                    return end = GetEnd(
                        (@this: this, updateInfo, collisionInfo).AsResult()
                        .Then(static arg =>
                        {
                            var @this = arg.@this;
                            using var measurement = @this.profiler_ObjectUpdate?.TimeMeasure() ?? default;
                            return @this.ObjectUpdate(@this.gameObjectsCopy, arg.updateInfo).WithValue(arg);
                        })
                        .Then(static arg =>
                        {
                            var @this = arg.@this;
                            using var measurement = @this.profiler_Collision?.TimeMeasure() ?? default;
                            return @this.Collision(@this.gameObjectsCopy, arg.collisionInfo).WithValue(arg);
                        })
                        .Then(static arg =>
                        {
                            var @this = arg.@this;
                            using var measurement = @this.profiler_Registration?.TimeMeasure() ?? default;
                            return @this.Registration(@this.additions);
                        })
                    );
                }
            }
            finally
            {
                try
                {
                    additions.Clear();
                    PostUpdate(gameObjectsCopy, systemControll);
                }
                catch when (end is null || end.HasException) { }
                finally
                {
                    if (systemControll.IsExitCompleted)
                    {
                        gameObjectsCopy.Clear();
                    }
                }
            }
        }

        public abstract string SystemName { get; }

        public abstract Result CreateInitObjects(IGameObjectStorage gameObjectStorage, GameSystemControll systemControll);

        protected abstract Result Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo);
    }
}
