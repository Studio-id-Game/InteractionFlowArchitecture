using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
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
        // 実際のGameplayループで記録した待機時間と個体数を、Window経由で取得できることを確認する。
        // 取得時の消費とスナップショットの独立性はPerformanceSnapshotTestsで検証する。
        public async Task GameLoopRecordsWaitAndObjectCountThroughWindowConsumer()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            var input = new Controll();
            var view = new ControllView();
            var child = GameObjectId.New<FrameProbe>(id => new FrameProbe(id, null));
            storage.GetOrCreateSafe(GameObjectId.New<FrameProbe>(id => new FrameProbe(id, additions =>
            {
                additions.Add(child);
                input.Write(default, false, false, false, true);
            }))).ThrowIfError();
            using var context = new FlowContext().With(world).With(input).With(view)
                .With(GameplayTestSupport.CreateSystemControll());
            var end = await CreateGameLoop(storage, bag).ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            var reader = new RayLibWindow(storage, bag);
            var snapshot = reader.CollectPerformance().Game;
            Assert.True(snapshot.Frame.AverageTime >= TimeSpan.FromMilliseconds(10));
            // 通常更新とExit後の最終更新を、それぞれ1フレームとして計測する。
            Assert.Equal(2, snapshot.Frame.SampleCount);
            // 終了更新もFrameには含めるが、フレーム待機は通常更新だけで計測する。
            Assert.Equal(1, snapshot.Wait.SampleCount);
            Assert.True(snapshot.Wait.TotalTime > TimeSpan.Zero);
            Assert.True(snapshot.Frame.TotalTime >= snapshot.Wait.TotalTime);
            // 手動配置した親と子に、GameInitが配置するPlayerとEnemyを加えた個体数。
            Assert.Equal(4, snapshot.Objects.Max);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        // 両方式の失敗時計測を集約し、例外発生までに実行した段階だけが記録されることを確認する。
        public async Task FailedUpdateRecordsExecutedStagesOnly(bool useGrid)
        {
            using var storage = new GameObjectStorage();
            storage.GetOrCreateSafe(GameObjectId.New<FrameProbe>(id => new FrameProbe(id,
                _ => throw new InvalidOperationException("Expected update failure.")))).ThrowIfError();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            var view = new ControllView();
            using var context = new FlowContext().With(world).With(new Controll()).With(view)
                .With(GameplayTestSupport.CreateSystemControll());
            var end = await CreateGameLoop(storage, bag, useGrid).ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            Assert.True(end.HasException);
            Assert.Equal("Expected update failure.", Assert.IsType<InvalidOperationException>(end.Exception).Message);
            var snapshot = new RayLibWindow(storage, bag).CollectPerformance().Game;
            Assert.Equal(1, snapshot.Frame.SampleCount);
            // 失敗するProbeに加えて、GameInitでPlayerとEnemyが配置される。
            Assert.Equal(3, snapshot.Objects.Max);
            Assert.True(snapshot.ObjectUpdate.TotalTime > TimeSpan.Zero);
            Assert.Equal(0, snapshot.Collision.SampleCount);
            Assert.Equal(0, snapshot.Registration.SampleCount);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        // 各段階の時間計測はここに集約し、衝突判定の結果比較は時間計測に依存させない。
        public void ReactionMeasuresEachStageWithoutConsumingSnapshots(bool useGrid)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            var child = GameObjectId.New<FrameProbe>(id => { Thread.Sleep(30); return new FrameProbe(id, null); });
            storage.GetOrCreateSafe(GameObjectId.New<FrameProbe>(id => new FrameProbe(id,
                additions => { Thread.Sleep(30); additions.Add(child); }, () => Thread.Sleep(30)))).ThrowIfError();
            storage.GetOrCreateSafe(GameObjectId.New<FrameProbe>(id => new FrameProbe(id, null))).ThrowIfError();
            IGameplayReactionPort system = useGrid ? new GameplayCollisionGridReaction(storage, bag) : new GameplayReaction(storage, bag);
            var end = system.Update(GameplayTestSupport.CreateSystemControll(),
                new GameObjectUpdateInfo(world, new Controll()), new GameObjectCollisionInfo(world));
            Assert.False(end.HasException, end.Exception?.ToString());
            var result = new RayLibWindow(storage, bag).CollectPerformance().Game;
            Assert.True(result.ObjectUpdate.AverageTime >= TimeSpan.FromMilliseconds(10));
            Assert.True(result.Collision.AverageTime >= TimeSpan.FromMilliseconds(10));
            Assert.True(result.Registration.AverageTime >= TimeSpan.FromMilliseconds(10));
        }

        [Fact]
        public async Task ViewAndGameMetricsRemainIndependent()
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            bag.SetEnabled<RenderMetrics.Frame>(true);
            using (bag.GetProfiler<GameMetrics.Frame>()!.TimeMeasure()) { }
            using (var count = bag.GetProfiler<GameMetrics.Objects>()!.CountMeasure()) count.Set(3);
            var input = new Controll();
            var view = new ControllView();
            var window = new TimedWindow(view, bag);
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            var loop = new ViewLoop(new ViewOpen(exceptions, cancellation, window),
                new ViewUpdate(exceptions, cancellation, new NoInput(), window), new ViewClose(exceptions, cancellation, window));
            using var context = new FlowContext().With(world).With(input).With(view).With(new DrawSystem());
            var end = await loop.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            var snapshot = new RayLibWindow(storage, bag).CollectPerformance();
            Assert.Equal(1, snapshot.Game.Frame.SampleCount);
            Assert.Equal(3, snapshot.Game.Objects.Max);
            Assert.True(snapshot.Render.Frame.AverageTime >= TimeSpan.FromMilliseconds(10));
            Assert.True(window.Closed);
            Assert.True(input.Read().Exit);
        }

        private static MainGameplay CreateGameLoop(GameObjectStorage storage, IPerformanceProfilerBag bag, bool useGrid = false)
        {
            IGameplayReactionPort system = useGrid ? new GameplayCollisionGridReaction(storage, bag) : new GameplayReaction(storage, bag);
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            return new MainGameplay(new GameInit(exceptions, cancellation, system),
                new GameUpdate(exceptions, cancellation, system, storage, bag), new GameExit(exceptions, cancellation, system));
        }

        private sealed class FrameProbe(GameObjectId id, Action<List<GameObjectId>>? update, Action? collision = null) : GameObject(id)
        {
            public override float HitRadius => 1;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) => update?.Invoke(additions);
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) => collision?.Invoke();
        }

        private sealed class TimedWindow(ControllView view, IPerformanceProfilerBag bag) : Reaction(), IWindowPort
        {
            public bool Closed { get; private set; }
            public override void ForceResetMemoryState() { }
            public ReactionEnd Open(int targetFPS, int width, int height, string name) => GetEnd();
            public ReactionEnd NextFrame(DrawColor background, DrawSystem draw, WorldData world)
            {
                using var frame = bag.GetProfiler<RenderMetrics.Frame>()?.TimeMeasure() ?? default;
                Thread.Sleep(30);
                view.Write(true);
                return GetEnd();
            }
            public ReactionEnd Close(DrawSystem draw) { Closed = true; return GetEnd(); }
        }
        private sealed class NoInput : Operation, IPlayerControllPort
        {
            public override void ForceResetMemoryState() { }
            public Result UpdateControll(ViewUpdateInfo viewUpdateInfo) => Result.Success;
        }
    }
}
