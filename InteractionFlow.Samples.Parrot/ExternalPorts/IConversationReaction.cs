using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    /// <summary>会話の状態変更とメッセージの提示を担う契約です。</summary>
    internal interface IConversationReaction : IReactionPort
    {
        /// <summary>挨拶の提示を完了し、その結果を返します。</summary>
        ValueTask<ReactionEnd> ShowConversationGreetingAsync(ParrotMessage greeting, CancellationToken cancellationToken);
        /// <summary>Conversation.Respondで入力を状態へ反映し、生成されたメッセージの提示を完了します。</summary>
        ValueTask<ReactionEnd> ApplyConversationInputAndShowResponseAsync(Conversation conversation, ConversationInput input, CancellationToken cancellationToken);
    }
}
