using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Core.ExternalPorts;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.Interactions
{
    /// <summary>作成・編集の対象を取得し、一回の下書きの入力・応答・保存を組み合わせます。</summary>
    public sealed class EditNote(INoteStorage storage, INoteOperation operation, INoteReaction reaction,
        IExceptionPort<Exception> exception, ICancellationPort cancellation)
        : Interaction(exception, cancellation, storage, operation, reaction)
    {
        /// <summary>新規作成と更新の成立条件を区別し、保存失敗時は同じ下書きの編集へ戻ります。</summary>
        protected override async ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var state = context.GetRequired<NotepadState>();
            var session = state.RequireSession();
            var token = context.Cancellation.GetToken();
            if (state.Action is not (NotepadAction.Create or NotepadAction.Edit))
                throw new InvalidOperationException("作成または編集を選択してください。");
            var isNew = state.Action == NotepadAction.Create;
            NoteSelection selection;
            ReactionEnd end;
            if (isNew)
            {
                end = await reaction.ShowNewNotePromptAsync(token);
                if (end.HasException) return end;
                selection = await operation.ReadNewNoteAsync(session, token);
            }
            else
            {
                var listed = await storage.ListAsync(session, token);
                end = await reaction.ShowNotesAsync(listed, token);
                if (end.HasException || !listed.HasValue(out var notes) || notes.Length == 0) return end;
                selection = await operation.ReadExistingNoteAsync(session, notes, token);
                if (selection.Key != null && !notes.Any(note => note.Key.Equals(selection.Key)))
                    throw new ArgumentException("一覧に含まれないノートが選択されました。");
            }
            if (selection.Intent != InputIntent.Submit)
                return await reaction.ApplyIntentAndShowResultAsync(state, selection.Intent, token);
            var key = selection.Key!;
            session.EnsureAccess(key);
            NoteContent? original = null;
            if (isNew)
            {
                var existing = await storage.ExistsAsync(session, key, token);
                if (!existing.HasValue(out var exists)) return await reaction.ShowFailureAsync(existing.Error!, token);
                if (exists) return await reaction.ShowFailureAsync(new InvalidOperationException("同じIDのノートが存在します。"), token);
            }
            else
            {
                var loaded = await storage.LoadAsync(session, key, token);
                if (!loaded.HasValue(out original)) return await reaction.ShowFailureAsync(loaded.Error!, token);
            }
            var draft = new NoteDraft(key, original);
            end = await reaction.ShowDraftAsync(draft, token);
            while (!end.HasException && draft.Status == DraftStatus.Editing)
            {
                var command = await operation.ReadEditCommandAsync(draft, token);
                end = await reaction.ApplyEditCommandAndShowResultAsync(draft, command, token);
                if (end.HasException) return end;
                if (draft.Status == DraftStatus.SaveRequested)
                {
                    token.ThrowIfCancellationRequested();
                    Result saved = isNew
                        ? await storage.CreateAsync(session, key, draft.Content, token)
                        : await storage.UpdateAsync(session, key, draft.Content, token);
                    // 保存が成立していれば、表示失敗や後続のキャンセルでも巻き戻さない。
                    end = await reaction.ApplySaveResultAndShowResultAsync(draft, saved, token);
                }
            }
            if (!end.HasException && draft.Status == DraftStatus.ExitRequested)
                return await reaction.ApplyIntentAndShowResultAsync(state, InputIntent.Exit, token);
            return end;
        }
    }
}
