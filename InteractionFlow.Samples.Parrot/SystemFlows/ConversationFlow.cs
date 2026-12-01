using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    internal sealed class ConversationFlow(BeginConversation begin, ExchangeMessage exchange)
        : SystemFlow<IFlowContext>(begin, exchange)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            var end = await begin.ExecuteAsync(context);
            if (end.HasException) return end;
            while (!conversation.IsFinished)
            {
                end = await exchange.ExecuteAsync(context);
                if (end.HasException) return end;
            }
            return end;
        }
    }
}
