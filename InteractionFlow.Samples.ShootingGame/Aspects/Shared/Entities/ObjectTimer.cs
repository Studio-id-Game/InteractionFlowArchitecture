using System;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public sealed class ObjectTimer
    {
        public float Time { get; private set; }
        public float MaxTime { get; set; }
        public float Step => IsInfinity ? 0f : Time / MaxTime;

        public bool IsRunning => 0f < Time && !IsEnd;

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
