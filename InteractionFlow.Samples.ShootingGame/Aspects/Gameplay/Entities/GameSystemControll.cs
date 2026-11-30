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

        public GameScene NextScene { get; private set; }

        public bool IsExiting { get; private set; }

        // Game側の削除完了。Drawの追従とStorageからの解放は含めない。
        public bool IsExitCompleted { get; private set; }

        public GameSystemTimer GameSystemTimer => gameSystemTimer;

        public void SetNextScene(GameScene scene)
        {
            if (!IsExiting)
                NextScene = scene;
        }

        internal void BeginScene()
        {
            NextScene = GameScene.None;
            IsExiting = false;
            IsExitCompleted = false;
        }

        internal void BeginExit()
        {
            IsExiting = true;
            IsExitCompleted = false;
        }

        internal void CompleteExit() => IsExitCompleted = true;
    }
}
