using System.Numerics;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities
{
    public record class ControllData(Vector2 Move, bool Action1, bool Action2, bool Menu, bool Exit)
    {
        public static ControllData None { get; } = new(Vector2.Zero, false, false, false, false);
    }
}
