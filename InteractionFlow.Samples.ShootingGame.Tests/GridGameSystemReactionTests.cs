using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.ExternalPorts;
using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Externals;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Externals;
using System;
using System.Collections.Generic;
using System.Numerics;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class GridGameSystemReactionTests
    {
        // Profile構築と生成要求はObjectGenerationTests、計測はPerformanceDataTestsに集約する。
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
            var bag = new PerformanceProfilerBagNull();
            ISystemReactionPort system = grid ? new GameplayCollisionGridReaction(storage, bag) : new GameplayReaction(storage, bag);
            var info = new GameObjectUpdateInfo(world, new Controll());
            var systemControll = GameplayTestSupport.CreateSystemControll();

            for (int frame = 0; frame < 3; frame++)
            {
                var end = system.Update(systemControll, info, new GameObjectCollisionInfo(world));
                Assert.False(end.HasException, end.Exception?.ToString());
                if (frame == 1)
                    system.ForceResetMemoryState();
            }
            return events;
        }

        private sealed class Probe(GameObjectId id, int index, float radius, List<(int, int)> events) : GameObject(id)
        {
            public int Index => index;
            public override float HitRadius => radius;
            protected override bool ShouldRemove => index % 7 == 0;
            protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
            {
                Position += new Vector2(index % 2 == 0 ? 0.1f : -0.1f, 0);
            }
            protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
                => events.Add((index, ((Probe)other).Index));
        }
    }
}
