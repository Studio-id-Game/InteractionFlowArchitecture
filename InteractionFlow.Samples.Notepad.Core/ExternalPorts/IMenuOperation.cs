using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>メニューの操作を取得します。</summary>
    public interface IMenuOperation : IOperationPort
    {
        /// <summary>次の操作を取得します。EOF・メニューの取消はExitとして返し、共有状態を更新しません。</summary>
        ValueTask<NotepadAction> ReadActionAsync(NotepadSession session, CancellationToken token);
    }
}
