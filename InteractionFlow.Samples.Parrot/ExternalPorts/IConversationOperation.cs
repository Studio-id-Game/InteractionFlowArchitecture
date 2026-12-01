using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    internal interface IConversationOperation : IOperationPort
    {
        ValueTask<ConversationInput> ReadAsync(ConversationInputSource source, CancellationToken cancellationToken);
    }
}
