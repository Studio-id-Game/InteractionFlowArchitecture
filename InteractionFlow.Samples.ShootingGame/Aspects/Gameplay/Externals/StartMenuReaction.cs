using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal sealed class StartMenuReaction(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers) :
        SystemRectionBase(gameObjectStorage, profilers), IStartMenuReactionPort
    {
        public override string SystemName => "StartMenu (No Collision)";

        public override Result CreateInitObjects(IGameObjectStorage gameObjectStorage, GameSystemControll? systemControll)
        {
            return Result.Success
                .Then(() => gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id, systemControll) { Transform = { Layer = 1 } })).WithoutValue)
                .Then(() => gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new TitleView(systemControll, id))).WithoutValue);
        }

        protected override Result Collision(List<GameObject> gameObjectsCopy, GameObjectCollisionInfo collisionInfo)
        {
            return Result.Success;
        }
    }
}
