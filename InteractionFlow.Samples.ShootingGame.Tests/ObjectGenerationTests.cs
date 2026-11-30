using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Profiling.Builders;
using Microsoft.Extensions.DependencyInjection;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class ObjectGenerationTests
    {
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.5f), 0.1f);

        [Fact]
        // 入力元への書き込みは、明示的な更新まで現在のスナップショットに反映しない。
        public void InputSnapshotsChangeOnlyWhenExplicitlyRefreshed()
        {
            var input = new Controll();
            input.Write(Vector2.UnitX, true, false, false, false);
            var info = new GameObjectUpdateInfo(world, input);
            Assert.Equal(Controll.Snapshot.None, info.Input);

            info.UpdateControll();
            var snapshot = info.Input;
            Assert.Equal(Vector2.UnitX, snapshot.Move);
            Assert.True(snapshot.Action1);

            // 移動と射撃は継続入力なので、読み取っても解除されない。
            info.UpdateControll();
            Assert.Equal(snapshot, info.Input);
            snapshot = info.Input;

            input.Write(Vector2.UnitY, false, true, true, true);
            Assert.Equal(snapshot, info.Input);
            info.UpdateControll();
            // 保存した値は、入力元の書き込みや次のスナップショット更新から独立している。
            Assert.Equal(new Controll.Snapshot(Vector2.UnitX, true, false, false, false), snapshot);
            Assert.Equal(Vector2.UnitY, info.Input.Move);
            Assert.False(info.Input.Action1);
            Assert.True(info.Input.Action2);
            Assert.True(info.Input.Menu);
            Assert.True(info.Input.Exit);
            var singleActionSnapshot = info.Input;

            // 単発の操作だけを消費し、移動は次の書き込みまで保持する。
            info.UpdateControll();
            Assert.Equal(Vector2.UnitY, info.Input.Move);
            Assert.False(info.Input.Action1);
            Assert.False(info.Input.Action2);
            Assert.False(info.Input.Menu);
            Assert.False(info.Input.Exit);
            Assert.Equal(new Controll.Snapshot(Vector2.UnitY, false, true, true, true), singleActionSnapshot);

            input.Write(default, false, false, false, false);
            Assert.Equal(Vector2.UnitY, info.Input.Move);
            info.UpdateControll();
            Assert.Equal(Controll.Snapshot.None, info.Input);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        // 生成要求の登録順序と次フレームからの参加は、両方の衝突判定方式で共通の契約。
        public void NewObjectsAreRegisteredAfterCollisionsAndUpdatedNextFrame(bool useGrid)
        {
            using var storage = new GameObjectStorage();
            var system = CreateReaction(storage, useGrid);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var events = new List<string>();
            Probe? child = null;
            var childId = GameObjectId.New<Probe>(id =>
            {
                events.Add("create-child");
                child = new Probe(id);
                child.Updating = (_, _) => events.Add("update-child");
                child.Colliding = _ => events.Add("collide-child");
                return child;
            });
            var requested = false;
            Register(storage, new ProbeIdFactory((_, additions) =>
            {
                if (!requested)
                {
                    additions.Add(childId);
                    requested = true;
                }
            }));
            var witness = Register(storage, new ProbeIdFactory());
            witness.Colliding = _ => events.Add("collision");

            RunFrame(system, systemControll, info);
            Assert.NotNull(child);
            Assert.Equal(3, storage.GetCountSafe());
            Assert.Equal(GameObjectLifeTime.Awaik, child.State);
            Assert.Contains("collision", events);
            Assert.True(events.IndexOf("collision") < events.IndexOf("create-child"));
            Assert.DoesNotContain("update-child", events);
            Assert.DoesNotContain("collide-child", events);

            RunFrame(system, systemControll, info);
            Assert.Equal(GameObjectLifeTime.Living, child.State);
            Assert.Contains("update-child", events);
            Assert.Contains("collide-child", events);
            Assert.Equal(3, storage.GetCountSafe());
        }

        [Fact]
        public void AllObjectsAndFramesReuseTheSameAdditionsBuffer()
        {
            using var storage = new GameObjectStorage();
            var system = new GameplayReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            List<GameObjectId>? buffer = null;
            var frames = 0;
            Register(storage, new ProbeIdFactory((_, additions) =>
            {
                if (buffer is null) buffer = additions;
                else Assert.Same(buffer, additions);
                Assert.Empty(additions);
                if (frames++ == 0)
                    additions.Add(GameObjectId.New<Probe>(id => new Probe(id)));
            }));
            Register(storage, new ProbeIdFactory((_, additions) => Assert.Same(buffer, additions)));

            RunFrame(system, systemControll, info);
            Assert.NotNull(buffer);
            Assert.Empty(buffer);
            RunFrame(system, systemControll, info);
            Assert.Empty(buffer);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            Assert.Equal(3, objects.Count);
        }

        [Theory]
        [InlineData(GameObjectLifeTime.Awaik)]
        [InlineData(GameObjectLifeTime.Destroy)]
        [InlineData(GameObjectLifeTime.Remove)]
        // 中間状態への到達待ちではなく、対象のコールバックから追加要求できることを検証する。
        public void LifecycleCallbacksCanRequestObjects(GameObjectLifeTime state)
        {
            using var storage = new GameObjectStorage();
            var system = new GameplayReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var parent = Register(storage, new ProbeIdFactory());
            var callbackCount = 0;
            Action<List<GameObjectId>> request = additions =>
            {
                Assert.Equal(state, parent.State);
                callbackCount++;
                additions.Add(GameObjectId.New<Probe>(id => new Probe(id)));
            };

            switch (state)
            {
                case GameObjectLifeTime.Awaik:
                    parent.Creating = request;
                    break;
                case GameObjectLifeTime.Destroy:
                    // 破壊期間を設け、削除へ直行せずOnDestroyを実行できる状態にする。
                    parent.DestroyingTimer.MaxTime = world.DeltaSeconds;
                    RunFrame(system, systemControll, info);
                    parent.LivingTimer.MaxTime = 0;
                    RunFrame(system, systemControll, info);
                    Assert.Equal(GameObjectLifeTime.Destroy, parent.State);
                    parent.Destroying = request;
                    break;
                case GameObjectLifeTime.Remove:
                    // Removeは同じ更新内で通過するため、遷移前にOnRemoveの検証を設定する。
                    RunFrame(system, systemControll, info);
                    parent.LivingTimer.MaxTime = 0;
                    parent.Removing = request;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(state));
            }

            RunFrame(system, systemControll, info);
            Assert.Equal(1, callbackCount);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            Assert.Equal(2, objects.Count);
            Assert.Contains(objects, obj => !ReferenceEquals(obj, parent) && obj.State == GameObjectLifeTime.Awaik);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        // 失敗したフレームの追加要求を、次の正常な更新へ持ち越さないことを両方式で確認する。
        public void FailedUpdatesDiscardPendingRequests(bool useGrid)
        {
            using var storage = new GameObjectStorage();
            var system = CreateReaction(storage, useGrid);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var created = false;
            var parent = Register(storage, new ProbeIdFactory((_, additions) =>
            {
                additions.Add(GameObjectId.New<Probe>(id =>
                {
                    created = true;
                    return new Probe(id);
                }));
                throw new InvalidOperationException("Update failed.");
            }));

            var end = system.Update(systemControll, info, new GameObjectCollisionInfo(world));
            Assert.True(end.HasException);
            Assert.False(created);
            Assert.Equal(1, storage.GetCountSafe());
            parent.Updating = (_, additions) => Assert.Empty(additions);
            RunFrame(system, systemControll, info);
            Assert.False(created);
            Assert.Equal(1, storage.GetCountSafe());
        }

        [Fact]
        public void PlayerMovesAndRequestsBulletsFromTheFrameInput()
        {
            using var storage = new GameObjectStorage();
            var id = GameObjectId.New<Player>(id => new Player(id));
            var player = Assert.IsType<Player>(storage.GetOrCreateSafe(id).Value);
            var system = new GameplayReaction(storage, new PerformanceProfilerBagNull());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var input = new Controll();
            var info = new GameObjectUpdateInfo(world, input);
            // Complete creation and advance the living timer before testing a ready shot.
            RunFrame(system, systemControll, info);
            RunFrame(system, systemControll, info);
            input.Write(Vector2.UnitX, true, false, false, false);

            RunFrame(system, systemControll, info);
            Assert.Equal(new Vector2(10, 0), player.Position);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            var bullets = objects.FindAll(obj => obj is PlayerBullet);
            Assert.Equal(2, bullets.Count);
            Assert.All(bullets, obj => Assert.Equal(GameObjectLifeTime.Awaik, obj.State));
            Assert.Contains(bullets, obj => obj.Position == new Vector2(15, 2));
            Assert.Contains(bullets, obj => obj.Position == new Vector2(5, 2));

            // 次フレームでは移動と射撃を明示的に解除し、既存の弾の更新を確認する。
            input.Write(default, false, false, false, false);
            RunFrame(system, systemControll, info);
            Assert.Equal(new Vector2(10, 0), player.Position);
            Assert.All(bullets, obj => Assert.Equal(new Vector2(obj.Position.X, 22), obj.Position));
            storage.GetObjectsSafe(objects);
            Assert.Equal(3, objects.Count);
        }

        [Fact]
        public async Task GameLoopPreservesExitQueuedBeforeStartup()
        {
            using var storage = new GameObjectStorage();
            var system = new GameplayReaction(storage, new PerformanceProfilerBagNull());
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            var loop = new MainGameplay(new GameInit(exceptions, cancellation, system),
                new GameUpdate(exceptions, cancellation, system, storage, new PerformanceProfilerBagNull()),
                new GameExit(exceptions, cancellation, system));
            var input = new Controll();
            var view = new ControllView();
            using var context = new FlowContext().With(world).With(input).With(view)
                .With(GameplayTestSupport.CreateSystemControll());
            input.Write(default, false, false, false, true);

            var end = await loop.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
        }

        [Theory]
        [InlineData(false, true)]
        [InlineData(true, false)]
        // 通常版とグリッド版のProfile構築テストを集約し、従来のNull／実バッグの条件も維持する。
        public async Task ProfilesResolveGameLoopAndCreateInitialObjects(bool useGrid, bool useNullProfiler)
        {
            var builder = new ScopeBuilder();
            if (useGrid) builder.Apply(new GridGameplayProfile());
            else builder.Apply(new GameplayProfile());
            builder.Apply(new SharedProfile()).Apply(new ProfilingProfile(useNullProfiler))
                .UseFunction<IExceptionPort<Exception>, ConsoleExceptionHandling>()
                .UseFunction<ICancellationPort, ConsoleCancellationHandling>();
            using var scope = builder.BuildScope();
            using var init = scope.BuildSystemFlow<InitSystemFlow, FlowContext>();
            using var game = scope.BuildSystemFlow<MainGameplay, IFlowContext>();
            using var context = new FlowContext();
            var initialized = await init.ExecuteAsync(context);
            Assert.False(initialized.HasException, initialized.Exception?.ToString());
            var storage = scope.GetRequiredService<IGameObjectStorage>();
            // 共通Initでは配置せず、MainGameplay内のGameInitが初期オブジェクトを構成する。
            Assert.Equal(0, storage.GetCountSafe());
            context.With(GameplayTestSupport.CreateSystemControll());
            // 開始前のExit保持は専用テストで確認し、ここでは構築したループを開始してから終了させる。
            var run = game.ExecuteAsync(context);
            context.GetRequired<Controll>().Write(default, false, false, false, true);
            var end = await run.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            Assert.Equal(2, objects.Count);
            Assert.Single(objects, obj => obj is Player);
            Assert.Single(objects, obj => obj is Enemy);
        }

        private static ISystemReactionPort CreateReaction(GameObjectStorage storage, bool useGrid)
        {
            var bag = new PerformanceProfilerBagNull();
            return useGrid ? new GameplayCollisionGridReaction(storage, bag) : new GameplayReaction(storage, bag);
        }

        private static void RunFrame(ISystemReactionPort system, GameSystemControll systemControll, GameObjectUpdateInfo info)
        {
            info.UpdateControll();
            var end = system.Update(systemControll, info, new GameObjectCollisionInfo(info.World));
            Assert.False(end.HasException, end.Exception?.ToString());
        }

        private static Probe Register(GameObjectStorage storage, ProbeIdFactory factory)
        {
            var id = GameObjectId.New<Probe>(id => new Probe(id) { Updating = factory.Updating });
            return Assert.IsType<Probe>(storage.GetOrCreateSafe(id).Value);
        }

        private sealed record ProbeIdFactory(Action<GameObjectUpdateInfo, List<GameObjectId>>? Updating = null);

        private sealed class Probe(GameObjectId id) : GameObject(id)
        {
            public override float HitRadius => 1;
            public Action<GameObjectUpdateInfo, List<GameObjectId>>? Updating { get; set; }
            public Action<GameObject>? Colliding { get; set; }
            public Action<List<GameObjectId>>? Creating { get; set; }
            public Action<List<GameObjectId>>? Destroying { get; set; }
            public Action<List<GameObjectId>>? Removing { get; set; }
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Updating?.Invoke(info, additions);
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) => Colliding?.Invoke(other);
            protected override void OnCreate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Creating?.Invoke(additions);
            protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions) => Destroying?.Invoke(additions);
            protected override void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions) => Removing?.Invoke(additions);
        }
    }
}
