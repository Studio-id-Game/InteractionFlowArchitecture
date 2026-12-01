using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    internal interface IConversationReaction : IReactionPort
    {
        ValueTask<ReactionEnd> GreetAsync(ParrotMessage greeting, CancellationToken cancellationToken);
        // Apply the input through conversation.Respond and present its message.
        ValueTask<ReactionEnd> RespondAsync(Conversation conversation, ConversationInput input, CancellationToken cancellationToken);
    }
}
