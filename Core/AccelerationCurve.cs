using System;
using System.Collections.Generic;
using System.Linq;

namespace FlowWheel.Core
{
    public static class AccelerationCurve
    {
        // Cached sorted points for custom curve to avoid per-call sorting. Accessed from
        // the scroll loop and the settings UI, so the fields must change as one unit.
        private static readonly object CacheLock = new();
        private static List<CustomCurvePoint>? _cachedSortedPoints;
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
            
            var sortedPoints = GetOrCacheSortedPoints(points);
            
            if (x <= sortedPoints[0].X)
                return sortedPoints[0].Y;
            if (x >= sortedPoints[^1].X)
                return sortedPoints[^1].Y;
            
            for (int i = 0; i < sortedPoints.Count - 1; i++)
            {
                if (x >= sortedPoints[i].X && x <= sortedPoints[i + 1].X)
                {
                    double span = sortedPoints[i + 1].X - sortedPoints[i].X;
                    if (span <= 1e-12) return sortedPoints[i].Y;
                    double t = (x - sortedPoints[i].X) / span;
                    t = SmoothStep(t);
                    return sortedPoints[i].Y + t * (sortedPoints[i + 1].Y - sortedPoints[i].Y);
                }
            }
            
            return x;
        }

        /// <summary>
        /// Get or compute cached sorted points. Uses hash comparison to detect changes.
        /// Shared with CurveEditor to avoid duplicate per-call sorting.
        /// </summary>
        internal static List<CustomCurvePoint> GetOrCacheSortedPoints(List<CustomCurvePoint> points)
        {
            int hash = ComputePointsHash(points);
            lock (CacheLock)
            {
                if (_cachedSortedPoints != null && hash == _cachedPointsHash)
                    return _cachedSortedPoints;

                var sorted = points.OrderBy(p => p.X).ToList();
                _cachedSortedPoints = sorted;
                _cachedPointsHash = hash;
                return sorted;
            }
        }

        private static int ComputePointsHash(List<CustomCurvePoint> points)
        {
            int hash = points.Count;
            foreach (var p in points)
            {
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
                _cachedSortedPoints = null;
                _cachedPointsHash = 0;
            }
        }
        
        private static double SmoothStep(double t)
        {
            t = Math.Clamp(t, 0, 1);
            return t * t * (3 - 2 * t);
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
