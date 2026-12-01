using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>対象の選択・確認・削除と結果の提示を組み合わせます。</summary>
    public sealed class DeleteNote(INoteStorage storage, INoteOperation operation, INoteReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, storage, operation, reaction)
    {
        /// <summary>選択と確認の双方が確定した場合だけ、Storageへ削除を依頼します。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            var session = state.RequireSession();
            var token = context.Cancellation.GetToken();
            var listed = await storage.ListAsync(session, token);
            var end = await reaction.ShowNotesAsync(listed, token);
            if (end.HasException || !listed.HasValue(out var notes) || notes.Length == 0) return end;
            var selected = await operation.ReadExistingNoteAsync(session, notes, token);
            if (selected.Intent != InputIntent.Submit)
                return await reaction.ApplyIntentAndShowResultAsync(state, selected.Intent, token);
            var key = selected.Key!;
            session.EnsureAccess(key);
            if (!notes.Any(note => note.Key.Equals(key))) throw new ArgumentException("一覧に含まれないノートが選択されました。");
            end = await reaction.ShowDeleteConfirmationAsync(key, token);
            if (end.HasException) return end;
            var confirmed = await operation.ReadDeleteConfirmationAsync(key, token);
            if (confirmed != InputIntent.Submit)
                return await reaction.ApplyIntentAndShowResultAsync(state, confirmed, token);
            token.ThrowIfCancellationRequested();
            var deleted = await storage.DeleteAsync(session, key, token);
            return await reaction.ShowDeleteResultAsync(key, deleted, token);
        }
    }
}
