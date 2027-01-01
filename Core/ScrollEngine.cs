using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace FlowWheel.Core
{
    public enum ScrollState
    {
        Idle,
        Dragging,
        InertialScrolling,
        ReadingMode
    }

    public class ScrollEngine
    {
        private volatile bool _isRunning = false;
        private readonly object _lock = new object();
        private double _accumulatedDelta = 0;
        private double _accumulatedHDelta = 0;
        private int _runId = 0;
        private double _filteredSpeedV = 0;
        private double _filteredSpeedH = 0;
        // Time-based flush: force-send accumulated delta after this many ticks even if below MinStep
        private int _ticksSinceLastScrollV = 0;
        private int _ticksSinceLastScrollH = 0;
        private const int MaxAccumulateTicks = 3;

        // Pre-allocated input buffer to avoid per-frame GC allocation.
        // Thread-static on purpose: the drag loop and the smooth-wheel loop run on
        // different threads and used to share a single buffer, which let one thread's
        // delta be sent with the other thread's axis flag.
        [ThreadStatic] private static NativeMethods.INPUT[]? _inputBuffer;
        // Cache Marshal.SizeOf to avoid repeated reflection calls per scroll event
        private static readonly int InputStructSize = System.Runtime.InteropServices.Marshal.SizeOf(typeof(NativeMethods.INPUT));
        
        private double _currentSpeed = 0;
        private double _currentHSpeed = 0;
        private const double MaxDistance = 300.0; // 归一化输入的最大距离阈值，更小距离即可达到最高速
        private NativeMethods.POINT _origin;
        private NativeMethods.POINT _current;

        // Ring buffer of recent cursor samples used to measure the REAL pointer speed at
        // release time. Inertia has to follow a flick (velocity), not the distance from
        // the origin — otherwise a slow push far away flings the page across the screen
        // while a quick flick back to the centre produces no inertia at all.
        private const int VelocitySampleCapacity = 8;
        private const double VelocityWindowSeconds = 0.09;
        private const double MinFlickSpeedPxPerSec = 120.0;
        private const double ReferenceFlickSpeedPxPerSec = 1000.0;
        private readonly (long ticks, int x, int y)[] _velocitySamples = new (long, int, int)[VelocitySampleCapacity];
        private int _velocitySampleCount;
        private int _velocitySampleWriteIndex;

        private double _inertiaSpeedV = 0;
        private double _inertiaSpeedH = 0;
        
        private readonly SyncScrollManager _syncManager = new SyncScrollManager();
        private double _readingSpeed = 0;

        public event EventHandler? Stopped;

        /// <summary>Raised when a drag release produced inertia (for UI effects).</summary>
        public event EventHandler? InertiaReleased;

        private int _currentState = (int)ScrollState.Idle;
        public ScrollState CurrentState
        {
            get => (ScrollState)Volatile.Read(ref _currentState);
            private set => Volatile.Write(ref _currentState, (int)value);
        }
        public bool IsSyncEnabled { get; set; } = false;
        
        // 基础设置
        public float Sensitivity { get; set; } = 0.8f;
        public float SensitivityVertical { get; set; } = 1.0f;
        public float SensitivityHorizontal { get; set; } = 0.8f;
        public bool UseIndependentSensitivity { get; set; } = false;
        
        public int Deadzone { get; set; } = 20;
        public int DeadzoneVertical { get; set; } = 20;
        public int DeadzoneHorizontal { get; set; } = 20;
        public bool UseIndependentDeadzone { get; set; } = false;
        
        public int MinStep { get; set; } = 8;

        // Backed by a volatile field so the running loop can pick up changes made from
        // the UI thread (performance mode) on the very next frame.
        private int _tickRate = 120;
        public int TickRate
        {
            get => Volatile.Read(ref _tickRate);
            set => Volatile.Write(ref _tickRate, Math.Clamp(value, 15, 480));
        }
        
        // 高级参数
        public double Friction { get; set; } = 3.5;
        public double InertiaMultiplier { get; set; } = 1.2;
        public double ResponseTime { get; set; } = 0.015;
        public double AxisLockRatio { get; set; } = 1.8;
        public int SoftStartRange { get; set; } = 6; // 更小的软启动范围，更快进入高速
        public double MaxScrollSpeed { get; set; } = 1500.0;
        public bool BreakSpeedLimit { get; set; } = false;
        public double BreakSpeedLimitMax { get; set; } = 5000.0;
        public bool InvertVerticalScroll { get; set; } = false;
        public bool InvertHorizontalScroll { get; set; } = false;
        
        // 加速度曲线
        public AccelerationCurveType CurveType { get; set; } = AccelerationCurveType.Linear;
        private AppConfig? _config;
        
        // 阅读模式
        public float ReadingModeSpeed { get; set; } = 30.0f;
        public float ReadingModeMaxSpeed { get; set; } = 500.0f;

        public ScrollEngine()
        {
        }
        
        public void ApplyConfig(AppConfig config)
        {
            _config = config;
            Sensitivity = config.Sensitivity;
            SensitivityVertical = config.SensitivityVertical;
            SensitivityHorizontal = config.SensitivityHorizontal;
            UseIndependentSensitivity = config.UseIndependentSensitivity;
            
            Deadzone = config.Deadzone;
            DeadzoneVertical = config.DeadzoneVertical;
            DeadzoneHorizontal = config.DeadzoneHorizontal;
            UseIndependentDeadzone = config.UseIndependentDeadzone;
            
            Friction = config.Friction;
            InertiaMultiplier = config.InertiaMultiplier;
            ResponseTime = config.ResponseTime;
            AxisLockRatio = config.AxisLockRatio;
            SoftStartRange = config.SoftStartRange;
            MaxScrollSpeed = config.MaxScrollSpeed;
            BreakSpeedLimit = config.BreakSpeedLimit;
            BreakSpeedLimitMax = config.BreakSpeedLimitMax;
            InvertVerticalScroll = config.InvertVerticalScroll;
            InvertHorizontalScroll = config.InvertHorizontalScroll;
            
            CurveType = config.AccelerationCurve;
            ReadingModeSpeed = config.ReadingModeSpeed;
            ReadingModeMaxSpeed = config.ReadingModeMaxSpeed;
            MinStep = config.MinStep;
            TickRate = config.TickRate;
            SmoothWheelDuration = config.SmoothWheelDuration;
        }
        
        private float GetVerticalSensitivity()
        {
            return UseIndependentSensitivity ? SensitivityVertical : Sensitivity;
        }
        
        private float GetHorizontalSensitivity()
        {
            return UseIndependentSensitivity ? SensitivityHorizontal : Sensitivity;
        }
        
        private int GetVerticalDeadzone()
        {
            return UseIndependentDeadzone ? DeadzoneVertical : Deadzone;
        }
        
        private int GetHorizontalDeadzone()
        {
            return UseIndependentDeadzone ? DeadzoneHorizontal : Deadzone;
        }

        public void StartReadingMode(double initialSpeed)
        {
            int runId;
            lock (_lock)
            {
                CurrentState = ScrollState.ReadingMode;
                initialSpeed = Math.Clamp(initialSpeed, 0, Math.Max(0, ReadingModeMaxSpeed));
                _readingSpeed = initialSpeed;
                _currentSpeed = -initialSpeed;
                _currentHSpeed = 0;
                _accumulatedDelta = 0;
                _accumulatedHDelta = 0;
                _filteredSpeedV = _currentSpeed;
                _filteredSpeedH = 0;
                _ticksSinceLastScrollV = 0;
                _ticksSinceLastScrollH = 0;
                _runId++;
                runId = _runId;
                
                _isRunning = true;
                Task.Run(() => Loop(runId));
            }
        }

        public void AdjustReadingSpeed(double delta)
        {
            lock (_lock)
            {
                if (CurrentState != ScrollState.ReadingMode) return;
                _readingSpeed += delta;
                if (_readingSpeed < 0) _readingSpeed = 0;
                if (_readingSpeed > ReadingModeMaxSpeed) _readingSpeed = ReadingModeMaxSpeed;
                _currentSpeed = -_readingSpeed;
            }
        }

        public double GetCurrentReadingSpeed()
        {
            lock (_lock)
            {
                return _readingSpeed;
            }
        }

        #region Smooth wheel

        // Turns discrete physical wheel notches into an eased stream of scroll events,
        // like touchpad/browser smooth scrolling. Independent of drag/reading sessions.
        private readonly object _smoothLock = new object();
        private readonly SmoothWheelDamper _smoothDamper = new SmoothWheelDamper();
        private long _smoothLastTick;
        private bool _smoothLoopRunning = false;

        public int SmoothWheelDuration { get; set; } = 150;

        public void EnqueueSmoothWheel(int delta)
        {
            if (delta == 0) return;
            lock (_smoothLock)
            {
                _smoothDamper.Enqueue(delta);
                if (!_smoothLoopRunning)
                {
                    _smoothLastTick = Stopwatch.GetTimestamp();
                    _smoothLoopRunning = true;
                    Task.Run(SmoothWheelLoop);
                }
            }
        }

        private void SmoothWheelLoop()
        {
            bool timerPeriodRaised = BeginTimerResolution();
            try
            {
                // Power saver drops the smooth-wheel pump to 60Hz; otherwise keep the 125Hz
            // pump so short 150ms wheel animations stay fluid. Performance mode changes
            // apply to the next smooth-wheel session.
            double intervalSeconds = 1.0 / PerformanceTuning.GetSmoothWheelHz(
                TickRate <= 30 ? PerformanceMode.PowerSaver : PerformanceMode.Balanced);
            long freq = Stopwatch.Frequency;
                long lastTick = Stopwatch.GetTimestamp();
                double nextTickSeconds = lastTick / (double)freq;

                while (true)
                {
                    int steps;
                    bool done;
                    long nowTick = Stopwatch.GetTimestamp();
                    double dt = (nowTick - lastTick) / (double)freq;
                    lastTick = nowTick;

                    lock (_smoothLock)
                    {
                        steps = _smoothDamper.Step(dt, SmoothWheelDuration);
                        done = _smoothDamper.IsIdle;
                        if (done)
                        {
                            _smoothLoopRunning = false;
                            _smoothLastTick = 0;
                        }
                    }

                    if (steps != 0)
                    {
                        // Smooth wheel follows the cursor; the sync-scroll target list belongs
                        // to the last drag session, so never broadcast smooth wheel to it.
                        SendScrollEvent(steps, false, allowSync: false);
                    }

                    if (done) break;

                    nextTickSeconds += intervalSeconds;
                    double nowSeconds = Stopwatch.GetTimestamp() / (double)freq;
                    double waitMs = (nextTickSeconds - nowSeconds) * 1000.0;
                    if (waitMs >= 2.0) Thread.Sleep((int)Math.Floor(waitMs - 1.0));
                    else if (waitMs > 0.3) Thread.Yield();
                    else if (waitMs < -intervalSeconds * 1000.0 * 4.0) nextTickSeconds = nowSeconds;
                }
            }
            finally
            {
                if (timerPeriodRaised) EndTimerResolution();
                lock (_smoothLock)
                {
                    // Ensure a notch arriving during teardown restarts the pump cleanly.
                    if (_smoothDamper.IsIdle) _smoothLoopRunning = false;
                }
            }
        }

        private static bool BeginTimerResolution()
        {
            try { return NativeMethods.timeBeginPeriod(1) == 0; }
            catch { return false; }
        }

        private static void EndTimerResolution()
        {
            try { NativeMethods.timeEndPeriod(1); } catch { }
        }

        #endregion

        public void StartDrag(NativeMethods.POINT origin)
        {
            int runId;
            lock (_lock)
            {
                if (_isRunning && CurrentState == ScrollState.ReadingMode) return;

                CurrentState = ScrollState.Dragging;
                _isRunning = true;
                _origin = origin;
                _current = origin;
                _velocitySampleCount = 0;
                _velocitySampleWriteIndex = 0;
                PushVelocitySample(origin, Stopwatch.GetTimestamp());

                _currentSpeed = 0;
                _accumulatedDelta = 0;
                _currentHSpeed = 0;
                _accumulatedHDelta = 0;
                _filteredSpeedV = 0;
                _filteredSpeedH = 0;
                _ticksSinceLastScrollV = 0;
                _ticksSinceLastScrollH = 0;
                _runId++;
                runId = _runId;
            }

            // Window probing (WindowFromPoint / EnumDisplayMonitors) stays off the lock.
            if (IsSyncEnabled)
            {
                _syncManager.UpdateTargets(origin);
            }

            Task.Run(() => Loop(runId));
        }

        /// <param name="stopImmediately">
        /// True for "松手即停": finish the drag without measuring flick velocity or
        /// entering inertia. The stop branch below still raises Stopped exactly once.
        /// </param>
        public void ReleaseDrag(bool stopImmediately = false)
        {
            bool inertial = false;
            bool notifyStopped = false;
            lock (_lock)
            {
                if (CurrentState != ScrollState.Dragging) return;

                if (!stopImmediately)
                {
                    long now = Stopwatch.GetTimestamp();
                    var (vx, vy) = EstimateVelocity(now);

                    double maxSpeed = GetEffectiveMaxSpeed();
                    double boost = InertiaMultiplier > 0 ? InertiaMultiplier : 1.0;
                    // Match CalculateSpeed(): "Break speed limit" adds the same 1.5x multiplier
                    // to the inertia speed and cap, so drag and release feel consistent.
                    double speedBoost = BreakSpeedLimit ? 1.5 : 1.0;
                    double speedCap = maxSpeed * speedBoost;

                    // Map the flick speed (px/s) through the same acceleration curve the drag
                    // position uses, so a fast flick reaches the configured top speed while a
                    // slow release barely moves. Clamped to the effective maximum so that
                    // "break speed limit" remains the only way to go beyond it.
                    double SpeedFrom(double v, float sensitivity)
                    {
                        double magnitude = Math.Abs(v);
                        if (magnitude < MinFlickSpeedPxPerSec) return 0.0;
                        double normalized = Math.Min(magnitude / ReferenceFlickSpeedPxPerSec, 1.0);
                        double curved = ApplyAccelerationCurve(normalized);
                        return Math.Min(curved * maxSpeed * sensitivity * boost * speedBoost, speedCap);
                    }

                    // Mirror the drag-time axis lock so a mostly-vertical fling stays vertical.
                    if (AxisLockRatio > 1.0)
                    {
                        double absVx = Math.Abs(vx);
                        double absVy = Math.Abs(vy);
                        if (absVy > absVx * AxisLockRatio) vx = 0;
                        else if (absVx > absVy * AxisLockRatio) vy = 0;
                    }

                    // Same sign convention as CalculateSpeed(): moving the cursor down
                    // (dy > 0) scrolls with a negative delta, moving right scrolls positive.
                    // Direction inversion must flip inertia too, otherwise a flick releases backwards.
                    double vSpeed = SpeedFrom(vy, GetVerticalSensitivity());
                    double vDirection = vy > 0 ? -1.0 : 1.0;
                    if (InvertVerticalScroll) vDirection = -vDirection;
                    _currentSpeed = vDirection * vSpeed;

                    double hSpeed = SpeedFrom(vx, GetHorizontalSensitivity());
                    double hDirection = vx > 0 ? 1.0 : -1.0;
                    if (InvertHorizontalScroll) hDirection = -hDirection;
                    _currentHSpeed = hDirection * hSpeed;

                    if (Math.Abs(_currentSpeed) > 15 || Math.Abs(_currentHSpeed) > 15)
                    {
                        CurrentState = ScrollState.InertialScrolling;
                        _inertiaSpeedV = _currentSpeed;
                        _inertiaSpeedH = _currentHSpeed;
                        _filteredSpeedV = _currentSpeed;
                        _filteredSpeedH = _currentHSpeed;
                        inertial = true;
                    }
                }

                if (!inertial)
                {
                    // Stop inline while holding _lock, but defer the Stopped event until after
                    // the lock is released. Calling Stop() here used to invoke external
                    // subscribers while holding _lock (deadlock risk with UI thread callbacks).
                    notifyStopped = _isRunning;
                    CurrentState = ScrollState.Idle;
                    _isRunning = false;
                    _runId++;
                    _accumulatedDelta = 0;
                    _accumulatedHDelta = 0;
                    _filteredSpeedV = 0;
                    _filteredSpeedH = 0;
                    _ticksSinceLastScrollV = 0;
                    _ticksSinceLastScrollH = 0;
                }
            }

            if (inertial)
            {
                InertiaReleased?.Invoke(this, EventArgs.Empty);
            }
            else if (notifyStopped)
            {
                Stopped?.Invoke(this, EventArgs.Empty);
            }
        }

        public void Stop()
        {
            bool wasRunning;
            lock (_lock)
            {
                wasRunning = _isRunning;
                CurrentState = ScrollState.Idle;
                _isRunning = false;
                _runId++;
                _accumulatedDelta = 0;
                _accumulatedHDelta = 0;
                _filteredSpeedV = 0;
                _filteredSpeedH = 0;
                _ticksSinceLastScrollV = 0;
                _ticksSinceLastScrollH = 0;
            }
            
            if (wasRunning)
            {
                Stopped?.Invoke(this, EventArgs.Empty);
            }
        }

        public void UpdateDragPosition(NativeMethods.POINT pt)
        {
            if (CurrentState != ScrollState.Dragging) return;

            lock (_lock)
            {
                long now = Stopwatch.GetTimestamp();
                _current = pt;
                PushVelocitySample(pt, now);

                CalculateSpeed();
            }
        }

        /// <summary>Records a cursor sample for release-velocity estimation.</summary>
        private void PushVelocitySample(NativeMethods.POINT pt, long ticks)
        {
            _velocitySamples[_velocitySampleWriteIndex] = (ticks, pt.x, pt.y);
            _velocitySampleWriteIndex = (_velocitySampleWriteIndex + 1) % VelocitySampleCapacity;
            if (_velocitySampleCount < VelocitySampleCapacity) _velocitySampleCount++;
        }

        /// <summary>
        /// Average pointer velocity (px/s) over the recent sample window. Returns zero when
        /// there are too few samples or the samples are too close together to be meaningful.
        /// </summary>
        private (double vx, double vy) EstimateVelocity(long nowTicks)
        {
            if (_velocitySampleCount < 2) return (0.0, 0.0);

            int newestIndex = (_velocitySampleWriteIndex - 1 + VelocitySampleCapacity) % VelocitySampleCapacity;
            var newest = _velocitySamples[newestIndex];

            // Walk backwards to the oldest sample still inside the window; anything older
            // would average in movement the user has already "let go of".
            int oldestIndex = -1;
            for (int i = 1; i < _velocitySampleCount; i++)
            {
                int idx = (newestIndex - i + VelocitySampleCapacity) % VelocitySampleCapacity;
                var s = _velocitySamples[idx];
                double age = (nowTicks - s.ticks) / (double)Stopwatch.Frequency;
                if (age > VelocityWindowSeconds) break;
                oldestIndex = idx;
            }

            if (oldestIndex < 0) return (0.0, 0.0);

            var oldest = _velocitySamples[oldestIndex];
            double dt = (newest.ticks - oldest.ticks) / (double)Stopwatch.Frequency;
            if (dt < 0.008) return (0.0, 0.0);

            return ((newest.x - oldest.x) / dt, (newest.y - oldest.y) / dt);
        }
        
        public void Start(NativeMethods.POINT origin)
        {
            StartDrag(origin);
        }

        public void UpdatePosition(NativeMethods.POINT pt)
        {
            UpdateDragPosition(pt);
        }

        private double GetEffectiveMaxSpeed()
        {
            return BreakSpeedLimit ? BreakSpeedLimitMax : MaxScrollSpeed;
        }

        private void CalculateSpeed()
        {
            int vDeadzone = GetVerticalDeadzone();
            int hDeadzone = GetHorizontalDeadzone();
            float vSensitivity = GetVerticalSensitivity();
            float hSensitivity = GetHorizontalSensitivity();
            double maxSpeed = GetEffectiveMaxSpeed();
            
            // 突破速度限制时，提供额外加速倍率
            double speedBoostMultiplier = BreakSpeedLimit ? 1.5 : 1.0;
            
            // Vertical
            int dy = _current.y - _origin.y;
            int distY = Math.Abs(dy);

            if (distY < vDeadzone)
            {
                _currentSpeed = 0;
            }
            else
            {
                double effective = distY - vDeadzone;
                double normalizedInput = Math.Min(effective / MaxDistance, 1.0);
                
                double curveOutput = ApplyAccelerationCurve(normalizedInput);
                
                double rawSpeed = curveOutput * maxSpeed * vSensitivity * speedBoostMultiplier;
                
                if (SoftStartRange > 0 && effective < SoftStartRange)
                {
                    double t = effective / SoftStartRange;
                    t = t * t * (3.0 - 2.0 * t);
                    rawSpeed *= t;
                }

                double verticalDirection = dy > 0 ? -1.0 : 1.0;
                if (InvertVerticalScroll) verticalDirection = -verticalDirection;
                _currentSpeed = verticalDirection * rawSpeed;
            }

            // Horizontal
            int dx = _current.x - _origin.x;
            int distX = Math.Abs(dx);

            if (distX < hDeadzone)
            {
                _currentHSpeed = 0;
            }
            else
            {
                double effective = distX - hDeadzone;
                double normalizedInput = Math.Min(effective / MaxDistance, 1.0);
                
                double curveOutput = ApplyAccelerationCurve(normalizedInput);
                
                double rawHSpeed = curveOutput * maxSpeed * hSensitivity * speedBoostMultiplier;
                
                if (SoftStartRange > 0 && effective < SoftStartRange)
                {
                    double t = effective / SoftStartRange;
                    t = t * t * (3.0 - 2.0 * t);
                    rawHSpeed *= t;
                }

                double horizontalDirection = dx > 0 ? 1.0 : -1.0;
                if (InvertHorizontalScroll) horizontalDirection = -horizontalDirection;
                _currentHSpeed = horizontalDirection * rawHSpeed;
            }

            if (AxisLockRatio > 1.0 && distX >= hDeadzone && distY >= vDeadzone)
            {
                if (distY > distX * AxisLockRatio)
                {
                    _currentHSpeed = 0;
                }
                else if (distX > distY * AxisLockRatio)
                {
                    _currentSpeed = 0;
                }
            }
        }

        private double ApplyAccelerationCurve(double normalizedInput)
        {
            if (_config == null)
            {
                return normalizedInput;
            }

            return AccelerationCurve.ApplyCurve(normalizedInput, CurveType, _config);
        }

        private void Loop(int runId)
        {
            bool timerPeriodRaised = BeginTimerResolution();
            try
            {
                long lastTick = Stopwatch.GetTimestamp();
                double intervalSeconds = 1.0 / Math.Max(1, TickRate);
                double nextTickSeconds = lastTick / (double)Stopwatch.Frequency;

                while (true)
                {
                    if (!_isRunning || runId != Volatile.Read(ref _runId)) break;

                    long currentTick = Stopwatch.GetTimestamp();

                    // Re-read every frame so switching the performance mode (or any other
                    // TickRate change) applies to the session already running.
                    double wantedInterval = 1.0 / Math.Max(1, TickRate);
                    if (Math.Abs(wantedInterval - intervalSeconds) > 0.0001)
                    {
                        intervalSeconds = wantedInterval;
                        nextTickSeconds = currentTick / (double)Stopwatch.Frequency;
                    }

                    double currentSeconds = currentTick / (double)Stopwatch.Frequency;
                    double dt = currentSeconds - (lastTick / (double)Stopwatch.Frequency);
                    lastTick = currentTick;
                    // Cap frame step after GC/OS stalls so a 300ms hiccup never dumps a huge scroll jump.
                    if (dt > 0.05) dt = 0.05;
                    if (dt <= 0) dt = intervalSeconds;

                    int verticalSteps = 0;
                    int horizontalSteps = 0;
                    bool shouldStop = false;

                    // All shared inertia/filter/accumulator fields stay inside _lock so Stop(),
                    // StartDrag() and ReleaseDrag() on other threads cannot interleave with them.
                    lock (_lock)
                    {
                        if (!_isRunning || runId != _runId) break;

                        ScrollState state = CurrentState;
                        double targetSpeedV = _currentSpeed;
                        double targetSpeedH = _currentHSpeed;

                        if (state == ScrollState.InertialScrolling)
                        {
                            double frictionFactor = Math.Exp(-Friction * dt);
                            _inertiaSpeedV *= frictionFactor;
                            _inertiaSpeedH *= frictionFactor;

                            targetSpeedV = _inertiaSpeedV;
                            targetSpeedH = _inertiaSpeedH;
                            _filteredSpeedV = targetSpeedV;
                            _filteredSpeedH = targetSpeedH;

                            if (Math.Abs(_inertiaSpeedV) < 10 && Math.Abs(_inertiaSpeedH) < 10)
                            {
                                shouldStop = true;
                            }
                        }
                        else
                        {
                            if (ResponseTime > 0.0001)
                            {
                                double alpha = 1.0 - Math.Exp(-dt / ResponseTime);
                                _filteredSpeedV += (targetSpeedV - _filteredSpeedV) * alpha;
                                _filteredSpeedH += (targetSpeedH - _filteredSpeedH) * alpha;
                                targetSpeedV = _filteredSpeedV;
                                targetSpeedH = _filteredSpeedH;
                            }
                            else
                            {
                                _filteredSpeedV = targetSpeedV;
                                _filteredSpeedH = targetSpeedH;
                            }
                        }

                        if (!shouldStop)
                        {
                            if (Math.Abs(targetSpeedV) > 0.1 && !double.IsNaN(targetSpeedV))
                            {
                                _accumulatedDelta += targetSpeedV * dt;
                                _ticksSinceLastScrollV++;

                                bool reachedThreshold = Math.Abs(_accumulatedDelta) >= MinStep;
                                bool timedOut = _ticksSinceLastScrollV >= MaxAccumulateTicks && Math.Abs(_accumulatedDelta) >= 1;

                                if (reachedThreshold || timedOut)
                                {
                                    verticalSteps = (int)_accumulatedDelta;
                                    _accumulatedDelta -= verticalSteps;
                                    _ticksSinceLastScrollV = 0;
                                }
                            }
                            else
                            {
                                _accumulatedDelta = 0;
                                _ticksSinceLastScrollV = 0;
                            }

                            if (Math.Abs(targetSpeedH) > 0.1 && !double.IsNaN(targetSpeedH))
                            {
                                _accumulatedHDelta += targetSpeedH * dt;
                                _ticksSinceLastScrollH++;

                                bool reachedThreshold = Math.Abs(_accumulatedHDelta) >= MinStep;
                                bool timedOut = _ticksSinceLastScrollH >= MaxAccumulateTicks && Math.Abs(_accumulatedHDelta) >= 1;

                                if (reachedThreshold || timedOut)
                                {
                                    horizontalSteps = (int)_accumulatedHDelta;
                                    _accumulatedHDelta -= horizontalSteps;
                                    _ticksSinceLastScrollH = 0;
                                }
                            }
                            else
                            {
                                _accumulatedHDelta = 0;
                                _ticksSinceLastScrollH = 0;
                            }
                        }
                    }

                    if (shouldStop)
                    {
                        // Raise Stopped outside the engine lock (never call user code while holding it).
                        Stop();
                        break;
                    }

                    if (verticalSteps != 0) SendScrollEvent(verticalSteps, false);
                    if (horizontalSteps != 0) SendScrollEvent(horizontalSteps, true);

                    nextTickSeconds += intervalSeconds;
                    double nowSeconds = Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
                    double waitMs = (nextTickSeconds - nowSeconds) * 1000.0;
                    if (waitMs >= 2.0)
                    {
                        Thread.Sleep((int)Math.Floor(waitMs - 1.0));
                    }
                    else if (waitMs > 0.3)
                    {
                        Thread.Yield();
                    }
                    else if (waitMs < -intervalSeconds * 1000.0 * 4.0)
                    {
                        // Too far behind (system stall): resync instead of burst catch-up.
                        nextTickSeconds = nowSeconds;
                    }
                    else
                    {
                        // Sub-millisecond tail: yield quantum instead of tight spinning at 100% core.
                        Thread.Sleep(0);
                    }
                }
            }
            finally
            {
                if (timerPeriodRaised) EndTimerResolution();
            }
        }

        private void SendScrollEvent(int delta, bool isHorizontal, bool allowSync = true)
        {
            var buffer = _inputBuffer ??= new NativeMethods.INPUT[1];
            buffer[0].type = NativeMethods.INPUT_MOUSE;
            buffer[0].mi = new NativeMethods.MOUSEINPUT
            {
                dx = 0,
                dy = 0,
                mouseData = (uint)delta,
                dwFlags = isHorizontal ? (uint)NativeMethods.MOUSEEVENTF_HWHEEL : (uint)NativeMethods.MOUSEEVENTF_WHEEL,
                time = 0,
                dwExtraInfo = MouseHook.INJECTED_SIGNATURE
            };

            NativeMethods.SendInput(1, buffer, InputStructSize);

            if (IsSyncEnabled && allowSync)
            {
                _syncManager.Scroll(delta, isHorizontal);
            }
        }
    }
}

