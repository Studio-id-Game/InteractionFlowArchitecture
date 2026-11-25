using InteractionFlow.Core.Entities.Contexts;
using InteractionFlow.Core.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.SystemFlows;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Builders;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.SystemFlows;
using InteractionFlow.Standard.Builders;
using InteractionFlow.Standard.ConsoleSystem.Externals;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class GridGameSystemReactionTests
    {
        private static readonly WorldData world = new(new(200, 200), new(0.5f, 0.5f), 0.1f);

        [Fact]
        public void MatchesReferenceOrderAcrossBoundariesAndOutsideGrid()
        {
            Vector2[] positions = [new(-111, 0), new(-109, 0), new(-110, 0),
                new(529, 0), new(531, 0), new(530, 0), new(-0.1f, -0.1f),
                new(0.1f, 0.1f), new(9.9f, 0), new(10.1f, 0), new(1000, 1000), new(1001, 1001)];
            var radii = new float[positions.Length];
            Array.Fill(radii, 5);
            Assert.Equal(Run(false, positions, radii), Run(true, positions, radii));
        }

        [Theory]
        [InlineData(1, false)]
        [InlineData(42, false)]
        [InlineData(123, true)]
        public void MatchesReferenceForMovingObjectsAndMixedRadii(int seed, bool dense)
        {
            var random = new Random(seed);
            var positions = new Vector2[200];
            var radii = new float[positions.Length];
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] = dense ? new(random.NextSingle(), random.NextSingle()) :
                    new(random.NextSingle() * 1000 - 250, random.NextSingle() * 1000 - 250);
                radii[i] = i == 0 ? 35 : random.NextSingle() * 5;
            }
            Assert.Equal(Run(false, positions, radii), Run(true, positions, radii));
        }

        [Fact]
        public void FallsBackForUnsupportedRadius()
        {
            Vector2[] positions = [Vector2.Zero, Vector2.One, new(1000, 1000)];
            float[] radii = [-5, 5, float.PositiveInfinity];
            Assert.Equal(Run(false, positions, radii), Run(true, positions, radii));
        }

        [Fact]
        public async Task GridProfileResolvesThroughExistingGameLoop()
        {
            var builder = new ScopeBuilder();
            builder.Apply(new GridGameplayProfile()).Apply(new SharedProfile())
                .UseFunction<IExceptionPort<Exception>, ConsoleExceptionHandling>()
                .UseFunction<ICancellationPort, ConsoleCancellationHandling>();
            using var scope = builder.BuildScope();
            using var init = scope.BuildSystemFlow<InitSystemFlow, FlowContext>();
            using var game = scope.BuildSystemFlow<GameLoop, IFlowContext>();
            using var context = new FlowContext();
            var initialized = await init.ExecuteAsync(context);
            Assert.False(initialized.HasException, initialized.Exception?.ToString());
            Assert.Equal(RenderingPerformanceData.ProfileMode.Frame,
                context.GetRequired<RenderingPerformanceData>().GetProfileMode());
            Assert.Equal(default, context.GetRequired<RenderingPerformanceData>().GetSnapshot());
            var gameTask = game.ExecuteAsync(context);
            context.GetRequired<Controll>().Write(default, false, false, false, true);
            var end = await gameTask.WaitAsync(TimeSpan.FromSeconds(3), TestContext.Current.CancellationToken);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.True(context.GetRequired<ControllView>().Read().Close);
            Assert.True(context.GetRequired<PerformanceData>().GetSnapshot().CollisionTime > TimeSpan.Zero);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void PreservesDeferredSpawnsAndDiscardsRequestsOnFailure(bool fail)
        {
            using var storage = new GameObjectStorage();
            var events = new List<(int, int)>();
            Probe? child = null;
            var childId = GameObjectId.New<Probe>(id => child = new Probe(id, 2, 5, events));
            var parentId = GameObjectId.New<Probe>(id => new Probe(id, 1, 5, events)
            {
                Updating = additions =>
                {
                    additions.Add(childId);
                    if (fail)
                        throw new InvalidOperationException("Expected update failure.");
                }
            });
            var parent = (Probe)storage.GetOrCreateSafe(parentId).Value!;
            var system = new GridGameSystemReaction(storage);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var performance = new PerformanceData();

            var end = system.Update(info, new GameObjectCollisionInfo(world), performance);

            Assert.Equal(fail, end.HasException);
            Assert.Empty(events);
            Assert.Equal(fail ? 1 : 2, storage.GetCountSafe());
            if (fail)
            {
                Assert.Null(child);
                Assert.Equal(TimeSpan.Zero, performance.GetSnapshot().CollisionTime);
                Assert.Equal(TimeSpan.Zero, performance.GetSnapshot().ObjectRegistrationTime);
            }
            else
            {
                Assert.NotNull(child);
                Assert.Equal(GameObjectLifeTime.Awaik, child.State);
            }

            parent.Updating = null;
            end = system.Update(info, new GameObjectCollisionInfo(world), performance);
            Assert.False(end.HasException, end.Exception?.ToString());
            Assert.Equal(fail ? 1 : 2, storage.GetCountSafe());
            if (!fail)
                Assert.Equal([(1, 2), (2, 1)], events);
        }

        private static List<(int, int)> Run(bool grid, Vector2[] positions, float[] radii)
        {
            using var storage = new GameObjectStorage();
            var events = new List<(int, int)>();
            for (int i = 0; i < positions.Length; i++)
            {
                var index = i;
                var id = GameObjectId.New<Probe>(id => new Probe(id, index, radii[index], events)
                {
                    Position = positions[index]
                });
                storage.GetOrCreateSafe(id).ThrowIfError();
            }
            IGameSystemReactionPort system = grid ? new GridGameSystemReaction(storage) : new GameSystemReaction(storage);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var performance = new PerformanceData();
            for (int frame = 0; frame < 3; frame++)
            {
                var end = system.Update(info, new GameObjectCollisionInfo(world), performance);
                Assert.False(end.HasException, end.Exception?.ToString());
                Assert.True(performance.GetSnapshot().CollisionTime > TimeSpan.Zero);
                if (frame == 1)
                    system.ForceResetMemoryState();
            }
            return events;
        }

        private sealed class Probe(GameObjectId id, int index, float radius, List<(int, int)> events) : GameObject(id)
        {
            public int Index => index;
            public Action<List<GameObjectId>>? Updating { get; set; }
            public override float HitRadius => radius;
            public override bool ShouldRemove => index % 7 == 0;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
            {
                Position += new Vector2(index % 2 == 0 ? 0.1f : -0.1f, 0);
                Updating?.Invoke(additions);
            }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
                => events.Add((index, ((Probe)other).Index));
        }
    }
}
