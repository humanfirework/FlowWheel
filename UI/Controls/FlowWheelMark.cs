using System;
using System.Windows;
using System.Windows.Media;
using FlowWheel.Core;
using Size = System.Windows.Size;

namespace FlowWheel.UI.Controls
{
    /// <summary>
    /// Resolution-independent FlowWheel brand mark. Renders the shared vector artwork
    /// (Core/BrandIconArt.cs) directly at device pixels, avoiding the blurry 64px ICO
    /// bitmap that used to be upscaled on the About page / high-DPI displays.
    /// </summary>
    public sealed class FlowWheelMark : FrameworkElement
    {
        public FlowWheelMark()
        {
            IsHitTestVisible = false;
            Focusable = false;
            SnapsToDevicePixels = true;
            UseLayoutRounding = true;
        }

        protected override Size MeasureOverride(Size availableSize)
        {
            double w = double.IsInfinity(availableSize.Width) ? 32 : availableSize.Width;
            double h = double.IsInfinity(availableSize.Height) ? 32 : availableSize.Height;
            return new Size(Math.Min(w, 256), Math.Min(h, 256));
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            base.OnRender(drawingContext);
            double side = Math.Min(ActualWidth, ActualHeight);
            if (side <= 0) return;

            // Center the square artwork if the control is given a non-square size.
            double dx = (ActualWidth - side) / 2.0;
            double dy = (ActualHeight - side) / 2.0;
            drawingContext.PushTransform(new TranslateTransform(dx, dy));
            BrandIconArt.Draw(drawingContext, side);
            drawingContext.Pop();
        }
    }
}