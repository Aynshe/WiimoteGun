using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;

namespace WiimoteGun
{
    /// <summary>
    /// EN: [V57d] Persistent high-frequency frame pipe to HmHost (UMDF2 virtual input).
    ///     One connection is kept open and reused for all players' mouse/keyboard
    ///     frames; auto-reconnects silently and drops frames while the host is down.
    /// FR: [V57d] Pipe persistant haute fréquence vers HmHost (entrée virtuelle UMDF2).
    ///     Une connexion unique réutilisée pour les frames souris/clavier de tous les
    ///     joueurs ; reconnexion silencieuse et frames abandonnées tant que l'hôte est absent.
    /// </summary>
    internal static class HmFrameClient
    {
        private const string HostPipeName = "WiimoteGunHmHost";
        private const int FrameQueueCapacity = 1024;
        private const int DequeueWaitMs = 250;
        private const int HeartbeatIntervalMs = 1000;
        private const int BacklogQueueWarningThreshold = 128;
        private const double BacklogLatencyWarningMs = 50.0;

        private static readonly HmFrameQueue _frames = new HmFrameQueue(FrameQueueCapacity);
        private static readonly HmFrameDeduplicator _deduplicator = new HmFrameDeduplicator();
        private static readonly HmLatencyTracker _queueLatency = new HmLatencyTracker();
        private static readonly HmLatencyTracker _writeLatency = new HmLatencyTracker();
        private static readonly Thread _writerThread;
        private static NamedPipeClientStream _pipe;
        private static StreamWriter _writer;
        private static StreamReader _reader;
        private static bool _binaryActive;
        private static volatile bool _forceLegacy;
        private static DateTime _lastWarnUtc = DateTime.MinValue;
        private static DateTime _lastHeartbeatUtc = DateTime.MinValue;
        private static DateTime _nextConnectAttemptUtc = DateTime.MinValue;
        private static volatile bool _restartRequested;
        private static long _textFramesSent;
        private static long _binaryFramesSent;
        private static long _connectionCount;
        private static long _saturationCount;
        private static DateTime _lastStatsUtc = DateTime.MinValue;
        private static DateTime _lastBacklogWarningUtc = DateTime.MinValue;

        static HmFrameClient()
        {
            _writerThread = new Thread(WriterLoop) { IsBackground = true, Name = "HmFrameWriter" };
            _writerThread.Start();
        }

        /// <summary>EN: Absolute mouse frame (x/y 0..32767, btn bits: 1=Left 2=Right 4=Middle) / FR: Frame souris absolue</summary>
        public static void SendMouse(int playerIndex, int x, int y, int buttons, int wheel)
        {
            if (IsBinaryRequested())
            {
                SendBinary(HmBinaryProtocol.CreateMouse(playerIndex, x, y, buttons, wheel, false),
                    HmFrameKind.MouseAbsolute, playerIndex, buttons, wheel == 0);
                return;
            }
            Send(string.Format(CultureInfo.InvariantCulture, "MOUSE:{0}:{1}:{2}:{3}:{4}", playerIndex, x, y, buttons, wheel),
                HmFrameKind.MouseAbsolute, playerIndex, buttons, wheel == 0);
        }

        /// <summary>EN: Relative mouse frame (dX/dY in sbyte range) / FR: Frame souris relative</summary>
        public static void SendMouseRelative(int playerIndex, int dx, int dy, int buttons, int wheel)
        {
            if (IsBinaryRequested())
            {
                SendBinary(HmBinaryProtocol.CreateMouse(playerIndex, dx, dy, buttons, wheel, true),
                    HmFrameKind.MouseRelative, playerIndex, buttons, false);
                return;
            }
            Send(string.Format(CultureInfo.InvariantCulture, "MOUSER:{0}:{1}:{2}:{3}:{4}", playerIndex, dx, dy, buttons, wheel),
                HmFrameKind.MouseRelative, playerIndex, buttons, false);
        }

        /// <summary>EN: Keyboard frame (HID modifier bits + up to 6 HID codes) / FR: Frame clavier</summary>
        public static void SendKeys(int playerIndex, int modifiers, byte[] keyCodes)
        {
            if (IsBinaryRequested())
            {
                SendBinary(HmBinaryProtocol.CreateKeyboard(playerIndex, modifiers, keyCodes),
                    HmFrameKind.Keyboard, playerIndex, modifiers, false);
                return;
            }
            string keys = (keyCodes == null) ? "" : string.Join(",", keyCodes);
            Send(string.Format(CultureInfo.InvariantCulture, "KEYS:{0}:{1}:{2}", playerIndex, modifiers, keys),
                HmFrameKind.Keyboard, playerIndex, modifiers, false);
        }

        /// <summary>
        /// [V57g] EN: DInput gamepad frame - the vmulti Joystick report 0x06 payload:
        ///     throttle 0..255, x/y signed -127..127, hat 0..8 (8 = neutral, the app
        ///     mirrors the DPad to button bits 12..15), rx/ry 0..255 (center 128),
        ///     buttons 0..65535.
        ///     FR: Frame gamepad DInput - la charge du rapport Joystick vmulti 0x06 :
        ///     throttle 0..255, x/y signés -127..127, hat 0..8 (8 = neutre, l'app
        ///     reflète le DPad sur les bits boutons 12..15), rx/ry 0..255 (centre 128),
        ///     boutons 0..65535.
        /// </summary>
        public static void SendGamepadRaw(int playerIndex, int throttle, int x, int y, int hat, int rx, int ry, int buttons)
        {
            if (IsBinaryRequested())
            {
                SendBinary(HmBinaryProtocol.CreateGamepad(playerIndex, throttle, x, y, hat, rx, ry, buttons),
                    HmFrameKind.Gamepad, playerIndex, buttons, true);
                return;
            }
            Send(string.Format(CultureInfo.InvariantCulture, "GP:{0}:{1}:{2}:{3}:{4}:{5}:{6}:{7}",
                playerIndex, throttle, x, y, hat, rx, ry, buttons),
                HmFrameKind.Gamepad, playerIndex, buttons, true);
        }

        /// <summary>
        /// [V57g] EN: XInput gamepad frame (Xbox 360 wired profile): sticks and triggers
        ///     0..65535 (center 32768 for sticks, 0 = released for triggers), hat = HMHat
        ///     octant 0..8, buttons = HMButton bitmask.
        ///     FR: Frame gamepad XInput (profil Xbox 360 filaire) : sticks et gâchettes
        ///     0..65535 (centre 32768 pour les sticks, 0 = relâché pour les gâchettes),
        ///     hat = octant HMHat 0..8, boutons = masque HMButton.
        /// </summary>
        public static void SendGamepadXInput(int playerIndex, int lx, int ly, int rx, int ry, int lt, int rt, int hat, int buttons)
        {
            if (IsBinaryRequested())
            {
                SendBinary(HmBinaryProtocol.CreateGamepadXInput(playerIndex, lx, ly, rx, ry, lt, rt, hat, buttons),
                    HmFrameKind.GamepadXInput, playerIndex, buttons, true);
                return;
            }
            Send(string.Format(CultureInfo.InvariantCulture, "GPX:{0}:{1}:{2}:{3}:{4}:{5}:{6}:{7}:{8}",
                playerIndex, lx, ly, rx, ry, lt, rt, hat, buttons),
                HmFrameKind.GamepadXInput, playerIndex, buttons, true);
        }

        private static void Send(string message, HmFrameKind kind, int playerIndex, int buttonState, bool allowCoalesce)
        {
            if (allowCoalesce && !_deduplicator.ShouldEnqueue(kind, playerIndex, message, DateTime.UtcNow.Ticks))
                return;

            if (_frames.Enqueue(message, kind, playerIndex, buttonState, allowCoalesce))
                return;

            _frames.Clear();
            System.Threading.Interlocked.Increment(ref _saturationCount);
            _restartRequested = true;
            WarnThrottled("frame queue saturated; transport reset requested");
        }

        private static bool IsBinaryRequested()
        {
            return !_forceLegacy && HidTransportSettings.Current.UseBinaryHidTransport;
        }

        private static void SendBinary(byte[] frame, HmFrameKind kind, int playerIndex, int buttonState, bool allowCoalesce)
        {
            if (allowCoalesce && !_deduplicator.ShouldEnqueueBinary(kind, playerIndex, frame, DateTime.UtcNow.Ticks))
                return;

            if (_frames.EnqueueBinary(frame, kind, playerIndex, buttonState, allowCoalesce))
                return;

            _frames.Clear();
            System.Threading.Interlocked.Increment(ref _saturationCount);
            _restartRequested = true;
            WarnThrottled("binary frame queue saturated; transport reset requested");
        }

        private static void WriterLoop()
        {
            while (true)
            {
                try
                {
                    if (_restartRequested)
                    {
                        _restartRequested = false;
                        _deduplicator.Reset();
                        Close();
                    }
                    if (_writer != null && _binaryActive != IsBinaryRequested())
                    {
                        _frames.Clear();
                        Close();
                    }

                    HmFrameMessage message;
                    if (_frames.TryDequeue(out message, DequeueWaitMs))
                    {
                        long writeStart = Stopwatch.GetTimestamp();
                        _queueLatency.Add(writeStart - message.Timestamp);
                        bool frameWritten = false;
                        if (EnsureConnected())
                        {
                            if (_binaryActive)
                            {
                                if (message.Binary != null)
                                {
                                    _pipe.Write(message.Binary, 0, message.Binary.Length);
                                    _pipe.Flush();
                                    _binaryFramesSent++;
                                    frameWritten = true;
                                }
                            }
                            else if (message.Text != null)
                            {
                                _writer.WriteLine(message.Text);
                                _textFramesSent++;
                                frameWritten = true;
                            }
                            if (frameWritten)
                                _writeLatency.Add(Stopwatch.GetTimestamp() - writeStart);
                            SendHeartbeatIfDue();
                        }
                    }
                    else
                    {
                        SendHeartbeatIfDue();
                    }
                    MaybeLogStats();
                }
                catch (Exception ex)
                {
                    Close();
                    WarnThrottled("writer failed: " + ex.Message);
                }
            }
        }

        private static void MaybeLogStats()
        {
            if (_textFramesSent == 0 && _binaryFramesSent == 0 && _saturationCount == 0)
                return;
            if ((DateTime.UtcNow - _lastStatsUtc).TotalSeconds < 10)
                return;

            _lastStatsUtc = DateTime.UtcNow;
            var queue = _queueLatency.Snapshot();
            var write = _writeLatency.Snapshot();
            SimpleLogger.Instance.Info(string.Format(CultureInfo.InvariantCulture,
                "[HmFrameClient] Stats text={0} binary={1} accepted={2} coalesced={3} dedup={4} queueHigh={5} saturations={6} connections={7} | queueMs mean={8:F2} p50={9:F2} p95={10:F2} p99={11:F2} max={12:F2} | pipeMs mean={13:F2} p50={14:F2} p95={15:F2} p99={16:F2} max={17:F2} | queueNow={18}",
                _textFramesSent, _binaryFramesSent, _frames.TotalEnqueued, _frames.TotalCoalesced,
                _deduplicator.SuppressedCount, _frames.HighWaterMark,
                System.Threading.Interlocked.Read(ref _saturationCount), _connectionCount,
                queue.MeanMs, queue.P50Ms, queue.P95Ms, queue.P99Ms, queue.MaxMs,
                write.MeanMs, write.P50Ms, write.P95Ms, write.P99Ms, write.MaxMs, _frames.Count));
            MaybeWarnBacklog(queue, write);
        }

        private static void MaybeWarnBacklog(HmLatencySnapshot queue, HmLatencySnapshot write)
        {
            int current = _frames.Count;
            if (current < BacklogQueueWarningThreshold &&
                queue.MaxMs <= BacklogLatencyWarningMs && write.MaxMs <= BacklogLatencyWarningMs)
                return;
            if ((DateTime.UtcNow - _lastBacklogWarningUtc).TotalSeconds < 60)
                return;

            _lastBacklogWarningUtc = DateTime.UtcNow;
            SimpleLogger.Instance.Warning(string.Format(CultureInfo.InvariantCulture,
                "[HmFrameClient] Transport backlog/latency spike: queueNow={0} queueHigh={1} queueMaxMs={2:F2} pipeMaxMs={3:F2} saturations={4} (transient during device lifecycle stress)",
                current, _frames.HighWaterMark, queue.MaxMs, write.MaxMs,
                System.Threading.Interlocked.Read(ref _saturationCount)));
        }

        private static void SendHeartbeatIfDue()
        {
            if (_writer == null ||
                (DateTime.UtcNow - _lastHeartbeatUtc).TotalMilliseconds < HeartbeatIntervalMs)
                return;

            if (_binaryActive)
            {
                byte[] heartbeat = HmBinaryProtocol.CreateHeartbeat();
                _pipe.Write(heartbeat, 0, heartbeat.Length);
                _pipe.Flush();
            }
            else
            {
                _writer.WriteLine("HB");
            }
            _lastHeartbeatUtc = DateTime.UtcNow;
        }

        private static bool EnsureConnected()
        {
            if (_writer != null)
                return true;
            if (DateTime.UtcNow < _nextConnectAttemptUtc)
                return false;
            try
            {
                _pipe = new NamedPipeClientStream(".", HostPipeName, PipeDirection.InOut);
                _pipe.Connect(200);
                _writer = new StreamWriter(_pipe) { AutoFlush = true };
                _binaryActive = false;

                if (IsBinaryRequested())
                {
                    _binaryActive = TryNegotiateBinary();
                    if (_writer == null) return false;
                }

                _deduplicator.Reset();
                _lastHeartbeatUtc = DateTime.MinValue;
                _connectionCount++;
                SimpleLogger.Instance.Info("[HmFrameClient] Connected to HmHost pipe in " + (_binaryActive ? "HM2 binary" : "legacy text") + " mode.");
                return true;
            }
            catch (Exception ex)
            {
                _nextConnectAttemptUtc = DateTime.UtcNow.AddMilliseconds(500);
                Close();
                WarnThrottled("connect failed: " + ex.GetType().Name);
                return false;
            }
        }

        private static bool TryNegotiateBinary()
        {
            try
            {
                _writer.WriteLine(HmBinaryProtocol.Handshake);
                _reader = new StreamReader(_pipe, System.Text.Encoding.UTF8, false, 128, true);
                Task<string> handshakeTask = _reader.ReadLineAsync();
                if (!handshakeTask.Wait(1500))
                    throw new TimeoutException("HM2 handshake timed out.");

                if (string.Equals(handshakeTask.Result, HmBinaryProtocol.HandshakeResponse, StringComparison.Ordinal))
                    return true;

                _forceLegacy = true;
                _frames.Clear();
                _reader.Dispose();
                _reader = null;
                SimpleLogger.Instance.Warning("[HmFrameClient] HM2 was not accepted; using legacy text mode.");
                return false;
            }
            catch (Exception ex)
            {
                _forceLegacy = true;
                _frames.Clear();
                Close();
                WarnThrottled("HM2 negotiation failed; legacy text mode will be used: " + ex.GetType().Name);
                return false;
            }
        }

        private static void Close()
        {
            try { if (_reader != null) _reader.Dispose(); } catch { }
            try { if (_writer != null) _writer.Dispose(); } catch { }
            try { if (_pipe != null) _pipe.Dispose(); } catch { }
            _reader = null;
            _writer = null;
            _pipe = null;
            _binaryActive = false;
        }

        private static void WarnThrottled(string message)
        {
            // EN: At most one warning per minute to avoid flooding the log at 60-240 frames/s
            // FR: Au plus une alerte par minute pour ne pas noyer le log à 60-240 frames/s
            if ((DateTime.UtcNow - _lastWarnUtc).TotalSeconds < 60)
                return;
            _lastWarnUtc = DateTime.UtcNow;
            SimpleLogger.Instance.Debug("[HmFrameClient] " + message + " (HmHost pipe not reachable?)");
        }
    }
}