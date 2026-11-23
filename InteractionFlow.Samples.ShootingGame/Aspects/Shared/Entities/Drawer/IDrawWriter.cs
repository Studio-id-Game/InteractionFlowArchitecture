namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public interface IDrawWriter : IDrawEndWriter
    {
        public void SetObjectTransform(GameObjectTransform.Snapshot objectTransform);
        public void SetStyle(DrawStyleId styleId, DrawStyle.Snapshot styleData);
        public void DrawShape(DrawStyleId styleId, DrawTransform transform, DrawShape shape);
    }
}
