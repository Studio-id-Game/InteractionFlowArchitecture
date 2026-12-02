using InteractionFlow.Core.Entities;
using InteractionFlow.Core.ExternalPorts;
using System;
using Xunit;

namespace InteractionFlow.Standard.Tests.Entities
{
    public sealed class EntryTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DisposeReleasesNonDisposableValue(bool persistent)
        {
            Entry<string> entry = persistent
                ? new PersistentEntry<int, string>(1, "content")
                : new RefEntry<string>("content");

            entry.Dispose();

            Assert.Null(entry.Value);
            Assert.False(entry.Parse<string>().IsSuccess);
            entry.Dispose();
        }

        [Fact]
        public void DisposeResetsValueTypeToDefault()
        {
            var entry = new RefEntry<int>(42);

            entry.Dispose();

            Assert.Equal(0, entry.Value);
        }

        [Fact]
        public void DisposeReleasesValueBeforeReentrantDisposalAndDisposesItOnlyOnce()
        {
            var value = new DisposableValue();
            var entry = new RefEntry<DisposableValue>(value);
            value.OnDispose = () =>
            {
                Assert.Null(entry.Value);
                entry.Dispose();
            };

            entry.Dispose();
            entry.Dispose();

            Assert.Null(entry.Value);
            Assert.Equal(1, value.DisposeCalls);
        }

        [Fact]
        public void ThrowingDisposeStillReleasesValueAndPreservesException()
        {
            var failure = new InvalidOperationException("disposal failed");
            var value = new DisposableValue { OnDispose = () => throw failure };
            var entry = new RefEntry<DisposableValue>(value);

            Assert.Same(failure, Assert.Throws<InvalidOperationException>(entry.Dispose));

            Assert.Null(entry.Value);
            entry.Dispose();
            Assert.Equal(1, value.DisposeCalls);
        }

        private sealed class DisposableValue : IDisposable
        {
            public int DisposeCalls { get; private set; }
            public Action? OnDispose { get; set; }
            public void Dispose()
            {
                DisposeCalls++;
                OnDispose?.Invoke();
            }
        }
    }
}
