using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    internal sealed class TimedConversationFlow(ConversationFlow conversationFlow)
        : SystemFlow<IFlowContext>(conversationFlow)
    {
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            var limit = conversation.Preset.TimeLimit
                ?? throw new InvalidOperationException("A timed conversation requires a time limit.");
            if (limit < TimeSpan.Zero || limit.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(ConversationPreset.TimeLimit));
            using var scheduler = context.Cancellation.GetScheduler();
            async Task<Result<InteractionEnd>> RunAsync() => await conversationFlow.ExecuteAsync(context);
            var result = await scheduler.TimeoutAsync(limit, RunAsync());
            return result.Resolve(static end => end, static error => throw error);
        }
    }
}
