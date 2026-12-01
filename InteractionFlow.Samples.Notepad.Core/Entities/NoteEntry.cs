using System;

namespace InteractionFlow.Samples.Notepad.Core.Entities
{
    /// <summary>StorageがKeyから生成し、確定内容を保持する対象です。Entryの存在だけでは保存済みとは限りません。</summary>
    public sealed class NoteEntry(NoteKey key) : IDisposable
    {
        /// <summary>対象の識別値です。</summary>
        public NoteKey Key { get; } = key ?? throw new ArgumentNullException(nameof(key));
        /// <summary>最後に読み込み・保存が成功した内容。未取得時はnullです。</summary>
        public NoteContent? Content { get; private set; }
        /// <summary>メモリ上の管理が終了しているかどうかを取得します。</summary>
        public bool IsDisposed { get; private set; }
        /// <summary>読み込み・保存の成功が成立した後、Storage実装が確定内容を反映します。</summary>
        public void AcceptPersistedContent(NoteContent content)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(NoteEntry));
            Content = content ?? throw new ArgumentNullException(nameof(content));
        }
        /// <summary>内容への参照を解放します。永続データは削除しません。</summary>
        public void Dispose()
        {
            IsDisposed = true;
            Content = null;
        }
    }
}
