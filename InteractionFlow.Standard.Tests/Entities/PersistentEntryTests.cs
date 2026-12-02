using InteractionFlow.Core.Entities.Architectures;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Core.ResultAPI.Entities;
using System;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Standard.Tests.Entities
{
    public sealed class PersistentEntryTests
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SaveAndUpdateKeepsCurrentValueUntilSaveCompletes(bool initiallyEmpty)
        {
            var original = initiallyEmpty ? null : new Content("original");
            var candidate = new Content("candidate");
            using var entry = new PersistentEntry<int, Content>(42, original);
            var completion = new TaskCompletionSource<Result>(TaskCreationOptions.RunContinuationsAsynchronously);
            var port = new Persistence((id, value) =>
            {
                Assert.Equal(42, id);
                Assert.True(value.HasValue(out var saved));
                Assert.Same(candidate, saved);
                Assert.Same(original, entry.Value);
                return completion.Task;
            });

            var saving = entry.SaveAndUpdate(port, candidate);

            Assert.False(saving.IsCompleted);
            Assert.Same(original, entry.Value);
            completion.SetResult(Result.Success);
            Assert.True((await saving).IsSuccess);
            Assert.Same(candidate, entry.Value);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SaveAndUpdateFailureKeepsCurrentValueAndReturnsTheSameError(bool initiallyEmpty)
        {
            var original = initiallyEmpty ? null : new Content("original");
            using var entry = new PersistentEntry<int, Content>(42, original);
            Result failed = new InvalidOperationException("save failed");
            Assert.True(failed.HasError(out var expected));
            var port = new Persistence((_, _) => Task.FromResult(failed));

            var result = await entry.SaveAndUpdate(port, new Content("candidate"));

            Assert.True(result.HasError(out var actual));
            Assert.Same(expected, actual);
            Assert.Same(original, entry.Value);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task SaveAndUpdatePropagatesExceptionsWithoutChangingCurrentValue(bool asynchronous)
        {
            var original = new Content("original");
            using var entry = new PersistentEntry<int, Content>(42, original);
            var failure = new InvalidOperationException("save threw");
            var port = new Persistence((_, _) => asynchronous ? Task.FromException<Result>(failure) : throw failure);

            Assert.Same(failure, await Assert.ThrowsAsync<InvalidOperationException>(
                () => entry.SaveAndUpdate(port, new Content("candidate"))));

            Assert.Same(original, entry.Value);
        }

        [Fact]
        public async Task SaveAndUpdatePropagatesCancellationWithoutChangingCurrentValue()
        {
            var original = new Content("original");
            using var entry = new PersistentEntry<int, Content>(42, original);
            var token = new CancellationToken(canceled: true);
            var port = new Persistence((_, _) => Task.FromCanceled<Result>(token));

            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => entry.SaveAndUpdate(port, new Content("candidate")));

            Assert.Equal(token, error.CancellationToken);
            Assert.Same(original, entry.Value);
        }

        [Fact]
        public async Task SaveAndUpdateRejectsNullWithoutCallingPersistence()
        {
            var original = new Content("original");
            using var entry = new PersistentEntry<int, Content>(42, original);
            var port = new Persistence((_, _) => throw new Exception("must not save"));

            var result = await entry.SaveAndUpdate(port, null!);

            Assert.True(result.HasError(out var error));
            Assert.IsType<ArgumentNullException>(error.InnerException);
            Assert.Same(original, entry.Value);
        }

        private sealed record Content(string Text);

        private sealed class Persistence(Func<int, Result<Content>, Task<Result>> save) : IPersistencePort<int, Content>
        {
            public ReadOnlyMemory<IDependencyNode> Dependency => ReadOnlyMemory<IDependencyNode>.Empty;
            public Task<Result> Save(int id, Result<Content> value) => save(id, value);
            public Task<Result<Content>> Load(int id, Result<Content> oldValue) => throw new NotSupportedException();
            public Task<Result> Delete(int id) => throw new NotSupportedException();
            public Task<Result> Exists(int id) => throw new NotSupportedException();
            public Task<Result<int[]>> GetAllIds() => throw new NotSupportedException();
        }
    }
}
