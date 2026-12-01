using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>ノートの提示と、編集入力に対応する下書きの状態変化を担当します。返却後に表示や更新を残しません。</summary>
    public interface INoteReaction : IReactionPort
    {
        /// <summary>保存済みノートの一覧、または取得失敗を提示します。</summary>
        ValueTask<ReactionEnd> ShowNotesAsync(Result<NoteSummary[]> notes, CancellationToken token);
        /// <summary>新規IDの入力案内を提示します。</summary>
        ValueTask<ReactionEnd> ShowNewNotePromptAsync(CancellationToken token);
        /// <summary>下書きの初期状態を提示します。</summary>
        ValueTask<ReactionEnd> ShowDraftAsync(NoteDraft draft, CancellationToken token);
        /// <summary>Applyで編集入力を下書きへ反映して提示します。内容の検証エラーは変更せず案内し、入力へ戻せます。</summary>
        ValueTask<ReactionEnd> ApplyEditCommandAndShowResultAsync(NoteDraft draft, NoteDraft.EditCommand command, CancellationToken token);
        /// <summary>CompleteSaveで保存結果を下書きへ反映し、結果を提示します。失敗時は内容を維持して編集へ戻ります。</summary>
        ValueTask<ReactionEnd> ApplySaveResultAndShowResultAsync(NoteDraft draft, Result result, CancellationToken token);
        /// <summary>削除対象と確認事項を提示します。</summary>
        ValueTask<ReactionEnd> ShowDeleteConfirmationAsync(NoteKey key, CancellationToken token);
        /// <summary>削除が完了した結果、または失敗を提示します。</summary>
        ValueTask<ReactionEnd> ShowDeleteResultAsync(NoteKey key, Result result, CancellationToken token);
        /// <summary>読み込みなど、契約上の失敗を提示します。案内が成功すれば通常の進行へ戻れます。</summary>
        ValueTask<ReactionEnd> ShowFailureAsync(Result failure, CancellationToken token);
        /// <summary>取消・閉じる・終了の意図を反映して提示します。ExitだけがRequestExitを呼びます。</summary>
        ValueTask<ReactionEnd> ApplyIntentAndShowResultAsync(NotepadState state, InputIntent intent, CancellationToken token);
    }
}
