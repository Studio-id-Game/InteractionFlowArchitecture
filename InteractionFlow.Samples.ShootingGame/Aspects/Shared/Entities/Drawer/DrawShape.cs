using System.Numerics;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly record struct DrawShape(DrawMode Mode, Vector2 Position, Vector2 Size)
    {
        public DrawMode ShapeMode
        {
            get => Mode & DrawMode.ShapeMask;
            init => Mode = (Mode & ~DrawMode.ShapeMask) | (value & DrawMode.ShapeMask);
        }

        public DrawMode PositionMode
        {
            get => Mode & DrawMode.PositionMask;
            init => Mode = (Mode & ~DrawMode.PositionMask) | (value & DrawMode.PositionMask);
        }

        public DrawMode BlendMode
        {
            get => Mode & DrawMode.BlendMask;
            init => Mode = (Mode & ~DrawMode.BlendMask) | (value & DrawMode.BlendMask);
        }

        public float CircleRadius
        {
            get => Size.X * 0.5f;
            init
            {
                Size = new Vector2(value * 2, value * 2);
            }
        }

        public Vector2 RectSize
        {
            get => Size;
            init => Size = value;
        }

        public Vector2 LineStart
        {
            get => Position;
            init
            {
                Position = value;
            }
        }

        public Vector2 LineVector
        {
            get => Size;
            init => Size = value;
        }
    }
}
