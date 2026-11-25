using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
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
        public void InputIsConsumedOnlyWhenExplicitlyRefreshed()
        {
            var input = new Controll();
            input.Write(Vector2.UnitX, true, false, false, false);
            var info = new GameObjectUpdateInfo(world, input);
            Assert.Same(ControllData.None, info.Controll);

            info.UpdateControll();
            var snapshot = info.Controll;
            Assert.Equal(Vector2.UnitX, snapshot.Move);
            Assert.True(snapshot.Action1);

            input.Write(Vector2.UnitY, false, true, false, true);
            Assert.Same(snapshot, info.Controll);
            info.UpdateControll();
            Assert.Equal(Vector2.UnitY, info.Controll.Move);
            Assert.False(info.Controll.Action1);
            Assert.True(info.Controll.Action2);
            Assert.True(info.Controll.Exit);

            info.UpdateControll();
            Assert.Equal(ControllData.None, info.Controll);
        }

        [Fact]
        public void NewObjectsAreRegisteredAfterCollisionsAndUpdatedNextFrame()
        {
            using var storage = new GameObjectStorage();
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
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

            RunFrame(system, info);
            Assert.NotNull(child);
            Assert.Equal(GameObjectLifeTime.Awaik, child.State);
            Assert.Contains("collision", events);
            Assert.True(events.IndexOf("collision") < events.IndexOf("create-child"));
            Assert.DoesNotContain("update-child", events);
            Assert.DoesNotContain("collide-child", events);

            RunFrame(system, info);
            Assert.Equal(GameObjectLifeTime.Living, child.State);
            Assert.Contains("update-child", events);
            Assert.Contains("collide-child", events);
        }

        [Fact]
        public void AllObjectsAndFramesReuseTheSameAdditionsBuffer()
        {
            using var storage = new GameObjectStorage();
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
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

            RunFrame(system, info);
            Assert.NotNull(buffer);
            Assert.Empty(buffer);
            RunFrame(system, info);
            Assert.Empty(buffer);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            Assert.Equal(3, objects.Count);
        }

        [Theory]
        [InlineData(GameObjectLifeTime.Awaik)]
        [InlineData(GameObjectLifeTime.Destroy)]
        [InlineData(GameObjectLifeTime.Remove)]
        public void LifecycleCallbacksCanRequestObjects(GameObjectLifeTime state)
        {
            using var storage = new GameObjectStorage();
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
            var parent = Register(storage, new ProbeIdFactory());
            parent.AdvanceTo(state, info);
            Action<List<GameObjectId>> request = additions =>
                additions.Add(GameObjectId.New<Probe>(id => new Probe(id)));
            parent.Creating = request;
            parent.Destroying = request;
            parent.Removing = request;

            RunFrame(system, info);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            Assert.Equal(2, objects.Count);
            Assert.Contains(objects, obj => !ReferenceEquals(obj, parent) && obj.State == GameObjectLifeTime.Awaik);
        }

        [Fact]
        public void FailedUpdatesDiscardPendingRequests()
        {
            using var storage = new GameObjectStorage();
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var info = new GameObjectUpdateInfo(world, new Controll());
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

            var end = system.Update(info, new GameObjectCollisionInfo(world));
            Assert.True(end.HasException);
            Assert.False(created);
            parent.Updating = (_, additions) => Assert.Empty(additions);
            RunFrame(system, info);
            Assert.False(created);
        }

        [Fact]
        public void PlayerMovesAndRequestsBulletsFromTheFrameInput()
        {
            using var storage = new GameObjectStorage();
            var id = GameObjectId.New<Player>(id => new Player(id));
            var player = Assert.IsType<Player>(storage.GetOrCreateSafe(id).Value);
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var input = new Controll();
            var info = new GameObjectUpdateInfo(world, input);
            // Complete creation and advance the living timer before testing a ready shot.
            RunFrame(system, info);
            RunFrame(system, info);
            input.Write(Vector2.UnitX, true, false, false, false);

            RunFrame(system, info);
            Assert.Equal(new Vector2(10, 0), player.Position);
            var objects = new List<GameObject>();
            storage.GetObjectsSafe(objects);
            var bullets = objects.FindAll(obj => obj is PlayerBullet);
            Assert.Equal(2, bullets.Count);
            Assert.All(bullets, obj => Assert.Equal(GameObjectLifeTime.Awaik, obj.State));
            Assert.Contains(bullets, obj => obj.Position == new Vector2(15, 2));
            Assert.Contains(bullets, obj => obj.Position == new Vector2(5, 2));

            RunFrame(system, info);
            Assert.Equal(new Vector2(10, 0), player.Position);
            Assert.All(bullets, obj => Assert.Equal(new Vector2(obj.Position.X, 22), obj.Position));
            storage.GetObjectsSafe(objects);
            Assert.Equal(3, objects.Count);
        }

        [Fact]
        public async Task GameLoopPreservesExitQueuedBeforeStartup()
        {
            using var storage = new GameObjectStorage();
            var system = new GameSystemReaction(storage, new PerformanceProfilerBagNull());
            var exceptions = new ConsoleExceptionHandling();
            var cancellation = new ConsoleCancellationHandling();
            var loop = new GameLoop(new GameUpdate(exceptions, cancellation, system, storage, new PerformanceProfilerBagNull()),
                new GameExit(exceptions, cancellation, system));
            var input = new Controll();
            var view = new ControllView();
            using var context = new FlowContext().With(world).With(input).With(view);
            input.Write(default, false, false, false, true);

            var end = await loop.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(view.Read().Close);
        }

        [Fact]
        public async Task ProfilesResolveGameLoopWithoutPlayerReaction()
        {
            var builder = new ScopeBuilder();
            builder.Apply(new GameplayProfile()).Apply(new SharedProfile()).Apply(new ProfilingProfile(useNullProfiler: true))
                .UseFunction<IExceptionPort<Exception>, ConsoleExceptionHandling>()
                .UseFunction<ICancellationPort, ConsoleCancellationHandling>();
            using var scope = builder.BuildScope();
            using var init = scope.BuildSystemFlow<InitSystemFlow, FlowContext>();
            using var game = scope.BuildSystemFlow<GameLoop, IFlowContext>();
            using var context = new FlowContext();
            var initialized = await init.ExecuteAsync(context);
            Assert.False(initialized.HasException, initialized.Exception?.ToString());
            Assert.Equal(2, scope.GetRequiredService<IGameObjectStorage>().GetCountSafe());
            context.GetRequired<Controll>().Write(default, false, false, false, true);

            var end = await game.ExecuteAsync(context).WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(context.GetRequired<ControllView>().Read().Close);
        }

        private static void RunFrame(GameSystemReaction system, GameObjectUpdateInfo info)
        {
            info.UpdateControll();
            var end = system.Update(info, new GameObjectCollisionInfo(info.World));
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
            public void AdvanceTo(GameObjectLifeTime target, GameObjectUpdateInfo info)
            {
                var additions = new List<GameObjectId>();
                while (State != target)
                {
                    if (State == GameObjectLifeTime.Living)
                        LivingTimer.MaxTime = 0;
                    Update(info, additions);
                }
            }
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Updating?.Invoke(info, additions);
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other) => Colliding?.Invoke(other);
            protected override void OnCreate(GameObjectUpdateInfo info, List<GameObjectId> additions) => Creating?.Invoke(additions);
            protected override void OnDestroy(GameObjectUpdateInfo info, List<GameObjectId> additions) => Destroying?.Invoke(additions);
            protected override void OnRemove(GameObjectUpdateInfo info, List<GameObjectId> additions) => Removing?.Invoke(additions);
        }
    }
}
