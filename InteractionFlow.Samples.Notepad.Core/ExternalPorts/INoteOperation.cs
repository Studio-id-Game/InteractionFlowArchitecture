using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>ノートの対象選択・編集・確認の入力を取得します。状態の反映はReactionへ委ねます。</summary>
    public interface INoteOperation : IOperationPort
    {
        /// <summary>検証済みの新規IDか、取消・終了を返します。不正な表記の案内と再入力は実装内で行います。</summary>
        ValueTask<NoteSelection> ReadNewNoteAsync(NotepadSession session, CancellationToken token);
        /// <summary>提示された一覧内の対象か、取消・終了を取得します。</summary>
        ValueTask<NoteSelection> ReadExistingNoteAsync(NotepadSession session, IReadOnlyList<NoteSummary> notes, CancellationToken token);
        /// <summary>下書きへ適用する意味上の編集操作を取得します。下書き自身は更新しません。</summary>
        ValueTask<NoteDraft.EditCommand> ReadEditCommandAsync(NoteDraft draft, CancellationToken token);
        /// <summary>削除確認を取得します。Submitだけが削除の許可です。</summary>
        ValueTask<InputIntent> ReadDeleteConfirmationAsync(NoteKey key, CancellationToken token);
        /// <summary>渡された一覧を確認し終えて閉じる意図を取得します。Exitはアプリ全体の終了です。</summary>
        ValueTask<InputIntent> ReadListDismissalAsync(IReadOnlyList<NoteSummary> notes, CancellationToken token);
    }
}
