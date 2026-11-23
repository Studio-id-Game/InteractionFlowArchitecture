using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct DrawObjectId(GameObjectId ObjectId);
}
