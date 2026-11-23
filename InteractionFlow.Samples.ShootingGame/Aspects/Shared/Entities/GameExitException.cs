using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    [Serializable]
    public class GameExitException : Exception
    {
        public GameExitException() { }
        public GameExitException(string message) : base(message) { }
        public GameExitException(string message, Exception inner) : base(message, inner) { }
    }
}
