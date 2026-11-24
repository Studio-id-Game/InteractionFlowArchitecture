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

        public override void ForceResetMemoryState()
        {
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

            controll.Write(
                move: direction,
                action1: Raylib.IsKeyDown(KeyboardKey.Space),
                action2: Raylib.IsKeyDown(KeyboardKey.Enter),
                menu: Raylib.IsKeyDown(KeyboardKey.Escape),
                exit:
                    Raylib.WindowShouldClose() ||
                    Raylib.IsKeyPressedRepeat(KeyboardKey.Escape)
            );

            return Result.Success;
        }
    }
}
