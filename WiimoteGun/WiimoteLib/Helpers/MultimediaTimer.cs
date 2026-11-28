using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;

namespace WiimoteLib.Helpers
{
    public class MultimediaTimer
    {
        private readonly int _interval;
        private readonly ElapsedTimerDelegate _elapsedTimerHandler;
        private readonly object _sync = new object();
        private int _callbackRunning;
        private int _timerId;
        private bool _periodStarted;
        private TimerEventHandler _handler;

        public MultimediaTimer(int intervalMS, ElapsedTimerDelegate callback)
        {
            if (intervalMS <= 0) throw new ArgumentOutOfRangeException("intervalMS");
            _interval = intervalMS;
            _elapsedTimerHandler = callback ?? throw new ArgumentNullException("callback");
        }

        public delegate void ElapsedTimerDelegate();

        private void TimerHandler(int id, int msg, IntPtr user, int dw1, int dw2)
        {
            if (Interlocked.CompareExchange(ref _callbackRunning, 1, 0) != 0)
                return;

            try
            {
                if (_timerId != 0)
                    _elapsedTimerHandler();
            }
            catch (Exception ex)
            {
                // A native timer callback must never escape into the multimedia thread.
                Debug.WriteLine("[MultimediaTimer] Callback error: " + ex);
            }
            finally
            {
                Interlocked.Exchange(ref _callbackRunning, 0);
            }
        }

        public void Start()
        {
            lock (_sync)
            {
                if (_timerId != 0) return;
                if (!_periodStarted)
                {
                    int periodResult = TimeBeginPeriod(1);
                    if (periodResult != 0)
                        throw new InvalidOperationException("timeBeginPeriod failed with error " + periodResult);
                    _periodStarted = true;
                }

                _handler = new TimerEventHandler(TimerHandler);
                _timerId = timeSetEvent(_interval, 0, _handler, IntPtr.Zero, EVENT_TYPE);
                if (_timerId == 0)
                {
                    TimeEndPeriod(1);
                    _periodStarted = false;
                    _handler = null;
                    throw new InvalidOperationException("timeSetEvent failed.");
                }
            }
        }

        public void Stop()
        {
            lock (_sync)
            {
                int timerId = _timerId;
                _timerId = 0;
                if (timerId != 0)
                    TimeKillEvent(timerId);
                _handler = null;

                if (_periodStarted)
                {
                    TimeEndPeriod(1);
                    _periodStarted = false;
                }
            }
        }

        private delegate void TimerEventHandler(int id, int msg, IntPtr user, int dw1, int dw2);

        private const int TIME_PERIODIC = 1;
        private const int EVENT_TYPE = TIME_PERIODIC;

        [DllImport("winmm.dll")]
        private static extern int timeSetEvent(int delay, int resolution, TimerEventHandler handler, IntPtr user, int eventType);

        [DllImport("winmm.dll", EntryPoint = "timeKillEvent")]
        private static extern int TimeKillEvent(int id);

        [DllImport("winmm.dll", EntryPoint = "timeBeginPeriod")]
        private static extern int TimeBeginPeriod(int msec);

        [DllImport("winmm.dll", EntryPoint = "timeEndPeriod")]
        private static extern int TimeEndPeriod(int msec);
    }
}