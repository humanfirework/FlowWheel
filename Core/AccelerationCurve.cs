using System;
using System.Collections.Generic;
using System.Linq;

namespace FlowWheel.Core
{
    public static class AccelerationCurve
    {
        // Cached sorted points and monotone-cubic tangents for custom curves. Accessed from
        // the scroll loop and the settings UI, so the fields must change as one unit.
        private sealed class CurveCache
        {
            public List<CustomCurvePoint> Sorted = new();
            public double[] Slopes = Array.Empty<double>();
        }

        private static readonly object CacheLock = new();
        private static CurveCache? _cachedCurve;
        private static int _cachedPointsHash;

        public static double ApplyCurve(double normalizedInput, AccelerationCurveType curveType, AppConfig config)
        {
            normalizedInput = Math.Clamp(normalizedInput, 0, 1);
            
            double result = curveType switch
            {
                AccelerationCurveType.Linear => ApplyLinear(normalizedInput),
                AccelerationCurveType.Exponential => ApplyExponential(normalizedInput, config.AccelerationExponent),
                AccelerationCurveType.Logarithmic => ApplyLogarithmic(normalizedInput, config.AccelerationLogBase),
                AccelerationCurveType.Sigmoid => ApplySigmoid(normalizedInput, config.SigmoidMidpoint, config.SigmoidSteepness),
                AccelerationCurveType.Custom => ApplyCustom(normalizedInput, config.CustomCurvePoints),
                _ => normalizedInput
            };
            
            return Math.Clamp(result, 0, 1);
        }
        
        /// <summary>
        /// Apply custom curve with explicit points. Merged with ApplyCurve's Custom branch
        /// — both now use the same ApplyCustom core with cached sorted points.
        /// </summary>
        public static double ApplyCurveWithPoints(double normalizedInput, List<CustomCurvePoint> points)
        {
            normalizedInput = Math.Clamp(normalizedInput, 0, 1);
            double result = ApplyCustom(normalizedInput, points);
            return Math.Clamp(result, 0, 1);
        }
        
        private static double ApplyLinear(double x)
        {
            return x;
        }
        
        private static double ApplyExponential(double x, double exponent)
        {
            if (exponent <= 0) return x;
            return Math.Pow(x, exponent);
        }
        
        private static double ApplyLogarithmic(double x, double logBase)
        {
            if (logBase <= 1) return x;
            if (x <= 0) return 0;
            return Math.Log(1 + (logBase - 1) * x, logBase);
        }
        
        private static double ApplySigmoid(double x, double midpoint, double steepness)
        {
            if (steepness <= 0) return x;
            double adjustedX = x - midpoint;
            double sigmoid = 1.0 / (1.0 + Math.Exp(-steepness * adjustedX * 10));
            double minSigmoid = 1.0 / (1.0 + Math.Exp(steepness * midpoint * 10));
            double maxSigmoid = 1.0 / (1.0 + Math.Exp(-steepness * (1 - midpoint) * 10));
            return (sigmoid - minSigmoid) / (maxSigmoid - minSigmoid);
        }
        
        private static double ApplyCustom(double x, List<CustomCurvePoint> points)
        {
            if (points == null || points.Count < 2)
                return x;

            var cache = GetOrCacheCurve(points);
            var sortedPoints = cache.Sorted;
            if (sortedPoints.Count < 2)
                return x;
            if (x <= sortedPoints[0].X)
                return sortedPoints[0].Y;
            if (x >= sortedPoints[^1].X)
                return sortedPoints[^1].Y;

            for (int i = 0; i < sortedPoints.Count - 1; i++)
            {
                if (x >= sortedPoints[i].X && x <= sortedPoints[i + 1].X)
                {
                    double x0 = sortedPoints[i].X;
                    double x1 = sortedPoints[i + 1].X;
                    double span = x1 - x0;
                    if (span <= 1e-12) return sortedPoints[i].Y;

                    // Shape-preserving monotone cubic Hermite (Fritsch-Carlson / PCHIP).
                    // Unlike per-segment smoothstep, the tangent is continuous across every
                    // control point and never overshoots, so the speed response has no flat
                    // spots or sudden kinks while dragging through multiple points.
                    double y0 = sortedPoints[i].Y;
                    double y1 = sortedPoints[i + 1].Y;
                    double t = (x - x0) / span;
                    double t2 = t * t;
                    double t3 = t2 * t;
                    double h00 = 2 * t3 - 3 * t2 + 1;
                    double h10 = t3 - 2 * t2 + t;
                    double h01 = -2 * t3 + 3 * t2;
                    double h11 = t3 - t2;
                    double m0 = cache.Slopes[i];
                    double m1 = cache.Slopes[i + 1];
                    return h00 * y0 + h10 * span * m0 + h01 * y1 + h11 * span * m1;
                }
            }

            return x;
        }

        /// <summary>
        /// Builds a shape-preserving cubic Hermite tangent for every control point. Interior
        /// tangents use the Fritsch-Carlson weighted harmonic mean; local extrema get a zero
        /// tangent so monotone segments stay monotone and non-monotone curves do not overshoot.
        /// </summary>
        private static double[] ComputeSlopes(List<CustomCurvePoint> pts)
        {
            int n = pts.Count;
            var slopes = new double[n];
            if (n < 2) return slopes;
            if (n == 2)
            {
                double span0 = Math.Max(pts[1].X - pts[0].X, 1e-12);
                double d = (pts[1].Y - pts[0].Y) / span0;
                slopes[0] = d;
                slopes[1] = d;
                return slopes;
            }

            var h = new double[n - 1];
            var delta = new double[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                h[i] = Math.Max(pts[i + 1].X - pts[i].X, 1e-12);
                delta[i] = (pts[i + 1].Y - pts[i].Y) / h[i];
            }

            for (int i = 1; i < n - 1; i++)
            {
                double d0 = delta[i - 1];
                double d1 = delta[i];
                if (Math.Abs(d0) < 1e-12 || Math.Abs(d1) < 1e-12 || Math.Sign(d0) != Math.Sign(d1))
                {
                    slopes[i] = 0;
                }
                else
                {
                    double w1 = 2 * h[i] + h[i - 1];
                    double w2 = h[i] + 2 * h[i - 1];
                    slopes[i] = (w1 + w2) / (w1 / d0 + w2 / d1);
                }
            }

            slopes[0] = ComputeEndpointSlope(h[0], h[1], delta[0], delta[1]);
            slopes[n - 1] = ComputeEndpointSlope(h[n - 2], h[n - 3], delta[n - 2], delta[n - 3]);
            return slopes;
        }

        private static double ComputeEndpointSlope(double h0, double h1, double d0, double d1)
        {
            double slope = ((2 * h0 + h1) * d0 - h0 * d1) / (h0 + h1);
            if (Math.Abs(d0) < 1e-12) return 0;
            if (Math.Sign(slope) != Math.Sign(d0)) return 0;
            if (Math.Sign(d0) != Math.Sign(d1) && Math.Abs(slope) > 3 * Math.Abs(d0))
                return 3 * d0;
            return slope;
        }

        /// <summary>
        /// Get or compute cached sorted points and tangents. Uses hash comparison to detect edits.
        /// </summary>
        private static CurveCache GetOrCacheCurve(List<CustomCurvePoint> points)
        {
            int hash = ComputePointsHash(points);
            lock (CacheLock)
            {
                if (_cachedCurve != null && hash == _cachedPointsHash)
                    return _cachedCurve;

                var sorted = points.Where(p => p != null).OrderBy(p => p.X).ToList();
                var cache = new CurveCache
                {
                    Sorted = sorted,
                    Slopes = ComputeSlopes(sorted)
                };
                _cachedCurve = cache;
                _cachedPointsHash = hash;
                return cache;
            }
        }

        /// <summary>
        /// Get or compute cached sorted points. Uses hash comparison to detect changes.
        /// Shared with CurveEditor to avoid duplicate per-call sorting.
        /// </summary>
        internal static List<CustomCurvePoint> GetOrCacheSortedPoints(List<CustomCurvePoint> points)
        {
            return GetOrCacheCurve(points).Sorted;
        }

        private static int ComputePointsHash(List<CustomCurvePoint> points)
        {
            int hash = points.Count;
            foreach (var p in points)
            {
                if (p == null) continue;
                hash = HashCode.Combine(hash, p.X.GetHashCode(), p.Y.GetHashCode());
            }
            return hash;
        }

        /// <summary>
        /// Invalidate the cached sorted points when curve points change.
        /// </summary>
        public static void InvalidateCache()
        {
            lock (CacheLock)
            {
                _cachedCurve = null;
                _cachedPointsHash = 0;
            }
        }
        
        public static List<CustomCurvePoint> GenerateDefaultCurve(AccelerationCurveType curveType, AppConfig config)
        {
            var points = new List<CustomCurvePoint>();
            int numPoints = 11;
            
            for (int i = 0; i < numPoints; i++)
            {
                double x = (double)i / (numPoints - 1);
                double y = ApplyCurve(x, curveType, config);
                points.Add(new CustomCurvePoint(x, y));
            }
            
            return points;
        }
    }
}
