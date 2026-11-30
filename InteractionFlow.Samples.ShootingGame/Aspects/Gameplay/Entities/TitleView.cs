using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer;
using System.Collections.Generic;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Gameplay.Entities
{
    public class TitleView(GameSystemControll? systemControll, GameObjectId objectId) : SceneObejct(objectId)
    {
        public override float HitRadius => 0;

        protected override void OnCollision(GameObjectCollisionInfo info, GameObject other)
        {
        }

        protected override void OnCreate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            Transform.Layer = -10;
        }

        protected override void OnUpdate(GameObjectUpdateInfo info, List<GameObjectId> additions)
        {
            if (systemControll == null)
                return;

            var input = info.Input;
            if (input.Action2)
            {
                systemControll.SetNextScene(GameSystemControll.GameScene.MainGameplay);
            }

            if (input.Menu)
            {
                systemControll.SetNextScene(GameSystemControll.GameScene.ExitGame);
            }
        }

        protected override void OnInitDraw(IDrawWriter writer)
        {
            writer.SetStyle(new("TitleText"), new DrawStyle().GetSnapshot());
        }

        protected override void OnUpdateDraw(IDrawWriter writer, DrawState drawState)
        {
            writer.DrawText(
                new("TitleText"),
                DrawTransform.Default,
                new() { Mode = DrawMode.Text, Position = new(0, 120), Size = new(1, 1) },
                new("Interaction Flow\n", 20)
            );
            writer.DrawText(
                new("TitleText"),
                DrawTransform.Default,
                new() { Mode = DrawMode.Text, Position = new(0, 120), Size = new(1, 1) },
                new("\nShooting Game!!", 20)
            );
            writer.DrawText(
                new("TitleText"),
                DrawTransform.Default,
                new() { Mode = DrawMode.Text, Position = new(0, 85), Size = new(1, 1) },
                new("Press Enter or Right-Click to Start", 8)
            );
            writer.DrawText(
                new("TitleText"),
                DrawTransform.Default,
                new() { Mode = DrawMode.Text, Position = new(0, 70), Size = new(1, 1) },
                new("Shoot: Press Space or Left-Click", 6)
            );
            writer.DrawText(
                new("TitleText"),
                DrawTransform.Default,
                new() { Mode = DrawMode.Text, Position = new(0, 60), Size = new(1, 1) },
                new("Move: Press WASD or Move Mouse", 6)
            );
        }
    }
}
