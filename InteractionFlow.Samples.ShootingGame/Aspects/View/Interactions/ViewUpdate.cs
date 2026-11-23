using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.Interactions;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using System;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions
{
    internal sealed class ViewUpdate(
        IExceptionPort<Exception> exceptionPort,
        ICancellationPort cancellationPort,
        IGameObjectStorage gameObjectStorage,
        IPlayerControllPort playerControll,
        IWindowPort window) :
        Interaction(exceptionPort, cancellationPort, gameObjectStorage, playerControll, window)
    {
        static readonly DrawColor background = new(System.Drawing.Color.LightGray);

        protected override ValueTask<ReactionEnd> ExecuteCoreAsync(IFlowContext context)
        {
            var result = context.AsResult()
                .Then(context =>
                {
                    var controll = context.GetRequired<Controll>();
                    return playerControll.UpdateControll(controll).WithValue(context);
                })
                .Then(context =>
                {
                    var drawSystem = context.GetRequired<DrawSystem>();
                    return window.NextFrame(background, drawSystem).AsResult();
                })
                .Resolve(v => v, e => throw e);

            return ValueTask.FromResult(result);
        }
    }
}
