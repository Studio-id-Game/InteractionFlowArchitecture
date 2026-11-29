using InteractionFlow.Core.Externals;
using InteractionFlow.Core.ResultAPI.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities;
using InteractionFlow.Samples.ShootingGame.Aspects.View.ExternalPorts;
using Raylib_cs;
using System;
using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.View.Externals
{
    internal sealed class RayLibPlayerControll() : Operation(), IPlayerControllPort
    {
        int exitCount;
        bool mouseEnabled;

        public override void ForceResetMemoryState()
        {
            exitCount = default;
        }

        public Result UpdateControll(ViewUpdateInfo viewUpdateInfo)
        {
            Raylib.SetExitKey(KeyboardKey.Null);

            if (IsAnyKey()) mouseEnabled = false;
            else if (IsAnyMouse()) mouseEnabled = true;

            Vector2 direction = Vector2.Zero;

            if (mouseEnabled)
            {
                var player = viewUpdateInfo.Input.PlayerPosition;
                if (player != null && direction == Vector2.Zero)
                {
                    var mousePos = Raylib.GetMousePosition();
                    var windowSize = new Vector2(Raylib.GetScreenWidth(), Raylib.GetScreenHeight());
                    var worldToWindow = RaylibShapeRenderer.CreateWorldToWindow(viewUpdateInfo.World, windowSize);
                    var playerPos = Vector2.Transform(player.Value, worldToWindow);

                    const float DeadZone = 5f;
                    const float ControllZone = DeadZone + 10f;
                    var dx = Math.Clamp(playerPos.X - mousePos.X, -ControllZone, ControllZone);
                    var dy = Math.Clamp(playerPos.Y - mousePos.Y, -ControllZone, ControllZone);

                    if (MathF.Abs(dx) > DeadZone) direction.X -= dx - MathF.Sign(dx) * DeadZone;
                    if (MathF.Abs(dy) > DeadZone) direction.Y += dy - MathF.Sign(dy) * DeadZone;

                    direction *= 0.25f;
                }
            }
            else
            {
                if (Raylib.IsKeyDown(KeyboardKey.W)) direction.Y += 1;
                if (Raylib.IsKeyDown(KeyboardKey.S)) direction.Y -= 1;
                if (Raylib.IsKeyDown(KeyboardKey.A)) direction.X -= 1;
                if (Raylib.IsKeyDown(KeyboardKey.D)) direction.X += 1;
                if (direction != Vector2.Zero)
                {
                    direction = Vector2.Normalize(direction);
                }
            }

            direction = ClampMagnitude(direction, 1.0f);

            if (Raylib.IsKeyDown(KeyboardKey.Escape))
                exitCount++;
            else
                exitCount = 0;

            bool exit = exitCount >= 30;
            if (exit) exitCount = -30;

            viewUpdateInfo.Output?.Write(
                move: direction,
                action1: Raylib.IsKeyDown(KeyboardKey.Space) || Raylib.IsMouseButtonDown(MouseButton.Left),
                action2: Raylib.IsKeyDown(KeyboardKey.Enter) || Raylib.IsMouseButtonDown(MouseButton.Right),
                menu: Raylib.IsKeyDown(KeyboardKey.Escape),
                exit: exit || Raylib.WindowShouldClose()
            );

            return Result.Success;
        }

        private static bool IsAnyKey()
        {
            return Raylib.GetKeyPressed() != 0;
        }

        private static bool IsAnyMouse()
        {
            if (Raylib.GetMouseDelta().LengthSquared() > 16f)
            {
                return true;
            }

            for (int i = 0; i < 7; i++)
                if (Raylib.IsMouseButtonPressed((MouseButton)i))
                    return true;

            return false;
        }

        private static Vector2 ClampMagnitude(Vector2 v, float maxLength)
        {
            float sqrLength = v.LengthSquared();

            return sqrLength > maxLength * maxLength
                ? v * (maxLength / MathF.Sqrt(sqrLength))
                : v;
        }
    }
}
