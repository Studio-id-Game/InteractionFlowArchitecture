using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    /// <summary>具体的な入力をメニューの選択として解釈する契約です。</summary>
    internal interface IMenuOperation : IOperationPort
    {
        /// <summary>提示されたプリセットに対する選択を取得します。キャンセル時も開始した処理の終了を待って戻ります。</summary>
        ValueTask<ParrotMenu.Choice> ReadMenuChoiceAsync(IReadOnlyList<ConversationPreset> presets, CancellationToken cancellationToken);
    }
}
