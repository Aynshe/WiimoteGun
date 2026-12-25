using System;
using System.Runtime.InteropServices;
using WiimoteGun.Common.Win32;

namespace WiimoteGun
{
    /// <summary>
    /// Virtual mouse implementation using mouse_event API (single-player legacy mode)
    /// (EN/FR: Implémentation souris virtuelle utilisant mouse_event (mode legacy mono-joueur))
    /// </summary>
    internal class VirtualSendInputMouse : IVirtualMouse
    {
        // Win32 mouse_event and SendInput APIs (EN/FR: APIs Win32 mouse_event et SendInput)
        [StructLayout(LayoutKind.Sequential)]
        private struct MOUSEINPUT
        {
            public int dx;
            public int dy;
            public uint mouseData;
            public uint dwFlags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct INPUT
        {
            public int type;
            public MOUSEINPUT mi;
        }

        private const int INPUT_MOUSE = 0;
        private const uint MOUSEEVENTF_MOVE = 0x0001;
        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_RIGHTDOWN = 0x0008;
        private const uint MOUSEEVENTF_RIGHTUP = 0x0010;
        private const uint MOUSEEVENTF_MIDDLEDOWN = 0x0020;
        private const uint MOUSEEVENTF_MIDDLEUP = 0x0040;
        private const uint MOUSEEVENTF_WHEEL = 0x0800;
        private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;
        private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
        private const int WHEEL_DELTA = 120;

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint dwFlags, int dx, int dy, uint dwData, UIntPtr dwExtraInfo);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int X, int Y);

        // State tracking (EN/FR: Suivi d'état)
        private bool _lastLeftButton = false;
        private bool _lastRightButton = false;
        private bool _lastMiddleButton = false;
        private int _lastX = -1;
        private int _lastY = -1;

        // Event for rumble integration (EN/FR: Événement pour intégration vibration)
        public event Action<bool> OnLeftMouseButtonChanged;

        public VirtualSendInputMouse()
        {
            SimpleLogger.Instance.Info("VirtualSendInputMouse initialized (mouse_event mode - single player)");
        }

        public void UpdateMouse(int x, int y, bool leftButton, bool rightButton, bool middleButton, bool moveCursor = true, bool isAbsolute = true, int wheel = 0)
        {
            try
            {
                // Atomic SendInput construction (EN/FR: Construction d'un SendInput atomique)
                // Combine movement and button flags in a single operation
                // (EN/FR : Combiner mouvement et boutons en une seule opération)
                uint sendInputFlags = 0;
                bool needsUpdate = false;

                if (moveCursor)
                {
                    sendInputFlags |= MOUSEEVENTF_MOVE;
                    if (isAbsolute)
                    {
                        sendInputFlags |= MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK;
                    }
                    needsUpdate = true;
                }

                if (leftButton != _lastLeftButton)
                {
                    sendInputFlags |= leftButton ? MOUSEEVENTF_LEFTDOWN : MOUSEEVENTF_LEFTUP;
                    _lastLeftButton = leftButton;
                    needsUpdate = true;
                    OnLeftMouseButtonChanged?.Invoke(leftButton);
                }

                if (rightButton != _lastRightButton)
                {
                    sendInputFlags |= rightButton ? MOUSEEVENTF_RIGHTDOWN : MOUSEEVENTF_RIGHTUP;
                    _lastRightButton = rightButton;
                    needsUpdate = true;
                }

                if (middleButton != _lastMiddleButton)
                {
                    sendInputFlags |= middleButton ? MOUSEEVENTF_MIDDLEDOWN : MOUSEEVENTF_MIDDLEUP;
                    _lastMiddleButton = middleButton;
                    needsUpdate = true;
                }

                int inputCount = (needsUpdate ? 1 : 0) + (wheel != 0 ? 1 : 0);
                if (inputCount == 0)
                    return;

                INPUT[] inputs = new INPUT[inputCount];
                int idx = 0;

                if (needsUpdate)
                {
                    int dx = 0;
                    int dy = 0;

                    if (isAbsolute)
                    {
                        // Modern Atomic SendInput (MOVE | ABSOLUTE | BUTTONS)
                        var screen = ScreenGeometryCache.GetScreens()[Options.Instance.MonitorId];
                        int screenPixelX = (int)((x / 65535.0) * screen.Bounds.Width) + screen.Bounds.Left;
                        int screenPixelY = (int)((y / 65535.0) * screen.Bounds.Height) + screen.Bounds.Top;

                        var virtualBounds = ScreenGeometryCache.GetVirtualScreenBounds();
                        int totalWidth = virtualBounds.Width;
                        int totalHeight = virtualBounds.Height;
                        int virtualLeft = virtualBounds.Left;
                        int virtualTop = virtualBounds.Top;

                        dx = (int)(((screenPixelX - virtualLeft) * 65535.0) / totalWidth);
                        dy = (int)(((screenPixelY - virtualTop) * 65535.0) / totalHeight);
                        dx = Math.Max(0, Math.Min(65535, dx));
                        dy = Math.Max(0, Math.Min(65535, dy));

                        if (moveCursor)
                        {
                            _lastX = screenPixelX;
                            _lastY = screenPixelY;
                        }
                    }
                    else
                    {
                        // In relative mode, x and y are treated as pixel deltas (EN/FR: En mode relatif, x et y sont des deltas de pixels)
                        dx = x;
                        dy = y;
                    }

                    inputs[idx].type = INPUT_MOUSE;
                    inputs[idx].mi.dx = dx;
                    inputs[idx].mi.dy = dy;
                    inputs[idx].mi.mouseData = 0;
                    inputs[idx].mi.dwFlags = sendInputFlags;
                    inputs[idx].mi.time = 0;
                    inputs[idx].mi.dwExtraInfo = IntPtr.Zero;
                    idx++;
                }

                if (wheel != 0)
                {
                    inputs[idx].type = INPUT_MOUSE;
                    inputs[idx].mi.dx = 0;
                    inputs[idx].mi.dy = 0;
                    inputs[idx].mi.mouseData = unchecked((uint)(wheel * WHEEL_DELTA));
                    inputs[idx].mi.dwFlags = MOUSEEVENTF_WHEEL;
                    inputs[idx].mi.time = 0;
                    inputs[idx].mi.dwExtraInfo = IntPtr.Zero;
                }

                SendInput((uint)inputCount, inputs, Marshal.SizeOf(typeof(INPUT)));
            }
            catch (Exception ex)
            {
                SimpleLogger.Instance.Error($"VirtualSendInputMouse error: {ex.Message}");
            }
        }

        /// <summary>
        /// EN: Release all mouse buttons immediately.
        /// FR: Relâcher tous les boutons de la souris immédiatement.
        /// </summary>
        public void ResetAll()
        {
            try
            {
                uint releaseFlags = 0;
                if (_lastLeftButton) { releaseFlags |= MOUSEEVENTF_LEFTUP; _lastLeftButton = false; }
                if (_lastRightButton) { releaseFlags |= MOUSEEVENTF_RIGHTUP; _lastRightButton = false; }
                if (_lastMiddleButton) { releaseFlags |= MOUSEEVENTF_MIDDLEUP; _lastMiddleButton = false; }

                if (releaseFlags != 0)
                {
                    INPUT[] inputs = new INPUT[1];
                    inputs[0].type = INPUT_MOUSE;
                    inputs[0].mi.dx = 0;
                    inputs[0].mi.dy = 0;
                    inputs[0].mi.mouseData = 0;
                    inputs[0].mi.dwFlags = releaseFlags;
                    inputs[0].mi.time = 0;
                    inputs[0].mi.dwExtraInfo = IntPtr.Zero;

                    SendInput(1, inputs, Marshal.SizeOf(typeof(INPUT)));
                }
            }
            catch (Exception ex)
            {
                SimpleLogger.Instance.Error($"VirtualSendInputMouse ResetAll error: {ex.Message}");
            }
        }

        public void Dispose()
        {
            ResetAll();
            SimpleLogger.Instance.Info("VirtualSendInputMouse disposed");
        }
    }
}
