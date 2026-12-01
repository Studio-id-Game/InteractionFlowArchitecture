using System;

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
    }
}
