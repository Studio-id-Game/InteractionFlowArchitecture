using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.Parrot.Entities;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.Parrot.ExternalPorts
{
    internal interface IMenuReaction : IReactionPort
    {
        ValueTask<ReactionEnd> ShowAsync(ParrotMenu menu, CancellationToken cancellationToken);
        // Apply the choice through menu.Apply and present its message.
        ValueTask<ReactionEnd> SelectAsync(ParrotMenu menu, MenuChoice choice, CancellationToken cancellationToken);
    }
}
