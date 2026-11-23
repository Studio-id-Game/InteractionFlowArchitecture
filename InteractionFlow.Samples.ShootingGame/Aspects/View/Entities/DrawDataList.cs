using System.Collections.Generic;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    public sealed class DrawDataList<T>
    {
        public readonly ref struct Scope
        {
            private readonly DrawDataList<T> host;

            public Scope(DrawDataList<T> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public T this[int index]
            {
                get => host.list[index];
                set => host.list[index] = value;
            }

            public int Count => host.list.Count;

            public void Add(T item)
                => host.list.Add(item);

            public void AddRange(IEnumerable<T> items)
                => host.list.AddRange(items);

            public bool Remove(T item)
                => host.list.Remove(item);

            public void RemoveAt(int index)
                => host.list.RemoveAt(index);

            public void Clear()
                => host.list.Clear();

            public bool Contains(T item)
                => host.list.Contains(item);

            public int IndexOf(T item)
                => host.list.IndexOf(item);

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        public readonly ref struct ReadonlyScope
        {
            private readonly DrawDataList<T> host;

            public ReadonlyScope(DrawDataList<T> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public T this[int index]
                => host.list[index];

            public int Count => host.list.Count;

            public bool Contains(T item)
                => host.list.Contains(item);

            public int IndexOf(T item)
                => host.list.IndexOf(item);

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        private readonly List<T> list = [];

        private readonly object gate = new();

        public Scope EnterScope() => new(this);

        public ReadonlyScope EnterReadonlyScope() => new(this);
    }

}
