using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Standard.ConsoleSystem.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>カーソル入力に対応する下書き更新と、スクロール可能な画面の描画を担当します。</summary>
    public sealed class CursorNotepadReaction(IConsoleOutputPort output, CursorConsoleFrame frame, CursorConsoleState state)
        : ConsoleNotepadReaction(output, frame)
    {
        /// <summary>端末固有の状態を初期化します。</summary>
        public override void ForceResetMemoryState() => state.Reset();
        /// <summary>前のユーザーの下書き・一覧への参照も解放して、終了を提示します。</summary>
        public override ValueTask<ReactionEnd> ShowSessionEndedAsync(CancellationToken token)
        {
            state.Reset();
            return base.ShowSessionEndedAsync(token);
        }
        /// <summary>一覧を端末の可視範囲へ提示し、後続の選択・一覧表示に必要な値を保持します。</summary>
        public override ValueTask<ReactionEnd> ShowNotesAsync(Result<NoteSummary[]> notes, CancellationToken token)
        {
            state.Notes = Array.Empty<NoteSummary>();
            if (!notes.HasValue(out var items)) return ShowFailureAsync(notes.Error!, token);
            state.Notes = items;
            var size = frame.GetSize();
            var rows = new List<string> { "# Notes" };
            for (var index = 0; index < size.Height - 3; index++)
                rows.Add(index < items.Length ? items[index].Key.Id + ": " +
                    (items[index].Title.HasValue(out var title) ? title : "[Unreadable]") : "");
            if (items.Length == 0) rows[1] = "No notes available.";
            rows.Add("Arrows scroll; Enter/Esc returns");
            return frame.DrawAsync(rows, size, new(0, size.Height - 2), token);
        }
        /// <summary>新しい下書きのカーソルを初期化して描画します。</summary>
        public override ValueTask<ReactionEnd> ShowDraftAsync(NoteDraft draft, CancellationToken token)
        {
            state.BeginDraft(draft);
            return RenderDraftAsync(draft, null, token);
        }
        /// <summary>内容の反映に成功した場合だけカーソルも進め、失敗時は元の位置から再入力できます。</summary>
        public override async ValueTask<ReactionEnd> ApplyEditCommandAndShowResultAsync(NoteDraft draft,
            NoteDraft.EditCommand command, CancellationToken token)
        {
            state.EnsureDraft(draft);
            token.ThrowIfCancellationRequested();
            if (command is CursorEditCommand edit)
            {
                try { draft.Apply(edit); }
                catch (ArgumentException error) { return await RenderDraftAsync(draft, "Invalid: " + error.Message, token); }
                state.Accept(edit);
                return await RenderDraftAsync(draft, null, token);
            }
            if (command is not (NoteDraft.Save or NoteDraft.Cancel or NoteDraft.Exit))
                throw new ArgumentException("Cursor reaction requires cursor edit input.", nameof(command));
            var cleared = await frame.ClearAsync(token);
            if (cleared.HasException) return cleared;
            draft.Apply(command);
            if (draft.Status != DraftStatus.SaveRequested) state.Reset();
            return await WriteAsync(draft.Status == DraftStatus.SaveRequested ? "Saving..." : "Draft discarded.", token);
        }
        /// <summary>保存失敗では同じカーソルと下書きを再表示し、成功時は編集画面を終了します。</summary>
        public override async ValueTask<ReactionEnd> ApplySaveResultAndShowResultAsync(NoteDraft draft, Result result, CancellationToken token)
        {
            state.EnsureDraft(draft);
            draft.CompleteSave(result.IsSuccess);
            if (!result.IsSuccess) return await RenderDraftAsync(draft, "Save failed: " + ErrorMessage(result), token);
            state.Reset();
            var cleared = await frame.ClearAsync(token);
            if (cleared.HasException) return cleared;
            return await WriteAsync("Saved: " + draft.Key.Id, token);
        }
        private ValueTask<ReactionEnd> RenderDraftAsync(NoteDraft draft, string? message, CancellationToken token)
        {
            var size = frame.GetSize();
            var visible = size.Height - 3;
            var columns = size.Width - 5;
            state.EnsureVisible(draft, visible, columns);
            var lines = CursorConsoleState.Lines(draft);
            var rows = new List<string> { "# Draft: " + draft.Key.Id };
            for (var offset = 0; offset < visible; offset++)
            {
                var row = state.Top + offset;
                rows.Add(row < lines.Count ? (row == 0 ? "T | " : "  | ") + ConsoleTextCells.Slice(lines[row], state.Left, columns) : "");
            }
            rows.Add(message ?? "F2/Ctrl+S save Esc cancel Ctrl+Q exit");
            var column = ConsoleTextCells.Width(lines[state.Row][..state.Column]) - state.Left;
            return frame.DrawAsync(rows, size, new ConsolePosition(4 + column, 1 + state.Row - state.Top), token);
        }
    }
}
