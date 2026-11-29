namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public sealed class GameSystemControll(GameSystemTimer gameSystemTimer)
    {
        public enum GameScene
        {
            None,
            StartMenu,
            MainGameplay,
            GameOver,
            ExitGame
        }

        public GameScene NextScene { get; set; }

        public GameSystemTimer GameSystemTimer => gameSystemTimer;

        public void SetNextScene(GameScene scene) => NextScene = scene;
    }
}
