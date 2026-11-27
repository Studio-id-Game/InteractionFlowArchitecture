using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameSystemReactionCollisionGrid(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers) :
        GameSystemReactionCollisionGridBase(gameObjectStorage, profilers), IGameSystemReactionPort
    {
        readonly PerformanceProfiler? profiler_Objects = profilers.GetProfiler<GameMetrics.Objects>();

        public override ReactionEnd Init()
        {
            Console.WriteLine("Game Init");

            var result = GameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id))).WithoutValue
                .Then(() => GameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Enemy(id))).WithoutValue)
                .IfSuccess(() =>
                {
                    if (profiler_Objects is null) return;

                    using var count = profiler_Objects.CountMeasure();
                    count.Set(GameObjectStorage.GetCountSafe());
                });

            return GetEnd(result);
        }

        public override ReactionEnd Exit(GameSystemControll? systemControll)
        {
            Console.WriteLine("Game Exit");

            if (systemControll != null)
            {
                systemControll.NextStep = GameSystemControll.GameStep.ExitGame;
            }

            return GetEnd();
        }
    }
}
