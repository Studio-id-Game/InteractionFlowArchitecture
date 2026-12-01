using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Notepad.Core.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Notepad.Core.ExternalPorts
{
    /// <summary>メニューの提示と選択の反映を担当します。</summary>
    public interface IMenuReaction : IReactionPort
    {
        /// <summary>現在のセッションで可能な操作を提示し、完了まで待ちます。</summary>
        ValueTask<ReactionEnd> ShowMenuAsync(NotepadSession session, CancellationToken token);
        /// <summary>SelectActionで選択を反映し、その結果の提示まで完了します。</summary>
        ValueTask<ReactionEnd> ApplyActionAndShowResultAsync(NotepadState state, NotepadAction action, CancellationToken token);
    }
}
