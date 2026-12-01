using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.SystemFlows
{
    /// <summary>メニューと会話を反復し、会話ごとの状態の生成と寿命を管理します。</summary>
    internal sealed class ParrotApplication(SelectConversation select, ConversationFlow conversationFlow,
        TimedConversationFlow timedConversationFlow)
        : SystemFlow<IFlowContext>(select, conversationFlow, timedConversationFlow)
    {
        /// <summary>選択ごとに新しい会話を作り、時間制限の有無に応じたフローを実行します。終了要求または失敗でアプリを終えます。</summary>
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
