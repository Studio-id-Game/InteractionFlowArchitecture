using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts
{
    public interface IGameInitReaction : IReactionPort
    {
        ReactionEnd Complete();
    }
}
