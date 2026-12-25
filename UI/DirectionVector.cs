using System;

namespace FlowWheel.UI
{
    /// Screen-space direction: X/Y are unit pull components, Magnitude is the raw pointer distance.
    /// This is feedback only; ScrollEngine owns the actual scroll velocity and content direction.
    public readonly record struct DirectionVector(double X, double Y, double Magnitude)
    {
        // Dead band marks the four cardinal arrows; diagonals light both adjacent arrows.
        public (bool Up, bool Down, bool Left, bool Right) Cardinal => (Y < -0.38, Y > 0.38, X < -0.38, X > 0.38);

        public static DirectionVector FromPointer(double dx, double dy)
        {
            double magnitude = Math.Sqrt(dx * dx + dy * dy);
            return magnitude > 0.001 ? new(dx / magnitude, dy / magnitude, magnitude) : default;
        }
    }
}
