using System;

namespace FlowWheel.Core
{
    /// <summary>
    /// Exponential-damper interpolation for smooth wheel notches. Unlike a global
    /// time-based ease curve (where a new notch arriving at t=90% jumps the target to
    /// 99% of the combined total), remaining distance decays continuously so extra
    /// notches blend in without a burst spike. Callers must serialize access under a lock.
    /// </summary>
    internal sealed class SmoothWheelDamper
    {
        private double _position;
        private double _target;
        private double _emitted;

        public double Target => _target;
        public double Position => _position;
        public bool IsIdle => Math.Abs(_target - _position) < 0.001 && Math.Abs(_target - _emitted) < 0.5;

        public void Enqueue(double delta) => _target += delta;

        public int Step(double dtSeconds, double durationMs)
        {
            if (dtSeconds <= 0 || !double.IsFinite(dtSeconds)) return 0;
            dtSeconds = Math.Min(dtSeconds, 0.1);
            double tau = Math.Max(0.015, Math.Max(20.0, durationMs) / 3000.0);
            double remaining = _target - _position;
            _position += remaining * (1.0 - Math.Exp(-dtSeconds / tau));

            // Flush the tiny residual tail so output always settles to the exact target.
            if (Math.Abs(_target - _position) < 0.5) _position = _target;

            int steps = (int)Math.Round(_position - _emitted);
            _emitted += steps;

            if (IsIdle)
            {
                _position = 0;
                _target = 0;
                _emitted = 0;
            }
            return steps;
        }
    }
}
