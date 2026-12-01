using InteractionFlow.Core.ResultAPI.Entities;
using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>保存済みノートの一覧項目です。タイトルの読み込み失敗でもIDは選択できます。</summary>
    public sealed class NoteSummary(NoteKey key, Result<string> title)
    {
        /// <summary>対象の識別値です。</summary>
        public NoteKey Key { get; } = key ?? throw new ArgumentNullException(nameof(key));
        /// <summary>タイトルまたは読み込み失敗です。失敗を空タイトルとして扱いません。</summary>
        public Result<string> Title { get; } = title;
    }
}
