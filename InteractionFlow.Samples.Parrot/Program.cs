using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using InteractionFlow.Samples.Parrot.Externals;
using InteractionFlow.Samples.Parrot.Interactions;
using InteractionFlow.Samples.Parrot.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Builders;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using Microsoft.Extensions.DependencyInjection;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot
{
    /// <summary>ParrotのデータとフローをConsoleの実装へ接続する起動部分です。</summary>
    internal static class Program
    {
        /// <summary>依存関係とCtrl+Cを接続してアプリを実行し、失敗時は終了コード1を返します。</summary>
        private static async Task<int> Main()
        {
            var builder = new ScopeBuilder();
            builder.Apply(ConsoleProfile.Default)
                .UseFunction<IMenuOperation, ConsoleParrotOperation>()
                .UseFunction<IConversationOperation, ConsoleParrotOperation>()
                .UseFunction<IMenuReaction, ConsoleParrotReaction>()
                .UseFunction<IConversationReaction, ConsoleParrotReaction>()
                .UseInteraction<SelectConversation>()
                .UseInteraction<BeginConversation>()
                .UseInteraction<ExchangeMessage>()
                .UseSystemFlow<ConversationFlow>()
                .UseSystemFlow<TimedConversationFlow>();

            using var scope = builder.BuildScope();
            using var application = scope.BuildSystemFlow<ParrotApplication, IFlowContext>();
            using var context = new FlowContext().With(new ParrotMenu(ConversationPresets.All));
            using var binding = scope.GetRequiredService<IConsoleCancellationBindingPort>().Bind(context);
            var end = await application.ExecuteAsync(context);
            return end.HasException ? 1 : 0;
        }
    }
}
