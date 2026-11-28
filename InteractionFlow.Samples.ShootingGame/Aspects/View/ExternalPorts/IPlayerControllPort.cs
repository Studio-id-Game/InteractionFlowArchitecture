using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts
{
    internal interface IPlayerControllPort : IOperationPort
    {
        Result UpdateControll(ViewUpdateInfo viewUpdateInfo);
    }
}
