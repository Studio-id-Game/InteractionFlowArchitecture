using System.Numerics;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public class ControllView
    {
        private readonly Lock gate = new();
        private bool close;
        private Vector2? playerPosition;
        public readonly record struct Data(bool Close, Vector2? PlayerPosition);

        public void Write(bool close = false, Vector2? playerPosition = default)
        {
            lock (gate)
            {
                this.close |= close;
                this.playerPosition = playerPosition;
            }
        }

        public Data Read()
        {
            lock (gate)
            {
                try
                {
                    return new Data(close, playerPosition);
                }
                finally
                {
                    close = false;
                }
            }
        }
    }
}
