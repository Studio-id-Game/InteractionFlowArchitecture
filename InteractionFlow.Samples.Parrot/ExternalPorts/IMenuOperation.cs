using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    internal interface IMenuOperation : IOperationPort
    {
        ValueTask<MenuChoice> ReadAsync(IReadOnlyList<ConversationPreset> presets, CancellationToken cancellationToken);
    }
}
