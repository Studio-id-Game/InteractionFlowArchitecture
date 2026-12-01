using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    /// <summary>メニューの提示と選択の反映を担う契約です。</summary>
    internal interface IMenuReaction : IReactionPort
    {
        /// <summary>選択肢の提示を完了し、その結果を返します。</summary>
        ValueTask<ReactionEnd> ShowMenuAsync(ParrotMenu menu, CancellationToken cancellationToken);
        /// <summary>選択自身のApplyでメニューの状態へ反映し、結果の案内を完了します。</summary>
        ValueTask<ReactionEnd> ApplyMenuChoiceAndShowResultAsync(ParrotMenu menu, ParrotMenu.Choice choice, CancellationToken cancellationToken);
    }
}
