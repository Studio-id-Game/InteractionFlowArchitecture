using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts
{
    internal interface ISystemReactionPort : IReactionPort
    {
        ReactionEnd Init(GameSystemControll systemControll);

        ReactionEnd Update(GameSystemControll systemControll, GameObjectUpdateInfo updateInfo, GameObjectCollisionInfo collisionInfo);

        ReactionEnd Exit(GameSystemControll systemControll);
    }
}
