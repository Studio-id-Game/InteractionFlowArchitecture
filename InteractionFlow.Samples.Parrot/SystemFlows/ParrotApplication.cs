using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    internal sealed class ParrotApplication(SelectConversation select, ConversationFlow conversationFlow,
        TimedConversationFlow timedConversationFlow)
        : SystemFlow<IFlowContext>(select, conversationFlow, timedConversationFlow)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var menu = context.GetRequired<ParrotMenu>();
            while (true)
            {
                var end = await select.ExecuteAsync(context);
                if (end.HasException || menu.ExitRequested) return end;
                if (menu.SelectedPreset is not { } preset) continue;

                using var conversationContext = new FlowContext(context).With(new Conversation(preset));
                end = preset.TimeLimit.HasValue
                    ? await timedConversationFlow.ExecuteAsync(conversationContext)
                    : await conversationFlow.ExecuteAsync(conversationContext);
                if (end.HasException) return end;
            }
        }
    }
}
