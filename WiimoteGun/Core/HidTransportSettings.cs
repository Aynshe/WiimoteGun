using System.Threading;

namespace WiimoteGun
{
    internal sealed class HidTransportSnapshot
    {
        internal HidTransportSnapshot(bool useBinary, bool enableVirtualPolling, int pollingRate, int pollingRateV2)
        {
            UseBinaryHidTransport = useBinary;
            EnableVirtualPolling = enableVirtualPolling;
            VirtualPollingRate = pollingRate;
            VirtualPollingRateV2 = pollingRateV2;
        }

        internal readonly bool UseBinaryHidTransport;
        internal readonly bool EnableVirtualPolling;
        internal readonly int VirtualPollingRate;
        internal readonly int VirtualPollingRateV2;
    }

    internal static class HidTransportSettings
    {
        private static HidTransportSnapshot _current =
            new HidTransportSnapshot(true, false, 500, 500);

        internal static HidTransportSnapshot Current
        {
            get { return Volatile.Read(ref _current); }
        }

        internal static void Refresh(Options options)
        {
            if (options == null) return;
            Volatile.Write(ref _current, new HidTransportSnapshot(
                options.UseBinaryHidTransport,
                options.EnableVirtualPolling,
                options.VirtualPollingRate,
                options.VirtualPollingRateV2));
        }
    }
}