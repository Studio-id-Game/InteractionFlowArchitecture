using InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;
using Xunit;

namespace InteractionFlow.Samples.ShootingGame.Tests
{
    public sealed class EnemyDrawingTests
    {
        [Fact]
        public void ReplaysNormalDrawingAndRefreshesChangedRadius()
        {
            var enemy = Create();
            var writer = new RecordingWriter();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            var first = Assert.Single(writer.Shapes);
            Assert.Equal(new DrawStyleId("Enemy"), first.Style);
            Assert.Equal(5, first.Shape.CircleRadius);
            writer.Shapes.Clear();
            enemy.Position = new(30, 40);
            enemy.Emit(writer, GameObjectLifeTime.Living);
            Assert.Equal(first, Assert.Single(writer.Shapes));

            enemy.Radius = 7;
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            Assert.Equal(7, Assert.Single(writer.Shapes).Shape.CircleRadius);
        }

        [Fact]
        public void DamageAnimationUpdatesAndReturningToNormalDropsOverlay()
        {
            var enemy = Create();
            var writer = new RecordingWriter();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            Assert.True(enemy.Damage(1));
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            Assert.Equal(2, writer.Shapes.Count);
            Assert.Equal(new DrawStyleId("Enemy_Damage"), writer.Shapes[0].Style);
            var overlayRadius = writer.Shapes[1].Shape.CircleRadius;
            Assert.True(overlayRadius > 0);

            enemy.DamagingTimer.Update(0.005f);
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            Assert.Equal(2, writer.Shapes.Count);
            Assert.True(writer.Shapes[1].Shape.CircleRadius < overlayRadius);

            enemy.DamagingTimer.Reset();
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Living);
            var normal = Assert.Single(writer.Shapes);
            Assert.Equal(new DrawStyleId("Enemy"), normal.Style);
            Assert.Equal(5, normal.Shape.CircleRadius);
        }

        [Fact]
        public void DestroyAnimationOverridesDamageAndUpdatesToZeroRadius()
        {
            var enemy = Create();
            var writer = new RecordingWriter();
            Assert.True(enemy.Damage(1));
            enemy.DestroyingTimer.Update(0.25f);
            enemy.Emit(writer, GameObjectLifeTime.Destroy);
            var first = Assert.Single(writer.Shapes);
            Assert.Equal(new DrawStyleId("Enemy_Destroy"), first.Style);
            Assert.Equal(DrawMode.Additive, first.Shape.BlendMode);

            enemy.DestroyingTimer.Update(0.25f);
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Destroy);
            Assert.True(Assert.Single(writer.Shapes).Shape.CircleRadius < first.Shape.CircleRadius);

            enemy.DestroyingTimer.Update(1);
            writer.Shapes.Clear();
            enemy.Emit(writer, GameObjectLifeTime.Destroy);
            Assert.Equal(0, Assert.Single(writer.Shapes).Shape.CircleRadius);
        }

        private static TestEnemy Create()
        {
            var id = GameObjectId.New<TestEnemy>(id => new TestEnemy(id));
            return (TestEnemy)id.CreateGameObject().Value!;
        }

        private sealed class TestEnemy(GameObjectId id) : Enemy(id)
        {
            public float Radius { get; set; } = 5;
            public override float HitRadius => Radius;
            public bool Damage(int count) => GetDamage(count);
            public void Emit(IDrawWriter writer, GameObjectLifeTime state)
                => OnUpdateDraw(writer, new(false, state, state));
        }

        private sealed class RecordingWriter : IDrawWriter
        {
            public List<(DrawStyleId Style, DrawTransform Transform, DrawShape Shape)> Shapes { get; } = [];
            public List<DrawTextData> Texts { get; } = [];
            public void SetObjectTransform(in GameObjectTransform.Snapshot transform) { }
            public void SetStyle(DrawStyleId styleId, DrawStyle.Snapshot styleData) { }
            public void RemoveStyle(DrawStyleId styleId) { }
            public void DrawShape(DrawStyleId styleId, DrawTransform transform, in DrawShape shape)
                => Shapes.Add((styleId, transform, shape));
            public void DrawText(DrawStyleId styleId, DrawTransform transform, in DrawShape shape, DrawTextData drawTextData)
                => Texts.Add(drawTextData);
        }
    }
}
