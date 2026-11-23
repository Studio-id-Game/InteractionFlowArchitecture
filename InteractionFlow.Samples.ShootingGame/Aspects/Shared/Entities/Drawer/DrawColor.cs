using System;
using System.Drawing;
using System.Runtime.InteropServices;

namespace InteractionFlow.Samples.ShootingGame.Aspects.Shared.Entities.Drawer
{
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct DrawColor
    {
        public readonly byte R;
        public readonly byte G;
        public readonly byte B;
        public readonly byte A;

        public DrawColor(byte r, byte g, byte b, byte a)
        {
            R = r;
            G = g;
            B = b;
            A = a;
        }

        public DrawColor(Color color)
        : this(color.R, color.G, color.B, color.A)
        {
        }


        public DrawColor(Color color, byte alpha)
        : this(color.R, color.G, color.B, alpha)
        {
        }

        public readonly DrawColor Outline()
        {
            float r = R;
            float g = G;
            float b = B;
            float brightness = (0.2126f * r + 0.7152f * g + 0.0722f * b) / 255f;
            float scale, offset;
            if (brightness < 0.25f)
            {
                scale = 1.5f;
                offset = 40f;
            }
            else
            {
                scale = 0.45f;
                offset = 0f;
            }

            byte Adjust(float c)
            {
                return (byte)Math.Clamp(
                    MathF.Round(c * scale + offset),
                    0f,
                    255f
                );
            }

            return new DrawColor(
                Adjust(r),
                Adjust(g),
                Adjust(b),
                A
            );
        }

        public static DrawColor Lerp(DrawColor a, DrawColor b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);

            return new DrawColor(
                (byte)MathF.Round(a.R + (b.R - a.R) * t),
                (byte)MathF.Round(a.G + (b.G - a.G) * t),
                (byte)MathF.Round(a.B + (b.B - a.B) * t),
                (byte)MathF.Round(a.A + (b.A - a.A) * t)
            );
        }
    }
}
