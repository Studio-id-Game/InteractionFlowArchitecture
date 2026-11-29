using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Standard.Builders;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders
{
    internal sealed class GridGameplayProfile : IScopeProfile
    {
        public void Configure(IScopeServices builder)
        {
            builder
                .Apply(GameplayBaseProfile.Instance)
                .UseFunction<IGameplayReactionPort, GameplayCollisionGridReaction>();
        }
    }
}
