namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public interface IDrawSystemWriter : IDrawEndWriter, IDrawWriter
    {
        public void RemoveObject();
    }
}
