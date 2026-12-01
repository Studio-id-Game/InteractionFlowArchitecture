using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>メニューの提示・入力・選択反映を組み合わせます。</summary>
    public sealed class SelectAction(IMenuOperation operation, IMenuReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        /// <summary>メニューでのキャンセルはアプリの終了要求にします。</summary>
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<NotepadState>().RequestExit();
            return Task.CompletedTask;
        }

        /// <summary>提示に成功した後だけ入力を取得し、選択をReactionへ渡します。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            var session = state.RequireSession();
            var token = context.Cancellation.GetToken();
            var end = await reaction.ShowMenuAsync(session, token);
            if (end.HasException) return end;
            var action = await operation.ReadActionAsync(session, token);
            return await reaction.ApplyActionAndShowResultAsync(state, action, token);
        }
    }
}
