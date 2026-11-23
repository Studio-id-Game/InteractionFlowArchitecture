using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct DrawStyleId(string Name)
    {
        public static DrawStyleId Empty { get; } = new();
        public static DrawStyleId None { get; } = new("");
        public static DrawStyleId Default { get; } = new("Default");
    }
}
