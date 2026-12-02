using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using InteractionFlow.Samples.Notepad.Default.Entities;
using InteractionFlow.Standard.ConsoleSystem.ExternalPorts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>ログインと新規IDは行入力を使い、選択と編集をカーソル操作へ差し替えます。</summary>
    public sealed class CursorNotepadOperation(IConsoleLineInputPort input, IConsoleOutputPort output,
        IConsoleKeyInputPort keys, CursorConsoleFrame frame, CursorConsoleState state)
        : ConsoleNotepadOperation(input, output, keys, frame)
    {
        /// <summary>端末固有の状態を初期化します。</summary>
        public override void ForceResetMemoryState() => state.Reset();
        /// <summary>矢印キーで次の操作を選択します。EscとCtrl+Qはアプリ終了です。</summary>
        public override async ValueTask<NotepadAction> ReadActionAsync(NotepadSession session, CancellationToken token)
        {
            session.EnsureActive();
            state.Reset();
            var actions = new[] { NotepadAction.List, NotepadAction.Create, NotepadAction.Edit,
                NotepadAction.Delete, NotepadAction.SwitchUser, NotepadAction.Exit };
            var selected = await SelectAsync("Notepad — " + (session.User.IsPublic ? "Public" : session.User.Name),
                actions.Select(action => action.ToString()).ToArray(), token);
            return selected.Index is { } index ? actions[index] : NotepadAction.Exit;
        }
        /// <summary>保存済みノートを矢印キーで選択します。Escは取消、Ctrl+Qは終了です。</summary>
        public override async ValueTask<NoteSelection> ReadExistingNoteAsync(NotepadSession session,
            IReadOnlyList<NoteSummary> notes, CancellationToken token)
        {
            session.EnsureActive();
            var selected = await SelectAsync("Select a note", Labels(notes), token);
            state.Notes = Array.Empty<NoteSummary>();
            if (selected.Exit) return new(InputIntent.Exit);
            if (selected.Index is not { } index) return new(InputIntent.Cancel);
            session.EnsureAccess(notes[index].Key);
            return new(InputIntent.Submit, notes[index].Key);
        }
        /// <summary>一キーを意味上の変更とカーソル位置へ変換します。下書きと描画は更新しません。</summary>
        public override async ValueTask<NoteDraft.EditCommand> ReadEditCommandAsync(NoteDraft draft, CancellationToken token)
        {
            state.EnsureDraft(draft);
            var key = await ReadKeyAsync(token);
            return state.ReadKey(draft, key, frame.GetSize().Height - 3);
        }
        /// <summary>Noを初期値とする選択で削除を確認します。</summary>
        public override async ValueTask<InputIntent> ReadDeleteConfirmationAsync(NoteKey key, CancellationToken token)
        {
            var selected = await SelectAsync($"Delete '{key.Id}'?", ["No", "Yes"], token);
            return selected.Exit ? InputIntent.Exit : selected.Index == 1 ? InputIntent.Submit : InputIntent.Cancel;
        }
        /// <summary>一覧をスクロールして確認し、Enter・Escで閉じます。Ctrl+Qは終了です。</summary>
        public override async ValueTask<InputIntent> ReadListDismissalAsync(CancellationToken token)
        {
            var labels = Labels(state.Notes);
            var selected = await SelectAsync("Notes — Enter or Esc returns", labels.Length == 0 ? ["No notes available."] : labels, token);
            state.Notes = Array.Empty<NoteSummary>();
            return selected.Exit ? InputIntent.Exit : InputIntent.Submit;
        }
        private async ValueTask<(int? Index, bool Exit)> SelectAsync(string title, IReadOnlyList<string> labels, CancellationToken token)
        {
            if (labels.Count == 0) throw new ArgumentException("Selection requires at least one item.", nameof(labels));
            var index = 0;
            var top = 0;
            while (true)
            {
                var size = frame.GetSize();
                var visible = size.Height - 3;
                top = Math.Clamp(top, Math.Max(0, index - visible + 1), index);
                var rows = new List<string> { title };
                for (var offset = 0; offset < visible; offset++)
                {
                    var item = top + offset;
                    rows.Add(item < labels.Count ? (item == index ? "> " : "  ") + labels[item] : "");
                }
                rows.Add("Arrows/PgUp/PgDn Enter Esc Ctrl+Q");
                var drawn = await frame.DrawAsync(rows, size, new(0, 1 + index - top), token);
                drawn.Result.ThrowIfError();
                var key = await ReadKeyAsync(token);
                if (key.Key is ConsoleKey.Enter or ConsoleKey.Escape || IsExit(key))
                {
                    var cleared = await frame.ClearAsync(token);
                    cleared.Result.ThrowIfError();
                    return (key.Key == ConsoleKey.Enter ? index : null, IsExit(key));
                }
                index = key.Key switch
                {
                    ConsoleKey.UpArrow => Math.Max(0, index - 1),
                    ConsoleKey.DownArrow => Math.Min(labels.Count - 1, index + 1),
                    ConsoleKey.Home => 0,
                    ConsoleKey.End => labels.Count - 1,
                    ConsoleKey.PageUp => Math.Max(0, index - visible),
                    ConsoleKey.PageDown => Math.Min(labels.Count - 1, index + visible),
                    _ => index
                };
            }
        }
        private async ValueTask<ConsoleKeyInfo> ReadKeyAsync(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            using var context = new FlowContext();
            using var registration = token.Register(context.Cancellation.Cancel);
            return await keys.ReadKeyAsync(context);
        }
        private static bool IsExit(ConsoleKeyInfo key) => key.Key == ConsoleKey.Q && (key.Modifiers & ConsoleModifiers.Control) != 0;
        private static string[] Labels(IReadOnlyList<NoteSummary> notes) => notes.Select(note =>
            note.Key.Id + ": " + (note.Title.HasValue(out var title) ? title : "[Unreadable]")).ToArray();
    }
}
