using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    internal static class GameplayTestSupport
    {
        // MainGameplayを単独実行する場合も、SystemLoopと同様にタイマーを開始して渡す。
        public static GameSystemControll CreateSystemControll()
        {
            var timer = new GameSystemTimer();
            timer.Start();
            return new GameSystemControll(timer);
        }
    }
}
