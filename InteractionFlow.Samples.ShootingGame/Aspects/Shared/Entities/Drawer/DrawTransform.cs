using System.Numerics;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct DrawTransform(Vector2 LocalPosition, float DrawScale, float DrawAngleDegree)
    {
        public static DrawTransform Default { get; } = new DrawTransform(Vector2.Zero, 1f, 0);
    }
}
