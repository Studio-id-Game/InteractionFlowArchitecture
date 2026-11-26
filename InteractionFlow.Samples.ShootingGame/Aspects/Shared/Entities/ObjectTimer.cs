using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class ObjectTimer
    {
        public float Time { get; private set; }
        public float MaxTime { get; set; }
        public float Step => IsInfinity ? 0f : Time / MaxTime;

        public bool IsStarted => 0f < Time;

        public bool IsRunning => IsStarted && !IsEnd;

        public bool IsEnd => !IsInfinity && Time == MaxTime;

        public bool IsInfinity => MaxTime < 0f;

        public void Update(float deltaSeconds)
        {
            if (IsInfinity)
            {
                Time += deltaSeconds;
            }
            else
            {
                Time = MathF.Min(Time + deltaSeconds, MaxTime);
            }
        }

        public void Reset()
        {
            Time = 0f;
        }
    }
}
