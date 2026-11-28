using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using Raylib_cs;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal sealed class RayLibPlayerControll() : Operation(), IPlayerControllPort
    {
        int exitCount;
        public override void ForceResetMemoryState()
        {
            exitCount = default;
        }

        public Result UpdateControll(Controll controll)
        {
            Raylib.SetExitKey(KeyboardKey.Null);

            Vector2 direction = Vector2.Zero;

            if (Raylib.IsKeyDown(KeyboardKey.W)) direction.Y += 1;
            if (Raylib.IsKeyDown(KeyboardKey.S)) direction.Y -= 1;
            if (Raylib.IsKeyDown(KeyboardKey.A)) direction.X -= 1;
            if (Raylib.IsKeyDown(KeyboardKey.D)) direction.X += 1;
            if (direction != Vector2.Zero) direction = Vector2.Normalize(direction);

            if (Raylib.IsKeyDown(KeyboardKey.Escape)) exitCount++;
            else exitCount = 0;

            bool exit = exitCount >= 30;
            if (exit) exitCount = -30;

            controll.Write(
                move: direction,
                action1: Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsMouseButtonDown(MouseButton.Left),
                action2: Raylib.IsKeyDown(KeyboardKey.Enter) || Raylib.IsMouseButtonDown(MouseButton.Right),
                menu: Raylib.IsKeyDown(KeyboardKey.Escape),
                exit: exit || Raylib.WindowShouldClose()
            );

            return Result.Success;
        }
    }
}
