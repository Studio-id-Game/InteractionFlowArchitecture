using System;
using System.Collections.Generic;
using System.Linq;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>対象の選択と、取消・終了を区別します。</summary>
    public sealed class NoteSelection
    {
        /// <summary>入力の意図です。</summary>
        public InputIntent Intent { get; }
        /// <summary>確定時の対象。それ以外はnullです。</summary>
        public NoteKey? Key { get; }
        /// <summary>確定時だけ対象を要求します。</summary>
        public NoteSelection(InputIntent intent, NoteKey? key = null)
        {
            if (!Enum.IsDefined(typeof(InputIntent), intent)) throw new ArgumentOutOfRangeException(nameof(intent));
            if ((intent == InputIntent.Submit) != (key != null)) throw new ArgumentException("確定時だけ対象が必要です。", nameof(key));
            Intent = intent;
            Key = key;
        }

        /// <summary>確定した対象が提示済み一覧に含まれることを検証します。取消・終了は対象を要求しません。</summary>
        public void EnsureListed(IReadOnlyList<NoteSummary> notes)
        {
            if (Key != null && !notes.Any(note => note.Key.Equals(Key)))
                throw new ArgumentException("一覧に含まれないノートが選択されました。");
        }
    }
}
