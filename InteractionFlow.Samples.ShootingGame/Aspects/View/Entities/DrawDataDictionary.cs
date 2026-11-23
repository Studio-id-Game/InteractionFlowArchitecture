using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Entities
{
    public sealed class DrawDataDictionary<TKey, TValue> where TKey : notnull
    {
        public readonly ref struct Scope
        {
            private readonly DrawDataDictionary<TKey, TValue> host;

            public Scope(DrawDataDictionary<TKey, TValue> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public TValue this[TKey index]
            {
                get => host.dictionary[index];
                set => host.dictionary[index] = value;
            }

            public void Add(TKey key, TValue value)
                => host.dictionary.Add(key, value);

            public bool Remove(TKey key)
                => host.dictionary.Remove(key);

            public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
                => host.dictionary.TryGetValue(key, out value);

            public bool ContainsKey(TKey key)
                => host.dictionary.ContainsKey(key);

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        public readonly ref struct ReadonlyScope
        {
            private readonly DrawDataDictionary<TKey, TValue> host;

            public ReadonlyScope(DrawDataDictionary<TKey, TValue> host)
            {
                Monitor.Enter(host.gate);
                this.host = host;
            }

            public TValue this[TKey index]
                => host.dictionary[index];

            public bool TryGetValue(TKey key, [MaybeNullWhen(false)] out TValue value)
                => host.dictionary.TryGetValue(key, out value);

            public bool ContainsKey(TKey key)
                => host.dictionary.ContainsKey(key);

            public void Dispose()
                => Monitor.Exit(host.gate);
        }

        private readonly Dictionary<TKey, TValue> dictionary = [];

        private readonly object gate = new();

        public Scope EnterScope() => new(this);

        public ReadonlyScope EnterReadonlyScope() => new(this);
    }
}
