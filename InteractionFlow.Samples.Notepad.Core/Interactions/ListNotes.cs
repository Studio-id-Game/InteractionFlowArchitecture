using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>保存済み一覧の取得・提示と、一覧を閉じる入力を組み合わせます。</summary>
    public sealed class ListNotes(INoteStorage storage, INoteOperation operation, INoteReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, storage, operation, reaction)
    {
        /// <summary>取得失敗や提示失敗では閉じる入力へ進みません。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            var token = context.Cancellation.GetToken();
            var notes = await storage.ListAsync(state.RequireSession(), token);
            var end = await reaction.ShowNotesAsync(notes, token);
            if (end.HasException || !notes.HasValue(out var items)) return end;
            var intent = await operation.ReadListDismissalAsync(items, token);
            return await reaction.ApplyIntentAndShowResultAsync(state, intent, token);
        }
    }
}
