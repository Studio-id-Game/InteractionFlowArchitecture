using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class FailurePropagationTests
    {
        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task ViewFailureTakesPriorityOverCloseFailure(bool throwFromOpen, bool throwFromClose)
        {
            var first = new InvalidOperationException("open");
            var second = new InvalidOperationException("close");
            var window = new Window(first, second, throwFromOpen, throwFromClose);
            var exceptions = new ConsoleExceptionHandling { ThrowException = true };
            var cancellation = new ConsoleCancellationHandling();
            var loop = new ViewLoop(new ViewOpen(exceptions, cancellation, window),
                new ViewUpdate(exceptions, cancellation, new Input(), window),
                new ViewClose(exceptions, cancellation, window));
            var input = new Controll();
            using var context = new FlowContext().With(new WorldData(new(100, 100), new(.5f, .5f), .01f))
                .With(input).With(new ControllView()).With(new DrawSystem());

            if (throwFromOpen)
                Assert.Same(first, await Assert.ThrowsAsync<InvalidOperationException>(() => loop.ExecuteAsync(context)));
            else
                Assert.Same(first, (await loop.ExecuteAsync(context)).Exception);
            Assert.True(window.Closed);
            Assert.True(input.Read().Exit);
            // Observe the failed startup notification as the Game owner would.
            await Assert.ThrowsAnyAsync<Exception>(() => input.WaitForViewReadyAsync(TestContext.Current.CancellationToken));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CloseFailureIsReportedWhenTheViewSucceeded(bool throwFromClose)
        {
            var close = new InvalidOperationException("close");
            var window = new Window(close: close, throwClose: throwFromClose);
            var exceptions = new ConsoleExceptionHandling { ThrowException = true };
            var cancellation = new ConsoleCancellationHandling();
            var loop = new ViewLoop(new ViewOpen(exceptions, cancellation, window),
                new ViewUpdate(exceptions, cancellation, new Input(), window),
                new ViewClose(exceptions, cancellation, window));
            var view = new ControllView();
            view.Write(close: true);
            using var context = new FlowContext().With(new WorldData(new(100, 100), new(.5f, .5f), .01f))
                .With(new Controll()).With(view).With(new DrawSystem());

            if (throwFromClose)
                Assert.Same(close, await Assert.ThrowsAsync<InvalidOperationException>(() => loop.ExecuteAsync(context)));
            else
                Assert.Same(close, (await loop.ExecuteAsync(context)).Exception);
            Assert.True(window.Closed);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void RemovalFailureIsReturnedWithItsStorageState(bool failDisposal)
        {
            var cause = new InvalidOperationException("remove");
            using var storage = new RemovalStorage(failDisposal ? null : cause);
            var id = GameObjectId.New<RemovedObject>(id => new RemovedObject(id, failDisposal ? cause : null));
            var item = Assert.IsType<RemovedObject>(storage.GetOrCreateSafe(id).Value);
            var reaction = new RemovalReaction(storage);
            var world = new WorldData(new(100, 100), new(.5f, .5f), .01f);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var control = GameplayTestSupport.CreateSystemControll();
            Assert.False(reaction.Update(control, info, new(world)).HasException);
            Assert.False(reaction.Update(control, info, new(world)).HasException);
            using (new DrawSystem().EnterRendering([item])) { }
            Assert.True(item.IsCompletelyRemoved);

            Assert.Same(cause, reaction.Update(control, info, new(world)).Exception);
            Assert.Equal(failDisposal ? 0 : 1, storage.GetCountSafe());
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public void PostUpdateDoesNotHideTheUpdateFailure(bool failPostUpdate, bool throwFromUpdate)
        {
            using var storage = new GameObjectStorage();
            var update = new InvalidOperationException("update");
            var post = new InvalidOperationException("post update");
            var reaction = new UpdateReaction(storage, update, failPostUpdate ? post : null, throwFromUpdate);
            var world = new WorldData(new(100, 100), new(.5f, .5f), .01f);
            var control = GameplayTestSupport.CreateSystemControll();
            var info = new GameObjectUpdateInfo(world, new Controll());
            if (throwFromUpdate)
                Assert.Same(update, Assert.Throws<InvalidOperationException>(() => reaction.Update(control, info, new(world))));
            else
                Assert.Same(update, reaction.Update(control, info, new(world)).Exception);
            Assert.True(reaction.PostUpdated);
        }

        [Fact]
        public void PostUpdateFailureIsReportedWhenTheUpdateSucceeded()
        {
            using var storage = new GameObjectStorage();
            var post = new InvalidOperationException("post update");
            var reaction = new UpdateReaction(storage, null, post);
            var world = new WorldData(new(100, 100), new(.5f, .5f), .01f);
            var control = GameplayTestSupport.CreateSystemControll();
            var info = new GameObjectUpdateInfo(world, new Controll());

            Assert.Same(post, Assert.Throws<InvalidOperationException>(() => reaction.Update(control, info, new(world))));
            Assert.True(reaction.PostUpdated);
        }

        [Theory]
        [InlineData(false, false)]
        [InlineData(true, false)]
        [InlineData(true, true)]
        public async Task FrameRecordsCountAndWaitsOnlyAfterSuccessfulUpdate(bool failUpdate, bool throwFromUpdate)
        {
            using var storage = new GameObjectStorage();
            var update = failUpdate ? new InvalidOperationException("update") : null;
            var reaction = new UpdateReaction(storage, update, null, throwFromUpdate);
            var bag = new TestProfilerBag();
            bag.SetEnabled<GameMetrics.Objects>(true);
            bag.SetEnabled<GameMetrics.Wait>(true);
            var interaction = new GameUpdate(new ConsoleExceptionHandling { ThrowException = true },
                new ConsoleCancellationHandling(), reaction, storage, bag);
            var world = new WorldData(new(100, 100), new(.5f, .5f), .1f);
            var timer = new GameSystemTimer();
            using var context = new FlowContext().With(new GameObjectUpdateInfo(world, new Controll()))
                .With(new GameObjectCollisionInfo(world)).With(new GameSystemControll(timer));
            timer.Start();
            try
            {
                if (throwFromUpdate)
                    Assert.Same(update, await Assert.ThrowsAsync<InvalidOperationException>(() => interaction.ExecuteAsync(context)));
                else
                    Assert.Same(update, (await interaction.ExecuteAsync(context)).Exception);
                var count = bag.GetProfiler<GameMetrics.Objects>()!.GetCountSnapshot();
                var wait = bag.GetProfiler<GameMetrics.Wait>()!.GetTimeSnapshot();
                Assert.Equal(failUpdate ? 0 : 1, count.SampleCount);
                Assert.Equal(failUpdate ? 0 : 1, wait.SampleCount);
                if (!failUpdate)
                    Assert.True(timer.SystemTime >= world.DeltaTime);
            }
            finally { timer.Stop(); }
        }

        private sealed class RemovedObject(GameObjectId id, Exception? disposal) : GameObject(id), IDisposable
        {
            public override float HitRadius => 0;
            protected override bool ShouldRemove => true;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) { }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) { }
            public void Dispose() { if (disposal is not null) throw disposal; }
        }

        private sealed class RemovalStorage(Exception? rejection) : Storage<GameObjectId, GameObject>, IGameObjectStorage
        {
            protected override Result<GameObject> CreateNewValue(GameObjectId key) => key.CreateGameObject();
            protected override Result CanRemoveValue(GameObjectId key, GameObject value)
                => rejection is null ? Result.Success : rejection;
            public int GetCountSafe() => Count;
            public Result<GameObject> GetOrCreateSafe(GameObjectId key) => GetOrCreate(key);
            public Result RemoveAndDisposeSafe(GameObjectId key) => RemoveAndDispose(key);
            public void GetObjectsSafe(List<GameObject> list) { list.Clear(); list.AddRange(MemoryValues); }
        }

        private sealed class RemovalReaction(IGameObjectStorage storage)
            : SystemRectionBase(storage, new PerformanceProfilerBagNull())
        {
            public override string SystemName => "Removal test";
            public override Result CreateInitObjects(IGameObjectStorage storage, GameSystemControll control) => Result.Success;
            protected override Result Collision(List<GameObject> objects, GameObjectCollisionInfo info) => Result.Success;
        }

        private sealed class Window(Exception? open = null, Exception? close = null, bool throwOpen = false, bool throwClose = false)
            : Reaction, IWindowPort
        {
            public bool Closed { get; private set; }
            public override void ForceResetMemoryState() { }
            public ReactionEnd Success() => GetEnd();
            public ReactionEnd Failure(Exception error) => GetEnd(error);
            public ReactionEnd Open(int targetFPS, int windowWidth, int windowHeight, string windowName)
                => throwOpen ? throw open! : open is null ? GetEnd() : GetEnd(open);
            public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world) => GetEnd();
            public ReactionEnd Close(DrawSystem draw)
            {
                Closed = true;
                if (throwClose) throw close!;
                return close is null ? GetEnd() : GetEnd(close);
            }
        }

        private sealed class Input : Operation, IPlayerControllPort
        {
            public override void ForceResetMemoryState() { }
            public Result UpdateControll(ViewUpdateInfo viewUpdateInfo) => Result.Success;
        }

        private sealed class UpdateReaction(IGameObjectStorage storage, Exception? update, Exception? post, bool throwUpdate = false)
            : SystemRectionBase(storage, new PerformanceProfilerBagNull()), IGameplayReactionPort
        {
            public bool PostUpdated { get; private set; }
            public override string SystemName => "Test";
            public override Result CreateInitObjects(IGameObjectStorage storage, GameSystemControll control) => Result.Success;
            protected override Result ObjectUpdate(List<GameObject> objects, GameObjectUpdateInfo info)
                => update is null ? Result.Success : throwUpdate ? throw update : update;
            protected override Result Collision(List<GameObject> objects, GameObjectCollisionInfo info) => Result.Success;
            protected override void PostUpdate(List<GameObject> objects, GameSystemControll control)
            {
                PostUpdated = true;
                if (post is not null) throw post;
            }
        }
    }
}
