using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Default.Externals
{
    /// <summary>カーソル版の初期提示と入力中の再描画で共通する選択画面です。</summary>
    internal static class CursorConsoleSelection
    {
        public const string NotesTitle = "# Notes";

        /// <summary>読み込み不能な項目と空一覧を含め、ノートの表示ラベルを作ります。</summary>
        public static string[] NoteLabels(IReadOnlyList<NoteSummary> notes)
            => notes.Count == 0 ? ["No notes available."] : notes.Select(note =>
                note.Key.Id + ": " + (note.Title.HasValue(out var title) ? title : "[Unreadable]")).ToArray();

        /// <summary>表示範囲と選択位置を指定して描画します。入力や選択状態の保持は行いません。</summary>
        public static ValueTask<ReactionEnd> DrawAsync(CursorConsoleFrame frame, string title,
            IReadOnlyList<string> labels, int index, int top, (int Width, int Height) size, CancellationToken token)
        {
            var visible = size.Height - 3;
            var rows = new List<string> { title };
            for (var offset = 0; offset < visible; offset++)
            {
                var item = top + offset;
                rows.Add(item < labels.Count ? (item == index ? "> " : "  ") + labels[item] : "");
            }
            rows.Add("Arrows/PgUp/PgDn Enter Esc Ctrl+Q");
            return frame.DrawAsync(rows, size, new(0, 1 + index - top), token);
        }
    }
}
