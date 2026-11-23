using System;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    public sealed class DrawDataArray<T>
    {
        public readonly ref struct Scope
        {
            private readonly DrawDataArray<T> host;

            public Scope(DrawDataArray<T> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public Span<T> Span => host.array.AsSpan();

            public ref T this[int index] => ref host.array[index];

            public int Length => host.array.Length;

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        public readonly ref struct ReadonlyScope
        {
            private readonly DrawDataArray<T> host;

            public ReadonlyScope(DrawDataArray<T> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public ReadOnlySpan<T> Span => host.array.AsSpan();

            public ref readonly T this[int index] => ref host.array[index];

            public int Length => host.array.Length;

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        private readonly T[] array;

        private readonly object gate = new();

        public DrawDataArray(int length)
        {
            array = new T[length];
        }

        public Scope EnterScope() => new(this);

        public ReadonlyScope EnterReadonlyScope() => new(this);
    }

}
