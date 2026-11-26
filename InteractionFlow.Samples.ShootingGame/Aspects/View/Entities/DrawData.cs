using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.ObjectModel;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct DrawData
    {
        public int Count => ObjectIds == null ? 0 : ObjectIds.Count;
        public required ReadOnlyCollection<DrawObjectId> ObjectIds { get; init; }
        public required ReadOnlyCollection<DrawStyleId> StyleIds { get; init; }
        public required ReadOnlyCollection<DrawTransform> Transforms { get; init; }
        public required ReadOnlyCollection<DrawShape> Shapes { get; init; }
        public required ReadOnlyCollection<object?> ExtendData { get; init; }
    }
}
