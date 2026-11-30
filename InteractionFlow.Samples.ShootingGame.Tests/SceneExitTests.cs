using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Core.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Interactions;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.Externals;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class SceneExitTests
    {
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.5f), 0.01f);

        [Theory]
        [InlineData(GameObjectLifeTime.Awaik)]
        [InlineData(GameObjectLifeTime.Living)]
        [InlineData(GameObjectLifeTime.Destroy)]
        public void ExitDiscardsRequestsUntilLogicalRemovalAndDefersStorageRemovalUntilDraw(GameObjectLifeTime state)
        {
            using var storage = new GameObjectStorage();
            var bag = new TestProfilerBag();
            bag.EnableGame();
            var reaction = new SceneReaction(storage, bag);
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var info = new GameObjectUpdateInfo(world, new Controll());
            var parent = Register(storage);
            if (state != GameObjectLifeTime.Awaik)
                parent.Update(info, []);
            if (state == GameObjectLifeTime.Destroy)
            {
                parent.DestroyingTimer.MaxTime = 1;
                parent.LivingTimer.MaxTime = 0;
                parent.Update(info, []);
            }
            Assert.Equal(state, parent.State);

            var childCreated = false;
            var child = GameObjectId.New(id =>
            {
                childCreated = true;
                return new SceneProbe(id);
            });
            parent.Request = additions => additions.Add(child);

            Assert.False(reaction.Exit(systemControll).HasException);
            Assert.True(systemControll.IsExiting);
            Assert.False(systemControll.IsExitCompleted);
            CompleteExit(reaction, info, systemControll);

            Assert.Equal(GameObjectLifeTime.Removed, parent.State);
            Assert.False(childCreated);
            Assert.Equal(1, parent.RemoveCount);
            Assert.Equal(0, reaction.CollisionCalls);
            var snapshot = new RayLibWindow(storage, bag).CollectPerformance().Game;
            Assert.Equal(0, snapshot.Collision.SampleCount);
            Assert.Equal(0, snapshot.Registration.SampleCount);

            // Game側の終了完了後も、Drawの追従まではStorageが保持する。
            Assert.False(parent.IsCompletelyRemoved);
            Assert.Equal(1, storage.GetCountSafe());
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            using (new DrawSystem().EnterRendering(objects)) { }
            Assert.True(parent.IsCompletelyRemoved);

            var nextReaction = new SceneReaction(storage, bag);
            Assert.False(nextReaction.Update(GameplayTestSupport.CreateSystemControll(), info, new(world)).HasException);
            Assert.Equal(0, storage.GetCountSafe());
        }

        [Fact]
        public void ExitOnlyUpdatesTheCapturedSceneObjects()
        {
            using var storage = new GameObjectStorage();
            var reaction = new SceneReaction(storage, new PerformanceProfilerBagNull());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            var parent = Register(storage);
            var persistentId = GameObjectId.New(id => new PersistentProbe(id));
            var persistent = (PersistentProbe)storage.GetOrCreateSafe(persistentId).Value!;
            Assert.False(reaction.Exit(systemControll).HasException);
            var later = Register(storage);

            CompleteExit(reaction, new(world, new Controll()), systemControll);

            Assert.Equal(GameObjectLifeTime.Removed, parent.State);
            Assert.Equal(GameObjectLifeTime.Awaik, later.State);
            Assert.Equal(GameObjectLifeTime.Awaik, persistent.State);
        }

        [Fact]
        public void InitResumesNormalUpdatesAndRegistration()
        {
            using var storage = new GameObjectStorage();
            var reaction = new SceneReaction(storage, new PerformanceProfilerBagNull());
            var systemControll = GameplayTestSupport.CreateSystemControll();
            Assert.False(reaction.Init(systemControll).HasException);
            Assert.False(reaction.Exit(systemControll).HasException);
            var info = new GameObjectUpdateInfo(world, new Controll());
            CompleteExit(reaction, info, systemControll);

            Assert.False(reaction.Init(systemControll).HasException);
            Assert.False(systemControll.IsExiting);
            Assert.False(systemControll.IsExitCompleted);
            var childCreated = false;
            var child = GameObjectId.New(id =>
            {
                childCreated = true;
                return new SceneProbe(id);
            });
            reaction.InitialObject!.Request = additions => additions.Add(child);
            Assert.False(reaction.Update(systemControll, info, new(world)).HasException);
            Assert.True(childCreated);
            Assert.Equal(1, reaction.CollisionCalls);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task FlowWaitsForExitAndPreservesItsChosenDestination(bool useMenu)
        {
            using var storage = new GameObjectStorage();
            var bag = new PerformanceProfilerBagNull();
            var reaction = new SceneReaction(storage, bag);
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            ISystemFlow<IFlowContext> flow = useMenu
                ? new StartMenu(new MenuInit(exceptions, cancellation, reaction),
                    new MenuUpdate(exceptions, cancellation, reaction, storage, bag), new MenuExit(exceptions, cancellation, reaction))
                : new MainGameplay(new GameInit(exceptions, cancellation, reaction),
                    new GameUpdate(exceptions, cancellation, reaction, storage, bag), new GameExit(exceptions, cancellation, reaction));
            var timer = new GameSystemTimer();
            var systemControll = new GameSystemControll(timer);
            // 通常なら10秒待つ設定でも、終了更新はフレーム間隔を待たずに完了する。
            var exitWorld = new WorldData(world.Size, world.Pivot, 10f);
            using var context = new FlowContext().With(exitWorld).With(new Controll()).With(systemControll);
            timer.Start();
            var run = flow.ExecuteAsync(context);
            try
            {
                var end = await run.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
                Assert.False(end.HasException, end.Exception?.ToString());
                Assert.True(systemControll.IsExitCompleted);
                Assert.Equal(GameObjectLifeTime.Removed, reaction.InitialObject!.State);
                Assert.Equal(1, reaction.InitialObject.RemoveCount);
                Assert.Equal(GameSystemControll.GameScene.GameOver, systemControll.NextScene);
            }
            finally
            {
                if (!run.IsCompleted)
                {
                    context.Cancellation.Cancel();
                    await run.WaitAsync(TimeSpan.FromSeconds(1), TestContext.Current.CancellationToken);
                }
                timer.Stop();
            }
        }

        private static void CompleteExit(SceneReaction reaction, GameObjectUpdateInfo info, GameSystemControll systemControll)
        {
            // 回帰時にもテスト自身が無限ループしないよう、終了更新の回数を制限する。
            for (int frame = 0; frame < 4 && !systemControll.IsExitCompleted; frame++)
                Assert.False(reaction.Update(systemControll, info, new(world)).HasException);
            Assert.True(systemControll.IsExitCompleted);
        }

        private static SceneProbe Register(IGameObjectStorage storage)
        {
            var id = GameObjectId.New(key => new SceneProbe(key));
            return (SceneProbe)storage.GetOrCreateSafe(id).Value!;
        }

        private sealed class SceneReaction(IGameObjectStorage storage, IPerformanceProfilerBag bag)
            : SystemRectionBase(storage, bag), IGameplayReactionPort, IStartMenuReactionPort
        {
            public SceneProbe? InitialObject { get; private set; }
            public int CollisionCalls { get; private set; }
            public override string SystemName => "Scene exit test";

            public override Result CreateInitObjects(IGameObjectStorage storage, GameSystemControll systemControll)
            {
                InitialObject = Register(storage);
                InitialObject.Removing = () => systemControll.SetNextScene(GameSystemControll.GameScene.StartMenu);
                systemControll.SetNextScene(GameSystemControll.GameScene.GameOver);
                return Result.Success;
            }

            protected override Result Collision(List<GameObject> objects, GameObjectCollisionInfo info)
            {
                CollisionCalls++;
                return Result.Success;
            }
        }

        private sealed class SceneProbe(GameObjectId id) : SceneObejct(id)
        {
            public override float HitRadius => 1;
            public Action<List<GameObjectId>>? Request { get; set; }
            public Action? Removing { get; set; }
            public int RemoveCount { get; private set; }
            protected override void OnCreate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Request?.Invoke(additions);
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Request?.Invoke(additions);
            protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions) => Request?.Invoke(additions);
            protected override void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions)
            {
                RemoveCount++;
                Removing?.Invoke();
                Request?.Invoke(additions);
            }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) { }
        }

        private sealed class PersistentProbe(GameObjectId id) : GameObject(id)
        {
            public override float HitRadius => 1;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) { }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) { }
        }
    }
}
