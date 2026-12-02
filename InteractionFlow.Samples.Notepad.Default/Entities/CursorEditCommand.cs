using InteractionFlow.Samples.Notepad.Core.Entities;

namespace InteractionFlow.Samples.Notepad.Default.Entities
{
    /// <summary>Coreの編集操作と、その反映成功後の端末カーソル位置を組にした入力です。</summary>
    public sealed class CursorEditCommand : NoteDraft.EditCommand
    {
        private readonly NoteDraft.EditCommand? change;
        /// <summary>反映後の論理行。0はタイトルです。</summary>
        public int Row { get; }
        /// <summary>反映後のUTF-16位置です。</summary>
        public int Column { get; }
        /// <summary>上下移動で維持する概算表示列です。</summary>
        public int PreferredColumn { get; }
        internal CursorEditCommand(NoteDraft.EditCommand? change, int row, int column, int preferredColumn)
        {
            this.change = change;
            Row = row;
            Column = column;
            PreferredColumn = preferredColumn;
        }
        /// <summary>内容の変更だけをCoreの規則へ委譲します。移動だけの場合は内容を変更しません。</summary>
        protected override void Apply(NoteDraft draft)
        {
            if (change != null) draft.Apply(change);
        }
    }
}
