namespace FlowWheel.Core
{
    /// <summary>One-click tuning profiles for the drag / inertia feel.</summary>
    public enum FeelPreset
    {
        Gentle,
        Balanced,
        Swift,
        Precise
    }

    public static class FeelPresetCatalog
    {
        public static void Apply(AppConfig config, FeelPreset preset)
        {
            // Presets only touch motion/tuning parameters. Reading mode, direction inversion,
            // app filters, hotkeys, theme and per-app overrides are left untouched.
            config.UseIndependentSensitivity = false;
            config.UseIndependentDeadzone = false;
            config.AccelerationExponent = 1.5;
            config.AccelerationLogBase = 2.0;
            config.SigmoidMidpoint = 0.5;
            config.SigmoidSteepness = 8.0;

            switch (preset)
            {
                case FeelPreset.Gentle:
                    config.Sensitivity = 0.6f;
                    config.Deadzone = 24;
                    config.Friction = 4.5;
                    config.InertiaMultiplier = 0.9;
                    config.ResponseTime = 0.06;
                    config.AxisLockRatio = 1.8;
                    config.SoftStartRange = 16;
                    config.MaxScrollSpeed = 1200;
                    config.AccelerationCurve = AccelerationCurveType.Sigmoid;
                    config.SigmoidMidpoint = 0.45;
                    config.SigmoidSteepness = 6.0;
                    break;

                case FeelPreset.Balanced:
                    config.Sensitivity = 0.8f;
                    config.Deadzone = 20;
                    config.Friction = 5.0;
                    config.InertiaMultiplier = 1.0;
                    config.ResponseTime = 0.04;
                    config.AxisLockRatio = 1.8;
                    config.SoftStartRange = 12;
                    config.MaxScrollSpeed = 1500;
                    config.AccelerationCurve = AccelerationCurveType.Linear;
                    break;

                case FeelPreset.Swift:
                    config.Sensitivity = 1.2f;
                    config.Deadzone = 14;
                    config.Friction = 6.5;
                    config.InertiaMultiplier = 1.3;
                    config.ResponseTime = 0.025;
                    config.AxisLockRatio = 1.6;
                    config.SoftStartRange = 8;
                    config.MaxScrollSpeed = 2000;
                    config.AccelerationCurve = AccelerationCurveType.Logarithmic;
                    config.AccelerationLogBase = 4.0;
                    break;

                case FeelPreset.Precise:
                    config.Sensitivity = 0.7f;
                    config.Deadzone = 28;
                    config.Friction = 7.5;
                    config.InertiaMultiplier = 0.8;
                    config.ResponseTime = 0.075;
                    config.AxisLockRatio = 2.4;
                    config.SoftStartRange = 18;
                    config.MaxScrollSpeed = 1400;
                    config.AccelerationCurve = AccelerationCurveType.Sigmoid;
                    config.SigmoidMidpoint = 0.55;
                    config.SigmoidSteepness = 10.0;
                    break;
            }

            config.SensitivityVertical = config.Sensitivity;
            config.SensitivityHorizontal = config.Sensitivity;
            config.DeadzoneVertical = config.Deadzone;
            config.DeadzoneHorizontal = config.Deadzone;
        }
    }
}