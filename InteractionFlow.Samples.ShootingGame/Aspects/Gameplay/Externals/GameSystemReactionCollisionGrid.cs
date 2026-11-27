using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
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
