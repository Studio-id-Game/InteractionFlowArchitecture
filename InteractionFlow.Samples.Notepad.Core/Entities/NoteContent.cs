using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>確定・保存候補として共有できる不変のタイトルと本文です。</summary>
    public sealed class NoteContent
    {
        /// <summary>タイトルの上限。UTF-16コード単位です。</summary>
        public const int MaxTitleLength = 200;
        /// <summary>本文の上限。UTF-16コード単位です。</summary>
        public const int MaxTextLength = 1_048_576;
        /// <summary>改行を含まないタイトルです。</summary>
        public string Title { get; }
        /// <summary>改行をLFに統一した本文です。</summary>
        public string Text { get; }
        /// <summary>内容の制約を検証し、改行を正規化します。</summary>
        public NoteContent(string title, string text)
        {
            if (title is null) throw new ArgumentNullException(nameof(title));
            if (text is null) throw new ArgumentNullException(nameof(text));
            if (title.Length > MaxTitleLength || title.IndexOfAny(['\r', '\n']) >= 0)
                throw new ArgumentException("タイトルは改行を含まない200文字以内です。", nameof(title));
            var normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
            if (normalized.Length > MaxTextLength) throw new ArgumentException("本文が上限を超えています。", nameof(text));
            Title = title;
            Text = normalized;
        }
    }
}
