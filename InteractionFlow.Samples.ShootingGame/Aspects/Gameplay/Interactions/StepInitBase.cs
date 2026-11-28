using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions
{
    internal abstract class StepInitBase(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        ISystemReactionPort reaction,
        params IDependencyNode[] dependencies) :
        Interaction(exceptionPort, cancellationPort, [reaction, .. dependencies])
    {
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var systemControll = context.TryGet<GameSystemControll>(out var _systemControll) ? _systemControll : null;
            return reaction.Init(systemControll);
        }
    }
}
