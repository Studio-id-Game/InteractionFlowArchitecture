using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Standard.Builders;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders
{
    internal class SharedProfile : IScopeProfile
    {
        public void Configure(IScopeServices builder)
        {
            builder
                .UseFunction<IGameInitReaction, GameInitReaction>()
                .UseFunction<IGameObjectStorage, GameObjectStorage>()
                .UseInteraction<InitInteraction>()
                .UseSystemFlow<InitSystemFlow>();
        }
    }
}
