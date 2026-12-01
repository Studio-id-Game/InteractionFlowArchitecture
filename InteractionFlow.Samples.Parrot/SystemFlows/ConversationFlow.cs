using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    /// <summary>挨拶から会話終了までの共通の進行を担います。</summary>
    internal sealed class ConversationFlow(BeginConversation begin, ExchangeMessage exchange)
        : SystemFlow<IFlowContext>(begin, exchange)
    {
        /// <summary>挨拶の後、会話が終了するまで入力と応答を反復します。失敗した場合は後続へ進みません。</summary>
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
