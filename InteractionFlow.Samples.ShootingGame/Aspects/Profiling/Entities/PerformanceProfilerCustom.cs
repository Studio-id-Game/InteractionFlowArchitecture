using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Entities
{
    internal abstract class PerformanceProfilerCustom
    {
        private bool enabled;

        /// <summary>Derived profilers capture this state when starting a measurement.</summary>
        public bool IsEnabled => Volatile.Read(ref enabled);

        internal void SetEnabled(bool value) => Volatile.Write(ref enabled, value);

        /// <summary>Clears data without changing IsEnabled. Call only after all measurements have completed.</summary>
        public virtual void Clear()
        {

        }
    }
}
