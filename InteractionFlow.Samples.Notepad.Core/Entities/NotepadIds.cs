using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>ユーザーとノートのIDに共通する表記規則です。</summary>
    public static class NotepadIds
    {
        /// <summary>前後の空白を除き、小文字に正規化した1〜64文字の英数字・ハイフン・アンダースコアを返します。</summary>
        public static string Normalize(string value)
        {
            if (value is null) throw new ArgumentNullException(nameof(value));
            var normalized = value.Trim().ToLowerInvariant();
            if (normalized.Length is < 1 or > 64) throw new ArgumentException("IDは1〜64文字です。", nameof(value));
            foreach (var c in normalized)
                if (!(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_'))
                    throw new ArgumentException("IDには英数字・ハイフン・アンダースコアを使用してください。", nameof(value));
            return normalized;
        }
    }
}
