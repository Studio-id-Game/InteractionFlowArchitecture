using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal sealed class GameExit(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameSystemReactionPort gameSystemReaction) :
        Interaction(exceptionPort, cancellationPort, gameSystemReaction)
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            return gameSystemReaction.GameExit();
        }
    }
}
