namespace WiimoteGun
{
    internal sealed class ReplaySampleBuffer
    {
        internal const int Capacity = 64;
        private const double WindowMs = 250.0;

        internal struct Sample
        {
            public double TimeMs;
            public int X;
            public int Y;
        }

        private readonly Sample[] _samples = new Sample[Capacity];
        private int _head;
        private int _count;

        internal int Count { get { return _count; } }

        internal void Add(double timeMs, int x, int y, double nowMs)
        {
            int writeIndex;
            if (_count < Capacity)
            {
                writeIndex = (_head + _count) % Capacity;
                _count++;
            }
            else
            {
                writeIndex = _head;
                _head = (_head + 1) % Capacity;
            }

            _samples[writeIndex].TimeMs = timeMs;
            _samples[writeIndex].X = x;
            _samples[writeIndex].Y = y;

            while (_count > 2 && nowMs - _samples[_head].TimeMs > WindowMs)
            {
                _head = (_head + 1) % Capacity;
                _count--;
            }
        }

        internal Sample Get(int logicalIndex)
        {
            return _samples[(_head + logicalIndex) % Capacity];
        }
    }
}