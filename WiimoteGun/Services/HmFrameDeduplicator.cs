namespace WiimoteGun
{
    /// <summary>
    /// Suppresses only byte-identical continuous states for a short interval.
    /// Any changed coordinate, axis, hat or button bit produces a different
    /// string and is therefore always emitted immediately.
    /// </summary>
    internal sealed class HmFrameDeduplicator
    {
        internal const long DuplicateIntervalTicks = System.TimeSpan.TicksPerMillisecond * 250;
        private const int SlotCount = 12;
        private readonly object _sync = new object();
        private readonly string[] _lastText = new string[SlotCount];
        private readonly byte[][] _lastBinary = new byte[SlotCount][];
        private readonly long[] _lastEnqueueTicks = new long[SlotCount];
        private long _suppressedCount;

        internal long SuppressedCount { get { lock (_sync) { return _suppressedCount; } } }

        internal bool ShouldEnqueue(HmFrameKind kind, int playerIndex, string text, long nowTicks)
        {
            int slot = GetSlot(kind, playerIndex);
            if (slot < 0) return true;

            lock (_sync)
            {
                if (_lastText[slot] == text && nowTicks - _lastEnqueueTicks[slot] < DuplicateIntervalTicks)
                {
                    _suppressedCount++;
                    return false;
                }

                _lastText[slot] = text;
                _lastEnqueueTicks[slot] = nowTicks;
                return true;
            }
        }

        internal bool ShouldEnqueueBinary(HmFrameKind kind, int playerIndex, byte[] frame, long nowTicks)
        {
            int slot = GetSlot(kind, playerIndex);
            if (slot < 0) return true;

            lock (_sync)
            {
                if (AreEqual(_lastBinary[slot], frame) && nowTicks - _lastEnqueueTicks[slot] < DuplicateIntervalTicks)
                {
                    _suppressedCount++;
                    return false;
                }

                _lastBinary[slot] = (byte[])frame.Clone();
                _lastEnqueueTicks[slot] = nowTicks;
                return true;
            }
        }

        internal void Reset()
        {
            lock (_sync)
            {
                System.Array.Clear(_lastText, 0, _lastText.Length);
                System.Array.Clear(_lastBinary, 0, _lastBinary.Length);
                System.Array.Clear(_lastEnqueueTicks, 0, _lastEnqueueTicks.Length);
            }
        }

        private static bool AreEqual(byte[] left, byte[] right)
        {
            if (left == null || right == null || left.Length != right.Length) return false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] != right[i]) return false;
            }
            return true;
        }

        private static int GetSlot(HmFrameKind kind, int playerIndex)
        {
            if (playerIndex < 1 || playerIndex > 4) return -1;
            int kindIndex;
            switch (kind)
            {
                case HmFrameKind.MouseAbsolute: kindIndex = 0; break;
                case HmFrameKind.Gamepad: kindIndex = 1; break;
                case HmFrameKind.GamepadXInput: kindIndex = 2; break;
                default: return -1;
            }
            return kindIndex * 4 + playerIndex - 1;
        }
    }
}