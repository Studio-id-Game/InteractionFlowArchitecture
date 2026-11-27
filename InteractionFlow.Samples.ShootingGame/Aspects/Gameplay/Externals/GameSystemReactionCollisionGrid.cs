using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Profiling.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class GameSystemReactionCollisionGrid(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers) :
        GameSystemReactionCollisionGridBase(gameObjectStorage, profilers), IGameSystemReactionPort
    {
        public override ReactionEnd Init()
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
