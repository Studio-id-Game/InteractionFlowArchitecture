namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public interface IDrawWriter : IDrawEndWriter
    {
        public void SetObjectTransform(in GameObjectTransform.Snapshot objectTransform);
        public void SetStyle(DrawStyleId styleId, DrawStyle.Snapshot styleData);
        public void DrawShape(DrawStyleId styleId, DrawTransform transform, in DrawShape shape);
        public void DrawText(DrawStyleId styleId, DrawTransform transform, in DrawShape shape, DrawTextData drawTextData);
    }
}
