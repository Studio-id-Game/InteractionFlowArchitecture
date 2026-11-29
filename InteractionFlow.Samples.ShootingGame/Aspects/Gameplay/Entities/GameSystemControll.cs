namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public sealed class GameSystemControll(GameSystemTimer gameSystemTimer)
    {
        public enum GameStep
        {
            StartMenu,
            MainGameplay,
            GameOver,
            ExitGame
        }

        public GameStep NextStep { get; set; }

        public GameSystemTimer GameSystemTimer => gameSystemTimer;
    }
}
