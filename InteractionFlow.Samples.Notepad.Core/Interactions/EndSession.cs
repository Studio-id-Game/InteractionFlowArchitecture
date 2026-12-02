using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>Storageの保持値の解放とセッションの終了を試み、先行する失敗を優先して報告します。</summary>
    public sealed class EndSession(INoteStorage storage, ISessionReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, storage, reaction)
    {
        /// <summary>解放の一方が失敗しても他方を試みます。後始末にはキャンセル済みの入力トークンを使いません。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            Exception? failure = null;
            try
            {
                var cleared = storage.ClearAndDispose();
                if (cleared.HasError(out var error)) failure = error.InnerException ?? error;
            }
            catch (Exception error) { failure = error; }
            try { state.EndSession(); }
            catch (Exception error) { failure ??= error; }
            if (failure != null) return await ExceptionPort.HandleExceptionAsync(context, failure);
            return await reaction.ShowSessionEndedAsync(CancellationToken.None);
        }
    }
}
