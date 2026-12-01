using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>開始の案内、入力の取得、検証・反映と提示を組み合わせます。</summary>
    public sealed class StartSession(ISessionOperation operation, ISessionReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, operation, reaction)
    {
        /// <summary>開始入力中のキャンセルはアプリの終了要求にします。</summary>
        protected override Task OnCancellation(IFlowContext context)
        {
            context.GetRequired<NotepadState>().RequestExit();
            return Task.CompletedTask;
        }

        /// <summary>開始処理の成否にかかわらず取得した認証入力を解放します。先行する失敗を優先します。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            if (state.Session != null || state.ExitRequested) throw new InvalidOperationException("開始できない状態です。");
            var token = context.Cancellation.GetToken();
            var end = await reaction.ShowSessionPromptAsync(token);
            if (end.HasException) return end;
            var request = await operation.ReadSessionRequestAsync(token);
            var failed = false;
            try
            {
                end = await reaction.ApplySessionRequestAndShowResultAsync(state, request, token);
                return end;
            }
            catch { failed = true; throw; }
            finally
            {
                try { request.Dispose(); }
                catch when (failed || end.HasException) { }
            }
        }
    }
}
