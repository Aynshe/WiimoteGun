using System;
using System.Diagnostics;

namespace WiimoteGun
{
    internal struct HmLatencySnapshot
    {
        internal int Count;
        internal double MeanMs;
        internal double P50Ms;
        internal double P95Ms;
        internal double P99Ms;
        internal double MaxMs;
    }

    /// <summary>
    /// Bounded monotonic-timestamp latency samples. Percentiles are computed
    /// only when Snapshot is called by the ten-second aggregate logger.
    /// </summary>
    internal sealed class HmLatencyTracker
    {
        private const int Capacity = 1024;
        private readonly long[] _samples = new long[Capacity];
        private readonly object _sync = new object();
        private int _next;
        private int _count;
        private long _total;

        internal void Add(long elapsedTimestampTicks)
        {
            if (elapsedTimestampTicks < 0) return;
            lock (_sync)
            {
                if (_count == Capacity)
                    _total -= _samples[_next];
                else
                    _count++;

                _samples[_next] = elapsedTimestampTicks;
                _total += elapsedTimestampTicks;
                _next = (_next + 1) % Capacity;
            }
        }

        internal HmLatencySnapshot Snapshot()
        {
            lock (_sync)
            {
                if (_count == 0) return default(HmLatencySnapshot);

                var sorted = new long[_count];
                Array.Copy(_samples, 0, sorted, 0, _count);
                Array.Sort(sorted);

                return new HmLatencySnapshot
                {
                    Count = _count,
                    MeanMs = ToMilliseconds(_total / (double)_count),
                    P50Ms = Percentile(sorted, 0.50),
                    P95Ms = Percentile(sorted, 0.95),
                    P99Ms = Percentile(sorted, 0.99),
                    MaxMs = ToMilliseconds(sorted[sorted.Length - 1])
                };
            }
        }

        private static double Percentile(long[] sorted, double percentile)
        {
            int index = Math.Max(0, Math.Min(sorted.Length - 1, (int)Math.Ceiling(sorted.Length * percentile) - 1));
            return ToMilliseconds(sorted[index]);
        }

        private static double ToMilliseconds(double timestampTicks)
        {
            return timestampTicks * 1000.0 / Stopwatch.Frequency;
        }
    }
}