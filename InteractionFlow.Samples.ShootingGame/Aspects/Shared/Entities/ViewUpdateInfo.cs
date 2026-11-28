namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class ViewUpdateInfo(WorldData world, ControllView input, Controll? output = null)
    {
        public WorldData World { get; } = world;

        public ControllView.Data Input { get; private set; } = default;

        public Controll? Output { get; } = output;

        public void UpdateInput()
        {
            Input = input.Read();
        }
    }
}
