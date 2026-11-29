using InteractionFlow.Core.ResultAPI.Entities;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public class Controll
    {
        public readonly record struct Snapshot(Vector2 Move, bool Action1, bool Action2, bool Menu, bool Exit)
        {
            public static Snapshot None => default;
        }

        private readonly Lock gate = new();
        private readonly TaskCompletionSource viewReady = new(TaskCreationOptions.RunContinuationsAsynchronously);

        private Vector2 move;
        private bool action1;
        private bool action2;
        private bool menu;
        private bool exit;

        public Task WaitForViewReadyAsync(CancellationToken cancellationToken = default)
            => viewReady.Task.WaitAsync(cancellationToken);

        public bool NotifyViewReady(Result result = default)
            => result.Resolve(viewReady.TrySetResult, viewReady.TrySetException);

        public void Write(Vector2 move, bool action1, bool action2, bool menu, bool exit)
        {
            lock (gate)
            {
                this.move = move;
                this.action1 = action1;
                this.action2 |= action2;
                this.menu |= menu;
                this.exit |= exit;
            }
        }

        public Snapshot Read()
        {
            lock (gate)
            {
                try
                {
                    return new Snapshot(move, action1, action2, menu, exit);
                }
                finally
                {
                    //action1 = false;
                    action2 = false;
                    menu = false;
                    exit = false;
                }
            }
        }
    }
}
