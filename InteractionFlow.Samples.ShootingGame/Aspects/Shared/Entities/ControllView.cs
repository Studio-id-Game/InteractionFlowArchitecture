using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public class ControllView
    {
        private readonly Lock gate = new();
        private bool close;
        public readonly record struct Data(bool Close);

        public void Write(bool close)
        {
            lock (gate)
            {
                this.close |= close;
            }
        }

        public Data Read()
        {
            lock (gate)
            {
                try
                {
                    return new Data(close);
                }
                finally
                {
                    close = false;
                }
            }
        }
    }
}
