using System;
using System.Globalization;
using System.Text;

namespace InteractionFlow.Samples.Notepad.Default.Entities
{
    /// <summary>端末表示用の文字要素境界と概算セル幅を扱います。Coreの文字列の規則とは独立しています。</summary>
    public static class ConsoleTextCells
    {
        /// <summary>文字要素を分断しない、直前のUTF-16位置を返します。</summary>
        public static int Previous(string text, int offset)
        {
            var previous = 0;
            foreach (var boundary in StringInfo.ParseCombiningCharacters(text))
            {
                if (boundary >= offset) break;
                previous = boundary;
            }
            return previous;
        }
        /// <summary>文字要素を分断しない、次のUTF-16位置を返します。</summary>
        public static int Next(string text, int offset)
        {
            foreach (var boundary in StringInfo.ParseCombiningCharacters(text))
                if (boundary > offset) return boundary;
            return text.Length;
        }
        /// <summary>指定位置以降で最初の文字要素境界を返します。</summary>
        public static int AtOrAfter(string text, int offset)
        {
            foreach (var boundary in StringInfo.ParseCombiningCharacters(text))
                if (boundary >= offset) return boundary;
            return text.Length;
        }
        /// <summary>端末の概算セル数を取得します。CJKと絵文字は2セル、結合文字は文字要素単位です。</summary>
        public static int Width(string text)
        {
            var width = 0;
            var elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext()) width += ElementWidth(elements.GetTextElement());
            return width;
        }
        /// <summary>希望する表示列を超えないUTF-16位置を取得します。</summary>
        public static int OffsetAtColumn(string text, int column)
        {
            var cells = 0;
            var elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext())
            {
                var width = ElementWidth(elements.GetTextElement());
                if (cells + width > column) return elements.ElementIndex;
                cells += width;
            }
            return text.Length;
        }
        /// <summary>指定したセル範囲を取り出して空白で埋めます。途中の文字要素と制御文字は描画しません。</summary>
        public static string Slice(string text, int left, int width)
        {
            var result = new StringBuilder();
            var cells = 0;
            var used = 0;
            var elements = StringInfo.GetTextElementEnumerator(text);
            while (elements.MoveNext() && cells < left + width)
            {
                var element = elements.GetTextElement();
                var count = ElementWidth(element);
                var start = Math.Max(cells, left);
                var end = Math.Min(cells + count, left + width);
                if (end > start)
                {
                    var visible = end - start;
                    if (visible == count && !char.IsControl(element[0])) result.Append(element);
                    else result.Append(' ', visible);
                    used += visible;
                }
                cells += count;
            }
            result.Append(' ', Math.Max(0, width - used));
            return result.ToString();
        }
        private static int ElementWidth(string element)
        {
            if (element == "\t") return 4;
            var width = 1;
            foreach (var rune in element.EnumerateRunes())
            {
                var code = rune.Value;
                if (code is >= 0x1100 and <= 0x115f or >= 0x2e80 and <= 0xa4cf or >= 0xac00 and <= 0xd7a3
                    or >= 0xf900 and <= 0xfaff or >= 0xfe10 and <= 0xfe6f or >= 0xff01 and <= 0xff60
                    or >= 0xffe0 and <= 0xffe6 or >= 0x1f000 and <= 0x1faff or >= 0x20000 and <= 0x3fffd
                    or 0xfe0f or 0x20e3) width = 2;
            }
            return width;
        }
    }
}
