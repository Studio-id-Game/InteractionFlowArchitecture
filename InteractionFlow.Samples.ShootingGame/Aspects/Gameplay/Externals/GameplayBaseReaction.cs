using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals
{
    internal abstract class GameplayBaseReaction(IGameObjectStorage gameObjectStorage, IPerformanceProfilerBag profilers, params IDependencyNode[] dependencies)
        : SystemRectionBase(gameObjectStorage, profilers, dependencies), IGameplayReactionPort
    {
        public override string SystemName => "Gameplay";

        public override Result CreateInitObjects(IGameObjectStorage gameObjectStorage, GameSystemControll? systemControll)
        {
            return Result.Success
                .Then(() => gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Player(id, systemControll, true) { Transform = { Layer = 1 } })).WithoutValue)
                .Then(() => gameObjectStorage.GetOrCreateSafe(GameObjectId.New(id => new Enemy(id))).WithoutValue);
        }
    }
}
