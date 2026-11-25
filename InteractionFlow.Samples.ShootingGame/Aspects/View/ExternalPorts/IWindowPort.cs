using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts
{
    internal interface IWindowPort : IReactionPort
    {
        ReactionEnd Open(int targetFPS, int windowWidth, int windowHeight, string windowName);

        ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world,
            PerformanceData performanceData, RenderingPerformanceData renderingPerformanceData);

        ReactionEnd Close(DrawSystem draw);
    }
}
