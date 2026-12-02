using InteractionFlow.Samples.Notepad.Core.Entities;
using System;
using System.Collections.Generic;
using System.Linq;

namespace InteractionFlow.Samples.Notepad.Default.Entities
{
    /// <summary>カーソル版の入力・応答が共有する端末固有の状態です。Contextや保存データには登録しません。</summary>
    public sealed class CursorConsoleState
    {
        private NoteDraft? draft;
        private char? highSurrogate;
        private int preferredColumn;
        /// <summary>タイトルを0とする現在行です。</summary>
        public int Row { get; private set; }
        /// <summary>文字要素境界上のUTF-16位置です。</summary>
        public int Column { get; private set; }
        /// <summary>表示する先頭の論理行です。</summary>
        public int Top { get; private set; }
        /// <summary>表示する先頭の概算セル列です。</summary>
        public int Left { get; private set; }
        /// <summary>直前に提示した一覧です。一覧を閉じる入力の描画に使います。</summary>
        public IReadOnlyList<NoteSummary> Notes { get; set; } = Array.Empty<NoteSummary>();
        /// <summary>新しい下書きのカーソルを初期化します。</summary>
        public void BeginDraft(NoteDraft value)
        {
            Reset();
            draft = value;
        }
        /// <summary>入力と応答が同じ下書きを扱っていることを検証します。</summary>
        public void EnsureDraft(NoteDraft value)
        {
            if (!ReferenceEquals(draft, value)) throw new InvalidOperationException("Cursor input and reaction must share the same editor state.");
        }
        /// <summary>内容への反映成功後にだけ、カーソルの移動を反映します。</summary>
        public void Accept(CursorEditCommand command)
        {
            Row = command.Row;
            Column = command.Column;
            preferredColumn = command.PreferredColumn;
        }
        /// <summary>カーソルを可視範囲へ収めます。</summary>
        public void EnsureVisible(NoteDraft value, int rows, int columns)
        {
            EnsureDraft(value);
            if (Row < Top) Top = Row;
            if (Row >= Top + rows) Top = Row - rows + 1;
            var line = Lines(value)[Row];
            var cells = ConsoleTextCells.Width(line[..Column]);
            if (cells < Left) Left = cells;
            if (cells >= Left + columns) Left = cells - columns + 1;
        }
        /// <summary>キーを内容変更と移動先へ変換します。下書きと現在のカーソルはまだ変更しません。</summary>
        public NoteDraft.EditCommand ReadKey(NoteDraft value, ConsoleKeyInfo key, int pageRows)
        {
            EnsureDraft(value);
            var control = (key.Modifiers & ConsoleModifiers.Control) != 0;
            if (key.Key == ConsoleKey.F2 || (control && key.Key == ConsoleKey.S)) return new NoteDraft.Save();
            if (key.Key == ConsoleKey.Escape) return new NoteDraft.Cancel();
            if (control && key.Key == ConsoleKey.Q) return new NoteDraft.Exit();
            var lines = Lines(value);
            var row = Row;
            var column = Column;
            var preferred = preferredColumn;
            var changed = false;
            var vertical = false;
            switch (key.Key)
            {
                case ConsoleKey.LeftArrow:
                    if (column > 0) column = ConsoleTextCells.Previous(lines[row], column);
                    else if (row > 0) { row--; column = lines[row].Length; }
                    break;
                case ConsoleKey.RightArrow:
                    if (column < lines[row].Length) column = ConsoleTextCells.Next(lines[row], column);
                    else if (row < lines.Count - 1) { row++; column = 0; }
                    break;
                case ConsoleKey.Home: if (control) row = 0; column = 0; break;
                case ConsoleKey.End: if (control) row = lines.Count - 1; column = lines[row].Length; break;
                case ConsoleKey.UpArrow: Move(-1); break;
                case ConsoleKey.DownArrow: Move(1); break;
                case ConsoleKey.PageUp: Move(-pageRows); break;
                case ConsoleKey.PageDown: Move(pageRows); break;
                case ConsoleKey.Enter:
                    if (row == 0) { row = 1; column = 0; }
                    else
                    {
                        var tail = lines[row][column..];
                        lines[row] = lines[row][..column];
                        lines.Insert(++row, tail);
                        column = 0;
                        changed = true;
                    }
                    break;
                case ConsoleKey.Backspace:
                    if (column > 0)
                    {
                        var previous = ConsoleTextCells.Previous(lines[row], column);
                        lines[row] = lines[row].Remove(previous, column - previous);
                        column = previous;
                        changed = true;
                    }
                    else if (row > 1)
                    {
                        column = lines[row - 1].Length;
                        lines[row - 1] += lines[row];
                        lines.RemoveAt(row--);
                        column = ConsoleTextCells.AtOrAfter(lines[row], column);
                        changed = true;
                    }
                    break;
                case ConsoleKey.Delete:
                    if (column < lines[row].Length)
                    {
                        lines[row] = lines[row].Remove(column, ConsoleTextCells.Next(lines[row], column) - column);
                        changed = true;
                    }
                    else if (row > 0 && row < lines.Count - 1)
                    {
                        lines[row] += lines[row + 1];
                        lines.RemoveAt(row + 1);
                        column = ConsoleTextCells.AtOrAfter(lines[row], column);
                        changed = true;
                    }
                    break;
                default:
                    string? inserted = key.Key == ConsoleKey.Tab ? "    " : null;
                    if (!control && !char.IsControl(key.KeyChar) && key.KeyChar != '\0')
                    {
                        if (char.IsHighSurrogate(key.KeyChar)) highSurrogate = key.KeyChar;
                        else if (char.IsLowSurrogate(key.KeyChar))
                        {
                            if (highSurrogate is { } high) inserted = new string([high, key.KeyChar]);
                            highSurrogate = null;
                        }
                        else { highSurrogate = null; inserted = key.KeyChar.ToString(); }
                    }
                    if (inserted != null)
                    {
                        lines[row] = lines[row].Insert(column, inserted);
                        column = ConsoleTextCells.AtOrAfter(lines[row], column + inserted.Length);
                        changed = true;
                    }
                    break;
            }
            if (changed) column = ConsoleTextCells.AtOrAfter(lines[row], column);
            if (!char.IsSurrogate(key.KeyChar)) highSurrogate = null;
            if (!vertical) preferred = ConsoleTextCells.Width(lines[row][..column]);
            NoteDraft.EditCommand? change = changed
                ? Row == 0 ? new NoteDraft.SetTitle(lines[0]) : new NoteDraft.SetText(string.Join("\n", lines.Skip(1)))
                : null;
            return new CursorEditCommand(change, row, column, preferred);

            void Move(int delta)
            {
                row = Math.Clamp(row + delta, 0, lines.Count - 1);
                column = ConsoleTextCells.OffsetAtColumn(lines[row], preferred);
                vertical = true;
            }
        }
        /// <summary>下書きと一覧への参照、カーソル状態を解放します。</summary>
        public void Reset()
        {
            draft = null;
            highSurrogate = null;
            Row = Column = Top = Left = preferredColumn = 0;
            Notes = Array.Empty<NoteSummary>();
        }
        /// <summary>タイトルと本文を描画用の論理行へ展開します。</summary>
        public static List<string> Lines(NoteDraft value) => [value.Content.Title, .. value.Content.Text.Split('\n')];
    }
}
