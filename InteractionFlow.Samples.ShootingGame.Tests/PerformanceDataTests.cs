using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.View.SystemFlows;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class PerformanceDataTests
    {
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.5f), 0.03f);

        [Fact]
        public async Task GameLoopRecordsFrameIncludingWaitAndCountAfterAdditions()
        {
            using var storage = new GameObjectStorage();
            var input = new Controll();
            var view = new ControllView();
            var performance = new PerformanceData();
            performance.SetViewFrameTime(TimeSpan.FromMilliseconds(7));
            var childId = GameObjectId.New<FrameProbe>(id => new FrameProbe(id, null));
            var parentId = GameObjectId.New<FrameProbe>(id => new FrameProbe(id, additions =>
            {
                additions.Add(childId);
                input.Write(default, false, false, false, true);
            }));
            storage.GetOrCreateSafe(parentId).ThrowIfError();
            var loop = CreateGameLoop(storage);
            using var context = new FlowContext().With(world).With(input).With(view).With(performance);

            var end = await loop.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

            Assert.False(end.HasException, end.Exception?.ToString());
            var snapshot = performance.GetSnapshot();
            Assert.True(snapshot.GameFrameTime >= TimeSpan.FromMilliseconds(10), snapshot.GameFrameTime.ToString());
            Assert.Equal(TimeSpan.FromMilliseconds(7), snapshot.ViewFrameTime);
            Assert.Equal(2, snapshot.GameObjectCount);
            Assert.Equal(storage.GetCountSafe(), snapshot.GameObjectCount);
            Assert.Equal(GameObjectLifeTime.Awaik, storage.GetOrCreateSafe(childId).Value!.State);
            Assert.True(view.Read().Close);
        }

        [Fact]
        public async Task FailedGameFramePublishesTimeAndCurrentCount()
        {
            using var storage = new GameObjectStorage();
            var id = GameObjectId.New<FrameProbe>(id => new FrameProbe(id,
                _ => throw new InvalidOperationException("Expected update failure.")));
            storage.GetOrCreateSafe(id).ThrowIfError();
            var performance = new PerformanceData();
            performance.SetGameProcessingTimes(TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(1));
            var view = new ControllView();
            using var context = new FlowContext().With(world).With(new Controll()).With(view).With(performance);

            var end = await CreateGameLoop(storage).ExecuteAsync(context)
                .WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

            Assert.True(end.HasException);
            Assert.Equal(1, performance.GetSnapshot().GameObjectCount);
            Assert.True(performance.GetSnapshot().GameFrameTime > TimeSpan.Zero);
            Assert.True(performance.GetSnapshot().ObjectUpdateTime > TimeSpan.Zero);
            Assert.Equal(TimeSpan.Zero, performance.GetSnapshot().CollisionTime);
            Assert.Equal(TimeSpan.Zero, performance.GetSnapshot().ObjectRegistrationTime);
            Assert.True(view.Read().Close);
        }

        [Fact]
        public void GameSystemMeasuresEachProcessingStageAndSnapshotAddsThem()
        {
            using var storage = new GameObjectStorage();
            var performance = new PerformanceData();
            var childId = GameObjectId.New<FrameProbe>(id =>
            {
                Thread.Sleep(30);
                return new FrameProbe(id, null);
            });
            var parentId = GameObjectId.New<FrameProbe>(id => new FrameProbe(id, additions =>
            {
                Thread.Sleep(30);
                additions.Add(childId);
            }, () => Thread.Sleep(30)));
            storage.GetOrCreateSafe(parentId).ThrowIfError();
            var otherId = GameObjectId.New<FrameProbe>(id => new FrameProbe(id, null));
            storage.GetOrCreateSafe(otherId).ThrowIfError();
            var info = new GameObjectUpdateInfo(world, new Controll());
            var system = new GameSystemReaction(storage);

            var end = system.Update(info, new GameObjectCollisionInfo(world), performance);

            Assert.False(end.HasException, end.Exception?.ToString());
            var snapshot = performance.GetSnapshot();
            Assert.True(snapshot.ObjectUpdateTime >= TimeSpan.FromMilliseconds(10));
            Assert.True(snapshot.CollisionTime >= TimeSpan.FromMilliseconds(10));
            Assert.True(snapshot.ObjectRegistrationTime >= TimeSpan.FromMilliseconds(10));
            var sum = snapshot.Add(snapshot);
            Assert.Equal(snapshot.ObjectUpdateTime * 2, sum.ObjectUpdateTime);
            Assert.Equal(snapshot.CollisionTime * 2, sum.CollisionTime);
            Assert.Equal(snapshot.ObjectRegistrationTime * 2, sum.ObjectRegistrationTime);
        }

        [Fact]
        public async Task ViewLoopPublishesFrameTimeWithoutOverwritingGameMeasurements()
        {
            var input = new Controll();
            var view = new ControllView();
            var performance = new PerformanceData();
            var renderingPerformance = new RenderingPerformanceData();
            performance.SetGameFrameTime(TimeSpan.FromMilliseconds(11));
            performance.SetGameObjectCount(3);
            var window = new TimedWindow(view);
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            var loop = new ViewLoop(new ViewOpen(exceptions, cancellation, window),
                new ViewUpdate(exceptions, cancellation, new NoInput(), window),
                new ViewClose(exceptions, cancellation, window));
            using var context = new FlowContext().With(world).With(input).With(view)
                .With(new DrawSystem()).With(performance).With(renderingPerformance);

            var end = await loop.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);

            Assert.False(end.HasException, end.Exception?.ToString());
            var snapshot = performance.GetSnapshot();
            Assert.True(snapshot.ViewFrameTime >= TimeSpan.FromMilliseconds(10), snapshot.ViewFrameTime.ToString());
            Assert.Equal(TimeSpan.FromMilliseconds(11), snapshot.GameFrameTime);
            Assert.Equal(3, snapshot.GameObjectCount);
            Assert.Same(renderingPerformance, window.RenderingPerformance);
            Assert.Equal(TimeSpan.FromMilliseconds(30), renderingPerformance.GetSnapshot().DrawingTime);
            Assert.True(window.Closed);
            Assert.True(input.Read().Exit);
        }

        private static GameLoop CreateGameLoop(GameObjectStorage storage)
        {
            var system = new GameSystemReaction(storage);
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            return new GameLoop(new GameUpdate(exceptions, cancellation, system, storage),
                new GameExit(exceptions, cancellation, system));
        }

        private sealed class FrameProbe(GameObjectId id, Action<List<GameObjectId>>? update, Action? collision = null) : GameObject(id)
        {
            public override float HitRadius => 1;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) => update?.Invoke(additions);
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) => collision?.Invoke();
        }

        private sealed class TimedWindow(ControllView view) : Reaction(), IWindowPort
        {
            public bool Closed { get; private set; }
            public RenderingPerformanceData? RenderingPerformance { get; private set; }
            public override void ForceResetMemoryState() { }
            public ReactionEnd Open(int targetFPS, int width, int height, string name) => GetEnd();
            public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world,
                PerformanceData performanceData, RenderingPerformanceData renderingPerformanceData)
            {
                RenderingPerformance = renderingPerformanceData;
                renderingPerformanceData.SetMeasurements(new RenderingPerformanceData.Snapshot
                {
                    DrawingTime = TimeSpan.FromMilliseconds(30), Frames = 1
                });
                Thread.Sleep(30);
                view.Write(true);
                return GetEnd();
            }
            public ReactionEnd Close(DrawSystem draw)
            {
                Closed = true;
                return GetEnd();
            }
        }

        private sealed class NoInput : Operation, IPlayerControllPort
        {
            public override void ForceResetMemoryState() { }
            public Result UpdateControll(Controll input) => Result.Success;
        }
    }
}
