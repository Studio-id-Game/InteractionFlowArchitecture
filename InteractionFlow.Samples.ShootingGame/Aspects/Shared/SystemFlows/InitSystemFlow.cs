using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows
{
    internal sealed class InitSystemFlow(InitInteraction initObjectAndContext) : SystemFlow<FlowContext>(initObjectAndContext)
    {
        protected override Task<InteractionEnd> ExecuteCoreAsync(FlowContext context)
        {
            return initObjectAndContext.ExecuteAsync(context);
        }
    }
}
