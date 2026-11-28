namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class GameObjectUpdateInfo(WorldData world, Controll input, ControllView? output = null)
    {
        public WorldData World { get; } = world;

        public ControllData Input { get; private set; } = ControllData.None;

        public ControllView? Output { get; } = output;

        public void UpdateControll()
        {
            Input = input.Read();
        }
    }
}
