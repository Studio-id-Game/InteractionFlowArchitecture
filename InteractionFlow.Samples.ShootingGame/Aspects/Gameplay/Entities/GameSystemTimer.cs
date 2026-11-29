using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public sealed class GameSystemTimer
    {
        private readonly Stopwatch systemTimer = new();
        private readonly Stopwatch sceneTimer = new();
        private TimeSpan updateTime = TimeSpan.Zero;

        public TimeSpan SystemTime => systemTimer.Elapsed;

        public TimeSpan SceneTime => sceneTimer.Elapsed;


        public void Start()
        {
            systemTimer.Start();
            sceneTimer.Start();
            updateTime = TimeSpan.Zero;
        }

        public ValueTask UpdateWaitAsync(TimeSpan dt, CancellationToken cancellationToken)
        {
            updateTime += dt;
            var target = updateTime;
            var delay = updateTime - systemTimer.Elapsed;
            var delayMS = delay.Milliseconds - 1;

            if (delayMS <= 0)
            {
                while (systemTimer.Elapsed < target)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Thread.SpinWait(32);
                }

                return ValueTask.CompletedTask;
            }

            return new(Task.Run(async () =>
            {
                var delay = updateTime - systemTimer.Elapsed;
                var delayMS = delay.Milliseconds - 1;

                if (delayMS > 0)
                {
                    await Task.Delay(delayMS, cancellationToken);
                }

                while (systemTimer.Elapsed < target)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    Thread.SpinWait(32);
                }

            }, cancellationToken));
        }

        public void Stop()
        {
            systemTimer.Stop();
            sceneTimer.Stop();
        }

        public void SceneRestart()
        {
            sceneTimer.Restart();
        }
    }
}
