using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals
{
    internal sealed class GameInitReaction : Reaction, IGameInitReaction
    {
        public override void ForceResetMemoryState()
        {
        }

        public ReactionEnd Complete()
        {
            Console.WriteLine("Game Init Complete.");
            return GetEnd();
        }

    }
}
