using System.Drawing;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public class DrawStyle
    {
        public DrawColor FillColor { get; }
        public DrawColor LineColor { get; }
        public float LineThickness { get; }

        public DrawStyle(float lineThickness = 2) : this(new(Color.SkyBlue), lineThickness)
        {
        }

        public DrawStyle(DrawColor fillColor, float lineThickness = 2) : this(fillColor, fillColor.Outline(), lineThickness)
        {
        }

        public DrawStyle(DrawColor fillColor, DrawColor lineColor, float lineThickness = 2)
        {
            FillColor = fillColor;
            LineColor = lineColor;
            LineThickness = lineThickness;
        }

        [StructLayout(LayoutKind.Sequential)]
        public readonly record struct Snapshot(DrawColor FillColor, DrawColor LineColor, float LineThickness);

        public Snapshot GetSnapshot() => new(FillColor, LineColor, LineThickness);
    }
}
