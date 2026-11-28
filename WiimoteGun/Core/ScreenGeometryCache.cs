using Microsoft.Win32;
using System.Windows.Forms;

namespace WiimoteGun
{
    /// <summary>
    /// Caches WinForms display geometry for the input hot path. The snapshot is
    /// invalidated by DisplaySettingsChanged and by the selected-monitor option.
    /// Call Initialize from the UI thread during application startup.
    /// </summary>
    internal static class ScreenGeometryCache
    {
        private static readonly object _sync = new object();
        private static Screen[] _screens;
        private static System.Drawing.Rectangle? _virtualBounds;
        private static bool _subscribed;

        internal static void Initialize()
        {
            lock (_sync)
            {
                EnsureSubscribed();
                if (_screens == null)
                    _screens = Screen.AllScreens;
            }
        }

        internal static Screen[] GetScreens()
        {
            lock (_sync)
            {
                EnsureSubscribed();
                if (_screens == null)
                {
                    _screens = Screen.AllScreens;
                    _virtualBounds = SystemInformation.VirtualScreen;
                }
                return _screens;
            }
        }

        internal static System.Drawing.Rectangle GetVirtualScreenBounds()
        {
            lock (_sync)
            {
                EnsureSubscribed();
                if (!_virtualBounds.HasValue)
                {
                    _screens = Screen.AllScreens;
                    _virtualBounds = SystemInformation.VirtualScreen;
                }
                return _virtualBounds.Value;
            }
        }

        internal static void Invalidate()
        {
            lock (_sync)
            {
                _screens = null;
                _virtualBounds = null;
            }
        }

        private static void EnsureSubscribed()
        {
            if (_subscribed) return;
            SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
            _subscribed = true;
        }

        private static void OnDisplaySettingsChanged(object sender, System.EventArgs e)
        {
            Invalidate();
        }
    }
}