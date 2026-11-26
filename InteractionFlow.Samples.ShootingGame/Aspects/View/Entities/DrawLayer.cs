using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System;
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
        public readonly List<object?> extendData = [];

        private readonly Lock gate = new();

        public DrawData CreateDrawReader()
        {
            return new()
            {
                ObjectIds = new(objectIds),
                StyleIds = new(styleIds),
                Transforms = new(transforms),
                Shapes = new(shapes),
                ExtendData = new(extendData)
            };
        }

        public void Add(DrawObjectId objectID, DrawStyleId styleId, DrawTransform transform, in DrawShape shape,
            object? extendData = null)
        {
            if (shape.ShapeMode == DrawMode.Text)
            {
                if (extendData is not DrawTextData text)
                    throw new ArgumentException("Text commands require DrawTextData.", nameof(extendData));
                if (text.Text is null || !float.IsFinite(text.FontSize) || text.FontSize <= 0)
                    throw new ArgumentException("Text must be non-null and font size must be finite and positive.", nameof(extendData));
            }
            else if (extendData is not null)
            {
                throw new ArgumentException("This mode does not accept additional data.", nameof(extendData));
            }

            lock (gate)
            {
                objectIds.Add(objectID);
                styleIds.Add(styleId);
                transforms.Add(transform);
                shapes.Add(shape);
                this.extendData.Add(extendData);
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
                extendData.Clear();
            }
        }
    }
}
