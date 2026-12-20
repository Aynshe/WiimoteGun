using System;
using System.Diagnostics;
using System.Threading;

namespace WiimoteGun
{
    internal enum HmFrameKind
    {
        MouseAbsolute,
        MouseRelative,
        Keyboard,
        Gamepad,
        GamepadXInput,
        Heartbeat
    }

    internal struct HmFrameMessage
    {
        internal string Text;
        internal byte[] Binary;
        internal long Timestamp;
        internal HmFrameKind Kind;
        internal int PlayerIndex;
        internal int ButtonState;
        internal bool CanCoalesce;
    }

    /// <summary>
    /// Bounded producer/consumer queue for the single HmHost writer thread.
    /// Only replaceable absolute states are coalesced, and only while their
    /// player and button state match. All edge-bearing traffic stays ordered.
    /// </summary>
    internal sealed class HmFrameQueue
    {
        private readonly HmFrameMessage[] _entries;
        private readonly object _sync = new object();
        private int _head;
        private int _count;
        private bool _closed;
        private int _highWaterMark;
        private long _totalEnqueued;
        private long _totalCoalesced;

        internal HmFrameQueue(int capacity)
        {
            if (capacity < 2) throw new ArgumentOutOfRangeException("capacity");
            _entries = new HmFrameMessage[capacity];
        }

        internal int Count { get { lock (_sync) { return _count; } } }
        internal int HighWaterMark { get { lock (_sync) { return _highWaterMark; } } }
        internal long TotalEnqueued { get { lock (_sync) { return _totalEnqueued; } } }
        internal long TotalCoalesced { get { lock (_sync) { return _totalCoalesced; } } }

        internal bool Enqueue(string text, HmFrameKind kind, int playerIndex, int buttonState, bool allowCoalesce)
        {
            return EnqueueCore(text, null, kind, playerIndex, buttonState, allowCoalesce);
        }

        internal bool EnqueueBinary(byte[] frame, HmFrameKind kind, int playerIndex, int buttonState, bool allowCoalesce)
        {
            return EnqueueCore(null, frame, kind, playerIndex, buttonState, allowCoalesce);
        }

        private bool EnqueueCore(string text, byte[] binary, HmFrameKind kind, int playerIndex, int buttonState, bool allowCoalesce)
        {
            long timestamp = Stopwatch.GetTimestamp();
            lock (_sync)
            {
                if (_closed) return false;

                if (allowCoalesce && _count > 0 && IsReplaceable(kind))
                {
                    int lastIndex = (_head + _count - 1) % _entries.Length;
                    HmFrameMessage last = _entries[lastIndex];
                    if (last.CanCoalesce && last.Kind == kind && last.PlayerIndex == playerIndex && last.ButtonState == buttonState)
                    {
                        last.Text = text;
                        last.Binary = binary;
                        last.Timestamp = timestamp;
                        _entries[lastIndex] = last;
                        _totalCoalesced++;
                        return true;
                    }
                }

                if (_count == _entries.Length) return false;

                int writeIndex = (_head + _count) % _entries.Length;
                _entries[writeIndex] = new HmFrameMessage
                {
                    Text = text,
                    Binary = binary,
                    Timestamp = timestamp,
                    Kind = kind,
                    PlayerIndex = playerIndex,
                    ButtonState = buttonState,
                    CanCoalesce = allowCoalesce
                };
                _count++;
                _totalEnqueued++;
                if (_count > _highWaterMark) _highWaterMark = _count;
                Monitor.Pulse(_sync);
                return true;
            }
        }

        internal bool TryDequeue(out HmFrameMessage message, int timeoutMs)
        {
            lock (_sync)
            {
                while (_count == 0 && !_closed)
                {
                    if (!Monitor.Wait(_sync, timeoutMs)) break;
                }

                if (_count == 0)
                {
                    message = default(HmFrameMessage);
                    return false;
                }

                message = _entries[_head];
                _entries[_head] = default(HmFrameMessage);
                _head = (_head + 1) % _entries.Length;
                _count--;
                return true;
            }
        }

        internal void Clear()
        {
            lock (_sync)
            {
                Array.Clear(_entries, 0, _entries.Length);
                _head = 0;
                _count = 0;
            }
        }

        internal void Close()
        {
            lock (_sync)
            {
                _closed = true;
                Monitor.PulseAll(_sync);
            }
        }

        private static bool IsReplaceable(HmFrameKind kind)
        {
            return kind == HmFrameKind.MouseAbsolute ||
                   kind == HmFrameKind.Gamepad ||
                   kind == HmFrameKind.GamepadXInput;
        }
    }
}