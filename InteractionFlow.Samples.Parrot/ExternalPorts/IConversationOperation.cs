using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    /// <summary>会話の入力方法を具体的な入出力から分離する契約です。</summary>
    internal interface IConversationOperation : IOperationPort
    {
        /// <summary>指定された方法で発話または会話終了を取得します。キャンセル時も開始した処理の終了を待って戻ります。</summary>
        ValueTask<ConversationInput> ReadConversationInputAsync(ConversationInputSource source, CancellationToken cancellationToken);
    }
}
