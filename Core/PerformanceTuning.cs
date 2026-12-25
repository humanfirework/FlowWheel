namespace FlowWheel.Core
{
    /// <summary>
    /// Translates the user-facing performance mode into concrete frame-rate limits.
    /// The mode only tunes FlowWheel's own scroll pump and overlay animation — it never
    /// touches OS power plans or other applications' performance.
    /// </summary>
    public static class PerformanceTuning
    {
        public static int GetTickRate(PerformanceMode mode) => mode switch
        {
            PerformanceMode.PowerSaver => 30,
            PerformanceMode.Balanced => 60,
            PerformanceMode.HighPerformance => 120,
            _ => 60
        };

        /// <summary>Frame-rate cap for the always-on-top overlay while it is visible. 0 = follow display refresh.</summary>
        public static int GetOverlayFpsCap(PerformanceMode mode) => mode switch
        {
            PerformanceMode.PowerSaver => 30,
            PerformanceMode.Balanced => 60,
            PerformanceMode.HighPerformance => 0,
            _ => 60
        };

        /// <summary>Pump rate for the smooth-wheel damper (only runs for a few hundred ms per wheel notch).</summary>
        public static int GetSmoothWheelHz(PerformanceMode mode) =>
            mode == PerformanceMode.PowerSaver ? 60 : 125;
    }
}