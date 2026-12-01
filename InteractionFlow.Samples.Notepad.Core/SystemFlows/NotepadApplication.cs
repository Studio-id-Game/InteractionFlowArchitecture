using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.Interactions;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.SystemFlows
{
    /// <summary>セッション開始、ノート操作の反復、切り替え、終了と解放を構成します。</summary>
    public sealed class NotepadApplication(StartSession start, SelectAction select, ListNotes list,
        EditNote edit, DeleteNote delete, EndSession close)
        : SystemFlow<IFlowContext>(start, select, list, edit, delete, close)
    {
        /// <summary>通常終了・失敗・例外のすべてで解放を試みます。本処理の失敗を後始末の失敗で置き換えません。</summary>
        protected override async Task<InteractionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            InteractionEnd? result = null;
            var failed = false;
            try { result = await RunAsync(context, state); }
            catch { failed = true; throw; }
            finally
            {
                try
                {
                    if (state.Session != null)
                    {
                        using var cleanup = new FlowContext(context, ContextInheritance.Values);
                        var closed = await close.ExecuteAsync(cleanup);
                        if (result != null && !result.HasException) result = closed;
                    }
                }
                catch when (failed || result?.HasException == true) { }
            }
            return result!;
        }

        private async Task<InteractionEnd> RunAsync(IFlowContext context, NotepadState state)
        {
            while (true)
            {
                var end = await start.ExecuteAsync(context);
                if (end.HasException || state.ExitRequested) return end;
                if (state.Session is null) continue;
                while (true)
                {
                    end = await select.ExecuteAsync(context);
                    if (end.HasException || state.ExitRequested) return end;
                    if (state.Action == NotepadAction.SwitchUser)
                    {
                        using var cleanup = new FlowContext(context, ContextInheritance.Values);
                        end = await close.ExecuteAsync(cleanup);
                        if (end.HasException) return end;
                        break;
                    }
                    end = state.Action switch
                    {
                        NotepadAction.List => await list.ExecuteAsync(context),
                        NotepadAction.Create or NotepadAction.Edit => await edit.ExecuteAsync(context),
                        NotepadAction.Delete => await delete.ExecuteAsync(context),
                        _ => end
                    };
                    if (end.HasException || state.ExitRequested) return end;
                }
            }
        }
    }
}
