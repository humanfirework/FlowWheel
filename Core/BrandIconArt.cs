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
    /// Single source of truth for FlowWheel's "Flyer" brand mark: a chubby mint
    /// spirit with two wing-ears and a curling scroll ribbon, drawn with bold ink
    /// outlines on a warm cream tile. Pure flat vector (no gradients, glow or bitmap
    /// texture), so it matches the overlay mascot and stays crisp at every DPI.
    /// The ICO exporter calls the same code for 16-256px OS icon frames.
    /// </summary>
    public static class BrandIconArt
    {
        private static readonly Brush TileFill = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xF7, 0xE7)));
        private static readonly Brush Mint = Freeze(new SolidColorBrush(Color.FromRgb(0x6F, 0xE3, 0xD1)));
        private static readonly Brush Ink = Freeze(new SolidColorBrush(Color.FromRgb(0x1B, 0x30, 0x35)));
        private static readonly Brush EyeFill = Freeze(new SolidColorBrush(Color.FromRgb(0xFF, 0xF7, 0xE7)));
        private static readonly Brush Blush = Freeze(new SolidColorBrush(Color.FromArgb(0xCC, 0xF3, 0x9B, 0x9B)));

        private static readonly Pen TilePen = MakePen(0x1B, 0x30, 0x35, 7, PenLineJoin.Round);
        private static readonly Pen InkRibbonPen = MakePen(0x1B, 0x30, 0x35, 26, PenLineJoin.Round);
        private static readonly Pen MintRibbonPen = MakePen(0x6F, 0xE3, 0xD1, 14, PenLineJoin.Round);
        private static readonly Pen WingPen = MakePen(0x1B, 0x30, 0x35, 8, PenLineJoin.Round);
        private static readonly Pen BodyPen = MakePen(0x1B, 0x30, 0x35, 9, PenLineJoin.Round);
        private static readonly Pen SmilePen = MakePen(0x1B, 0x30, 0x35, 5.5, PenLineJoin.Round);

        private static readonly Pen CompactTilePen = MakePen(0x1B, 0x30, 0x35, 8, PenLineJoin.Round);
        private static readonly Pen CompactInkRibbonPen = MakePen(0x1B, 0x30, 0x35, 32, PenLineJoin.Round);
        private static readonly Pen CompactMintRibbonPen = MakePen(0x6F, 0xE3, 0xD1, 18, PenLineJoin.Round);
        private static readonly Pen CompactWingPen = MakePen(0x1B, 0x30, 0x35, 10, PenLineJoin.Round);
        private static readonly Pen CompactBodyPen = MakePen(0x1B, 0x30, 0x35, 11, PenLineJoin.Round);

        // Tile: 244x244 rounded square, 60px corner radius.
        // Character sits in a -8 degree tilt for a light "flying" gesture.
        private static readonly Geometry RibbonGeometry = Freeze(Geometry.Parse(
            "M 92,152 C 70,138 44,142 35,160 C 28,176 39,192 54,189 C 68,186 70,172 61,167"));
        private static readonly Geometry WingLeftGeometry = Freeze(Geometry.Parse(
            "M 102,92 C 91,72 68,59 58,70 C 51,79 64,91 76,95 C 65,100 64,111 75,115 C 87,119 101,110 108,102 Z"));
        private static readonly Geometry WingRightGeometry = Freeze(Geometry.Parse(
            "M 162,102 C 176,86 203,85 212,98 C 219,109 203,121 187,118 C 194,129 185,139 173,134 C 160,128 155,112 162,102 Z"));
        private static readonly Geometry SmileGeometry = Freeze(Geometry.Parse("M 122,137 Q 129,143 136,137"));

        private static readonly Point BodyCenter = new(128, 124);
        private static readonly Point EyeLeftCenter = new(108, 115);
        private static readonly Point EyeRightCenter = new(148, 115);
        private static readonly Point BlushCenter = new(162, 132);

        private static T Freeze<T>(T value) where T : Freezable { value.Freeze(); return value; }

        private static Pen MakePen(byte r, byte g, byte b, double thickness, PenLineJoin join)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromRgb(r, g, b)), thickness)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = join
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
            // Warm cream rounded tile with a bold ink edge: reads on both light and dark taskbars.
            dc.DrawRoundedRectangle(TileFill, compact ? CompactTilePen : TilePen, new Rect(6, 6, 244, 244), 60, 60);

            dc.PushTransform(new RotateTransform(-8, 128, 128));

            // Curling scroll ribbon behind the body: ink outline first, then a narrower mint core.
            dc.DrawGeometry(null, compact ? CompactInkRibbonPen : InkRibbonPen, RibbonGeometry);
            dc.DrawGeometry(null, compact ? CompactMintRibbonPen : MintRibbonPen, RibbonGeometry);

            // Two wing-ears peeking from behind the round body.
            dc.DrawGeometry(Mint, compact ? CompactWingPen : WingPen, WingLeftGeometry);
            dc.DrawGeometry(Mint, compact ? CompactWingPen : WingPen, WingRightGeometry);

            // Round mint body.
            dc.DrawEllipse(Mint, compact ? CompactBodyPen : BodyPen, BodyCenter, 54, 54);

            if (compact)
            {
                // Tray / taskbar sizes: bigger cream eyes, no tiny smile or blush to blur.
                dc.DrawEllipse(EyeFill, null, EyeLeftCenter, 10, 13);
                dc.DrawEllipse(EyeFill, null, EyeRightCenter, 10, 13);
                dc.Pop();
                return;
            }

            // Cream oval eyes tilted with the character; single soft blush dot on the right.
            dc.PushTransform(new RotateTransform(-12, EyeLeftCenter.X, EyeLeftCenter.Y));
            dc.DrawEllipse(EyeFill, null, EyeLeftCenter, 6, 9);
            dc.Pop();
            dc.PushTransform(new RotateTransform(-12, EyeRightCenter.X, EyeRightCenter.Y));
            dc.DrawEllipse(EyeFill, null, EyeRightCenter, 6, 9);
            dc.Pop();

            dc.DrawEllipse(Blush, null, BlushCenter, 7, 4.5);
            dc.DrawGeometry(null, SmilePen, SmileGeometry);

            dc.Pop();
        }
    }
}