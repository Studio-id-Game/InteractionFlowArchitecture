using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>保存成功まで確定内容を変更しない、一回の編集候補です。</summary>
    public sealed class NoteDraft(NoteKey key, NoteContent? original = null)
    {
        /// <summary>保存先の識別値です。</summary>
        public NoteKey Key { get; } = key ?? throw new ArgumentNullException(nameof(key));
        /// <summary>新規作成かどうかを取得します。</summary>
        public bool IsNew { get; } = original is null;
        /// <summary>現在の保存候補です。</summary>
        public NoteContent Content { get; private set; } = original ?? new NoteContent("", "");
        /// <summary>編集の進行状態です。</summary>
        public DraftStatus Status { get; private set; }
        /// <summary>編集可能な間だけ、入力の意味を下書きへ適用します。</summary>
        public void Apply(EditCommand command)
        {
            if (command is null) throw new ArgumentNullException(nameof(command));
            if (Status != DraftStatus.Editing) throw new InvalidOperationException("下書きは入力を受け付けていません。");
            command.Apply(this);
        }
        /// <summary>保存成功で編集を終え、失敗では内容を維持して編集へ戻ります。</summary>
        public void CompleteSave(bool succeeded)
        {
            if (Status != DraftStatus.SaveRequested) throw new InvalidOperationException("保存要求がありません。");
            Status = succeeded ? DraftStatus.Saved : DraftStatus.Editing;
        }

        /// <summary>下書きの編集入力です。状態を変更できる範囲をネスト型へ限定します。</summary>
        public abstract class EditCommand
        {
            /// <summary>入力の意味を下書きへ反映します。</summary>
            protected internal abstract void Apply(NoteDraft draft);
        }
        /// <summary>タイトルを置き換えます。</summary>
        public sealed class SetTitle(string title) : EditCommand
        {
            /// <summary>検証した新しい内容を反映します。不正な内容では元の下書きを維持します。</summary>
            protected internal override void Apply(NoteDraft draft) => draft.Content = new NoteContent(title, draft.Content.Text);
        }
        /// <summary>本文を置き換えます。</summary>
        public sealed class SetText(string text) : EditCommand
        {
            /// <summary>検証した新しい内容を反映します。</summary>
            protected internal override void Apply(NoteDraft draft) => draft.Content = new NoteContent(draft.Content.Title, text);
        }
        /// <summary>現在の内容の保存を要求します。</summary>
        public sealed class Save : EditCommand
        {
            /// <summary>保存待ちへ進めます。</summary>
            protected internal override void Apply(NoteDraft draft) => draft.Status = DraftStatus.SaveRequested;
        }
        /// <summary>下書きを取り消します。</summary>
        public sealed class Cancel : EditCommand
        {
            /// <summary>取消済みへ進めます。</summary>
            protected internal override void Apply(NoteDraft draft) => draft.Status = DraftStatus.Cancelled;
        }
        /// <summary>下書きを破棄してアプリを終了します。</summary>
        public sealed class Exit : EditCommand
        {
            /// <summary>終了要求へ進めます。</summary>
            protected internal override void Apply(NoteDraft draft) => draft.Status = DraftStatus.ExitRequested;
        }
    }
}
