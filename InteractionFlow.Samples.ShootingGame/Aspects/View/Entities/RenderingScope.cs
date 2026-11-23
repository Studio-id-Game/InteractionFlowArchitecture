using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    using LayerReaders = DrawDataArray<DrawData>;
    using ObjectTransforms = DrawDataDictionary<DrawObjectId, GameObjectTransform.Snapshot>;
    using Styles = DrawDataDictionary<DrawStyleId, DrawStyle.Snapshot>;

    public readonly ref struct RenderingScope
    {
        public required Styles.ReadonlyScope Styles { get; init; }

        public required ObjectTransforms.ReadonlyScope ObjectTransforms { get; init; }

        public required LayerReaders.ReadonlyScope LayerReaders { get; init; }

        public void Dispose()
        {
            Styles.Dispose();
            ObjectTransforms.Dispose();
            LayerReaders.Dispose();
        }
    }
}
