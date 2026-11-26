using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    using LayerReaders = DrawDataArray<DrawData>;
    using Layers = DrawDataArray<DrawLayer?>;
    using ObjectDrawWriters = DrawDataDictionary<DrawObjectId, IDrawSystemWriter>;
    using ObjectTransforms = DrawDataDictionary<DrawObjectId, GameObjectTransform.Snapshot>;
    using Styles = DrawDataDictionary<DrawStyleId, DrawStyle.Snapshot>;

    public sealed class DrawSystem
    {
        private readonly Layers layers = new(byte.MaxValue + 1);
        private readonly LayerReaders layerReaders = new(byte.MaxValue + 1);
        private readonly Styles styles = new();
        private readonly ObjectTransforms objectTransforms = new();
        private readonly ObjectDrawWriters objectDrawWriters = new();

        public DrawSystem()
        {
            using var s = styles.EnterScope();
            s[DrawStyleId.Empty] = new DrawStyle(new(Color.Transparent), 0).GetSnapshot();
            s[DrawStyleId.Default] = new DrawStyle().GetSnapshot();
        }

        public RenderingScope EnterRendering(List<GameObject> gameObjectsCopy)
        {
            using var layers = this.layers.EnterReadonlyScope();
            foreach (var layer in layers.Span)
            {
                layer?.Clear();
            }

            foreach (var gameObject in gameObjectsCopy)
            {
                if (!gameObject.IsCompletelyRemoved)
                {
                    var writer = GetObjectDrawWriter(gameObject.Transform);
                    gameObject.Draw(writer);
                }
            }

            return new()
            {
                Styles = styles.EnterReadonlyScope(),
                ObjectTransforms = objectTransforms.EnterReadonlyScope(),
                LayerReaders = layerReaders.EnterReadonlyScope()
            };
        }

        private IDrawSystemWriter GetObjectDrawWriter(GameObjectTransform transform)
        {
            var drawId = new DrawObjectId(transform.ObjectId);
            using var objectDrawWriters = this.objectDrawWriters.EnterScope();
            if (!objectDrawWriters.TryGetValue(drawId, out var writer))
            {
                objectDrawWriters[drawId] = writer = new ObjectDrawWriter(this, transform);
            }

            writer.SetObjectTransform(transform.GetSnapshot());
            return writer;
        }

        private DrawLayer GetOrCreateLayer(sbyte layerId)
        {
            using var layers = this.layers.EnterScope();
            ref var layer = ref layers[layerId - sbyte.MinValue];
            if (layer != null)
                return layer;

            layer ??= new(layerId);
            using var layerReaders = this.layerReaders.EnterScope();
            layerReaders[layerId - sbyte.MinValue] = layer.CreateDrawReader();
            return layer;
        }

        private class ObjectDrawWriter : IDrawSystemWriter
        {
            private readonly DrawSystem drawSystem;
            private readonly DrawObjectId objectID;
            private readonly sbyte layerId;

            public ObjectDrawWriter(DrawSystem drawSystem, GameObjectTransform transform)
            {
                this.drawSystem = drawSystem;
                objectID = new(transform.ObjectId);
                layerId = transform.Layer;
            }

            public void SetStyle(DrawStyleId styleId, DrawStyle.Snapshot styleData)
            {
                using var styles = drawSystem.styles.EnterScope();
                styles[styleId] = styleData;
            }

            public void RemoveStyle(DrawStyleId styleId)
            {
                using var styles = drawSystem.styles.EnterScope();
                styles.Remove(styleId);
            }

            public void DrawShape(DrawStyleId styleId, DrawTransform transform, in DrawShape shape)
            {
                drawSystem.GetOrCreateLayer(layerId).Add(objectID, styleId, transform, in shape);
            }

            public void DrawText(DrawStyleId styleId, DrawTransform transform, in DrawShape shape, DrawTextData drawTextData)
            {
                drawSystem.GetOrCreateLayer(layerId).Add(objectID, styleId, transform, in shape, drawTextData);
            }

            public void SetObjectTransform(in GameObjectTransform.Snapshot objectTransform)
            {
                if (objectTransform.ObjectID != objectID.ObjectId)
                {
                    throw new InvalidOperationException("objectTransform.ObjectID != objectID.ObjectId");
                }

                if (objectTransform.LayerId != layerId)
                {
                    throw new NotSupportedException("Layer changes are not supported.");
                }

                using var objectTransforms = drawSystem.objectTransforms.EnterScope();
                objectTransforms[objectID] = objectTransform;
            }

            public void RemoveObject()
            {
                using var writers = drawSystem.objectDrawWriters.EnterScope();
                using var transforms = drawSystem.objectTransforms.EnterScope();

                transforms.Remove(objectID);
                writers.Remove(objectID);
            }
        }
    }
}
