using System;
using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;

namespace FlowWheel.Core
{
    /// <summary>
    /// Single source of truth for FlowWheel's brand mark. Draws in a 256x256 design space
    /// using pure WPF vector primitives, so the in-app logo can be rendered at any DPI
    /// without bitmap blur. The ICO generator calls the same code to export crisp
    /// OS icon frames (16/20/24/32/40/48/64/96/128/256).
    /// Mark concept: a bold white mouse capsule with a blue scroll wheel and a downward
    /// "auto-scroll" chevron, flanked by soft flow lines on the deep blue -> teal tile.
    /// </summary>
    public static class BrandIconArt
    {
        private static readonly Brush TileFill = Freeze(new LinearGradientBrush(
            new GradientStopCollection
            {
                new GradientStop(Color.FromRgb(0x0A, 0x4B, 0xBC), 0.0),
                new GradientStop(Color.FromRgb(0x08, 0x75, 0xD6), 0.52),
                new GradientStop(Color.FromRgb(0x10, 0xB4, 0xC2), 1.0)
            },
            new Point(0, 0), new Point(1, 1)));

        private static readonly Brush Gloss = Freeze(new RadialGradientBrush
        {
            Center = new Point(0.26, 0.16),
            GradientOrigin = new Point(0.26, 0.16),
            RadiusX = 0.74,
            RadiusY = 0.74,
            GradientStops =
            {
                new GradientStop(Color.FromArgb(0x34, 0xFF, 0xFF, 0xFF), 0.0),
                new GradientStop(Color.FromArgb(0x00, 0xFF, 0xFF, 0xFF), 1.0)
            }
        });

        private static readonly Brush White = Freeze(new SolidColorBrush(Colors.White));
        private static readonly Brush SoftWhite = Freeze(new SolidColorBrush(Color.FromArgb(0xC8, 0xFF, 0xFF, 0xFF)));
        private static readonly Brush MouseShadow = Freeze(new SolidColorBrush(Color.FromArgb(0x24, 0x05, 0x2A, 0x55)));
        private static readonly Brush WheelFill = Freeze(new SolidColorBrush(Color.FromRgb(0x0B, 0x6F, 0xBC)));
        private static readonly Brush WheelShade = Freeze(new SolidColorBrush(Color.FromRgb(0x09, 0x54, 0x96)));
        private static readonly Brush ChevronFill = Freeze(new SolidColorBrush(Color.FromRgb(0x0D, 0x86, 0xC2)));
        private static readonly Brush Mint = Freeze(new SolidColorBrush(Color.FromRgb(0xB9, 0xFF, 0xF3)));
        private static readonly Brush MintDeep = Freeze(new SolidColorBrush(Color.FromRgb(0x74, 0xE4, 0xD4)));

        private static readonly Pen RimPen = MakePen(Color.FromArgb(0x30, 0xFF, 0xFF, 0xFF), 3);
        private static readonly Pen FlowPenLeft = MakePen(Color.FromArgb(0x8C, 0xFF, 0xFF, 0xFF), 9);
        private static readonly Pen FlowPenRight = MakePen(Color.FromArgb(0x66, 0xFF, 0xFF, 0xFF), 9);
        private static readonly Pen GroovePen = MakePen(Color.FromArgb(0x40, 0x0B, 0x2E, 0x4E), 6);
        private static readonly Pen WheelHighlightPen = MakePen(Color.FromRgb(0xB9, 0xFF, 0xF3), 5);
        private static readonly Pen ChevronPen = MakePen(Color.FromRgb(0x0D, 0x86, 0xC2), 17);

        private static readonly Geometry TileGeometry = Freeze(Geometry.Parse("M 64,8 H 192 A 56,56 0 0 1 248,64 V 192 A 56,56 0 0 1 192,248 H 64 A 56,56 0 0 1 8,192 V 64 A 56,56 0 0 1 64,8 Z"));
        private static readonly Geometry RimGeometry = Freeze(Geometry.Parse("M 64,14 H 192 A 50,50 0 0 1 242,64 V 192 A 50,50 0 0 1 192,242 H 64 A 50,50 0 0 1 14,192 V 64 A 50,50 0 0 1 64,14 Z"));
        // Mouse capsule: 92 wide (x 82..174), 176 tall (y 40..216), fully rounded ends.
        private static readonly Geometry MouseGeometry = Freeze(Geometry.Parse("M 82,86 A 46,46 0 0 1 128,40 A 46,46 0 0 1 174,86 V 170 A 46,46 0 0 1 128,216 A 46,46 0 0 1 82,170 Z"));
        private static readonly Geometry MouseShadowGeometry = Freeze(Geometry.Parse("M 82,92 A 46,46 0 0 1 128,46 A 46,46 0 0 1 174,92 V 176 A 46,46 0 0 1 128,222 A 46,46 0 0 1 82,176 Z"));
        private static readonly Geometry WheelGeometry = Freeze(Geometry.Parse("M 113,73 A 15,15 0 0 1 143,73 V 91 A 15,15 0 0 1 113,91 Z"));
        private static readonly Geometry ChevronGeometry = Freeze(Geometry.Parse("M 100,142 L 128,170 L 156,142"));
        private static readonly Geometry SplitHorizontal = Freeze(Geometry.Parse("M 84,104 H 172"));
        private static readonly Geometry WheelFront = Freeze(Geometry.Parse("M 113,73 A 15,15 0 0 1 143,73 V 88 A 15,15 0 0 1 113,88 Z"));
        private static readonly Geometry WheelHighlight = Freeze(Geometry.Parse("M 128,67 V 83"));
        private static readonly Geometry SparkleTop = Freeze(Geometry.Parse("M 214,40 L 219,52 L 231,57 L 219,62 L 214,74 L 209,62 L 197,57 L 209,52 Z"));
        private static readonly Geometry SparkleBottom = Freeze(Geometry.Parse("M 42,190 L 46,199 L 55,203 L 46,207 L 42,216 L 38,207 L 29,203 L 38,199 Z"));
        private static readonly Geometry FlowLeftLong = Freeze(Geometry.Parse("M 34,92 H 62"));
        private static readonly Geometry FlowLeftMid = Freeze(Geometry.Parse("M 24,128 H 60"));
        private static readonly Geometry FlowLeftShort = Freeze(Geometry.Parse("M 38,164 H 62"));
        private static readonly Geometry FlowRightLong = Freeze(Geometry.Parse("M 194,92 H 222"));
        private static readonly Geometry FlowRightMid = Freeze(Geometry.Parse("M 196,128 H 232"));
        private static readonly Geometry FlowRightShort = Freeze(Geometry.Parse("M 194,164 H 218"));

        private static T Freeze<T>(T value) where T : Freezable { value.Freeze(); return value; }

        private static Pen MakePen(Color color, double thickness)
        {
            var pen = new Pen(new SolidColorBrush(color), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }

        /// <summary>Draws the mark scaled into a size x size square, with transparent corners.</summary>
        public static void Draw(DrawingContext dc, double size, bool? compact = null)
        {
            if (size <= 0) return;
            bool simplified = compact ?? size <= 28;
            dc.PushTransform(new ScaleTransform(size / 256.0, size / 256.0));
            DrawFrame(dc, simplified);
            dc.Pop();
        }

        /// <summary>Draws the mark in its native 256x256 coordinates.</summary>
        public static void DrawFrame(DrawingContext dc, bool compact)
        {
            dc.DrawGeometry(TileFill, null, TileGeometry);
            if (!compact)
            {
                dc.DrawGeometry(Gloss, null, TileGeometry);
                dc.DrawGeometry(null, RimPen, RimGeometry);
            }

            // Flow lines: subtle speed streaks that suggest smooth drag-scrolling.
            if (!compact)
            {
                dc.DrawGeometry(null, FlowPenLeft, FlowLeftLong);
                dc.DrawGeometry(null, FlowPenLeft, FlowLeftMid);
                dc.DrawGeometry(null, FlowPenLeft, FlowLeftShort);
                dc.DrawGeometry(null, FlowPenRight, FlowRightLong);
                dc.DrawGeometry(null, FlowPenRight, FlowRightMid);
                dc.DrawGeometry(null, FlowPenRight, FlowRightShort);
            }

            // Mouse body with a soft drop shadow for depth.
            if (!compact)
                dc.DrawGeometry(MouseShadow, null, MouseShadowGeometry);
            dc.DrawGeometry(White, null, MouseGeometry);

            if (!compact)
            {
                // Horizontal groove that separates the button area from the palm area.
                dc.DrawGeometry(null, GroovePen, SplitHorizontal);
            }

            // Scroll wheel: bold blue capsule with a mint highlight glint.
            dc.DrawGeometry(WheelShade, null, WheelGeometry);
            dc.DrawGeometry(WheelFill, null, WheelFront);
            if (!compact)
                dc.DrawGeometry(null, WheelHighlightPen, WheelHighlight);

            // Downward auto-scroll chevron.
            dc.DrawGeometry(null, ChevronPen, ChevronGeometry);

            if (!compact)
            {
                // Tiny mint sparkles for brand personality (matches the overlay mascot palette).
                dc.DrawGeometry(Mint, null, SparkleTop);
                dc.DrawGeometry(MintDeep, null, SparkleBottom);
            }
        }
    }
}