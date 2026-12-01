using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Interactions;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    /// <summary>挨拶から会話終了までの進行と、設定に応じた時間制限を管理します。</summary>
    internal sealed class ConversationFlow(BeginConversation begin, ExchangeMessage exchange)
        : SystemFlow<IFlowContext>(begin, exchange)
    {
        /// <summary>時間制限がある場合はキャンセルを予約し、会話の終了まで待機します。Schedulerの失敗は例外として伝播します。</summary>
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var conversation = context.GetRequired<Conversation>();
            if (conversation.Preset.TimeLimit is not { } limit)
                return await RunConversationAsync(context, conversation);

            if (limit < TimeSpan.Zero || limit.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(ConversationPreset.TimeLimit));
            using var scheduler = context.Cancellation.GetScheduler();
            async Task<Result<InteractionEnd>> RunAsync() => await RunConversationAsync(context, conversation);
            var result = await scheduler.TimeoutAsync(limit, RunAsync());
            return result.Resolve(static end => end, static error => throw error);
        }

        /// <summary>挨拶の後、会話が終了するまで入力と応答を反復します。失敗した場合は後続へ進みません。</summary>
        private async Task<InteractionEnd> RunConversationAsync(IFlowContext context, Conversation conversation)
        {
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
