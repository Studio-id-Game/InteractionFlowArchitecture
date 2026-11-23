using InteractionFlow.Core.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows;
using InteractionFlow.Standard.Builders;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Builders
{
    internal class ViewProfile : IScopeProfile
    {
        public void Configure(IScopeServices builder)
        {
            builder
                .UseFunction<IPlayerControllPort, RayLibPlayerControll>()
                .UseFunction<IWindowPort, RayLibWindow>()
                .UseInteraction<ViewClose>()
                .UseInteraction<ViewOpen>()
                .UseInteraction<ViewUpdate>()
                .UseSystemFlow<ViewLoop>();
        }
    }
}
