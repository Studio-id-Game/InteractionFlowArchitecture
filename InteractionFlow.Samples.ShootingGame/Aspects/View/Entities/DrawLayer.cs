using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using System.Threading;
namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    public sealed class DrawLayer(sbyte layerId)
    {
        public readonly sbyte layerId = layerId;
        public readonly List<DrawObjectId> objectIds = [];
        public readonly List<DrawStyleId> styleIds = [];
        public readonly List<DrawTransform> transforms = [];
        public readonly List<DrawShape> shapes = [];

        private readonly Lock gate = new();

        public DrawData CreateDrawReader()
        {
            return new()
            {
                ObjectIds = new(objectIds),
                StyleIds = new(styleIds),
                Transforms = new(transforms),
                Shapes = new(shapes)
            };
        }

        public void Add(DrawObjectId objectID, DrawStyleId styleId, DrawTransform transform, in DrawShape shape)
        {
            lock (gate)
            {
                objectIds.Add(objectID);
                styleIds.Add(styleId);
                transforms.Add(transform);
                shapes.Add(shape);
            }
        }

        public void Clear()
        {
            lock (gate)
            {
                objectIds.Clear();
                styleIds.Clear();
                transforms.Clear();
                shapes.Clear();
            }
        }
    }
}
