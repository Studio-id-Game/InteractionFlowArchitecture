using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Parrot.Entities;
using InteractionFlow.Samples.Parrot.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.Interactions
{
    /// <summary>メニューの提示・選択の取得・選択の反映を組み立てます。</summary>
    internal sealed class SelectConversation(IMenuOperation operation, IMenuReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        /// <summary>メニューでのキャンセルをアプリの終了要求へ変換します。</summary>
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<ParrotMenu>().RequestExit();
            return Task.CompletedTask;
        }

        /// <summary>選択肢を提示して入力を取得し、Reactionへ選択の反映を依頼します。提示に失敗した場合は入力へ進みません。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var menu = context.GetRequired<ParrotMenu>();
            var token = context.Cancellation.GetToken();
            var end = await reaction.ShowMenuAsync(menu, token);
            if (end.HasException) return end;
            var choice = await operation.ReadMenuChoiceAsync(menu.Presets, token);
            return await reaction.ApplyMenuChoiceAndShowResultAsync(menu, choice, token);
        }
    }
}
