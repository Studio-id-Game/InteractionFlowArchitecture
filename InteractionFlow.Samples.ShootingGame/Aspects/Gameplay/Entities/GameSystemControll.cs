namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public sealed class GameSystemControll
    {
        public enum GameStep
        {
            StartMenu,
            MainGameplay,
            GameOver,
            ExitGame
        }

        public GameStep NextStep { get; set; }
    }
}
