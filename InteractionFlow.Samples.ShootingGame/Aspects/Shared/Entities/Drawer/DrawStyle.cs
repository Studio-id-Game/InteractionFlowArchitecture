using System.Drawing;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    public class DrawStyle
    {
        public DrawColor FillColor { get; } = new(Color.SkyBlue);
        public DrawColor LineColor { get; } = new DrawColor(Color.SkyBlue).Outline();
        public float LineThickness { get; } = 1;

        public DrawStyle(float lineThickness = 1) : this(new(Color.SkyBlue), lineThickness)
        {
        }

        public DrawStyle(DrawColor fillColor, float lineThickness = 1) : this(fillColor, fillColor.Outline(), lineThickness)
        {
        }

        public DrawStyle(DrawColor fillColor, DrawColor lineColor, float lineThickness = 1)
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
