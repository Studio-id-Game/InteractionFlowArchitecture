namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public enum DrawMode : byte
    {
        None = 0b_00_000_000,

        ShapeMask = 0b_00_000_111,

        Circle = 0b_00_000_001,
        Rect = 0b_00_000_010,
        Line = 0b_00_000_011,
        Text = 0b_00_000_100,

        PositionMask = 0b_00_111_000,

        Center = None,
        LeftTop = 0b_00_001_000,
        CenterLeft = 0b_00_010_000,
        CenterRight = 0b_00_011_000,
        CenterBottom = 0b_00_100_000,
        CenterTop = 0b_00_101_000,

        BlendMask = 0b_11_000_000,

        Alpha = None,
        Additive = 0b_01_000_000,
    }
}
