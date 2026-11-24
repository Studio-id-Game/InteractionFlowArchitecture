namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class GameObjectUpdateInfo(WorldData world, Controll input)
    {
        public WorldData World { get; } = world;

        public ControllData Controll { get; private set; } = ControllData.None;

        public void UpdateControll()
        {
            Controll = input.Read();
        }
    }
}
