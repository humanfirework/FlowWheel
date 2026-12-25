using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using FlowWheel.Core;

/// <summary>
/// Renders FlowWheel's vector brand mark (Core/BrandIconArt.cs) into crisp PNG frames for
/// every Windows icon size. Extra 20/24/40px frames cover 125% / 150% DPI tray & taskbar use.
/// </summary>
public static class IconGen
{
    public static readonly int[] Sizes = { 256, 128, 96, 64, 48, 40, 32, 24, 20, 16 };

    public static void Generate(string outDir)
    {
        Directory.CreateDirectory(outDir);
        foreach (int size in Sizes)
        {
            // Re-render the vector mark on the target pixel grid instead of downscaling a
            // bitmap, so 16/20/24px frames stay crisp.
            var visual = new DrawingVisual();
            using (DrawingContext dc = visual.RenderOpen())
            {
                dc.PushTransform(new ScaleTransform(size / 256.0, size / 256.0));
                BrandIconArt.DrawFrame(dc, size <= 32);
                dc.Pop();
            }
            var rtb = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(visual);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = File.Create(Path.Combine(outDir, $"icon_{size}.png"));
            enc.Save(fs);
        }
        Console.WriteLine("ICON_FRAMES_DONE " + outDir);
    }
}