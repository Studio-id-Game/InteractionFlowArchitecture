using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Standard.Builders;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders
{
    internal class GameplayProfile : IScopeProfile
    {
        public void Configure(IScopeServices builder)
        {
            builder
                .UseFunction<IGameSystemReactionPort, GameSystemReaction>()
                .UseInteraction<GameUpdate>()
                .UseInteraction<GameExit>()
                .UseInteraction<MenuUpdate>()
                .UseInteraction<MenuExit>()
                .UseSystemFlow<SystemLoop>()
                .UseSystemFlow<MainGameplay>()
                .UseSystemFlow<StartMenu>();
        }
    }
}
