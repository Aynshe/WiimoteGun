using System;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;

namespace WiimoteGun.Service
{
    /// <summary>
    /// EN: Real identity of a named-pipe client. The declared PID is never trusted.
    ///     FR: Identité réelle d’un client de pipe nommé. Le PID déclaré n’est jamais
    ///     utilisé comme preuve d’identité.
    /// </summary>
    internal sealed class PipeClientIdentity
    {
        internal const string ExpectedClientFileName = "WiimoteGun.exe";
        private const string ServiceProjectDirectoryName = "WiimoteGun.Service";
        private static readonly TimeSpan ProcessStartTimeTolerance = TimeSpan.FromSeconds(1);

        private PipeClientIdentity()
        {
        }

        public int Pid { get; private set; }
        public string UserSid { get; private set; }
        public int SessionId { get; private set; }
        public string ExePath { get; private set; }
        public DateTime ExeStartTimeUtc { get; private set; }
        public bool IsExpectedClient { get; private set; }

        public bool Matches(PipeClientIdentity other)
        {
            return other != null &&
                   Pid == other.Pid &&
                   SessionId == other.SessionId &&
                   string.Equals(UserSid, other.UserSid, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(ExePath, other.ExePath, StringComparison.OrdinalIgnoreCase) &&
                   Math.Abs((ExeStartTimeUtc - other.ExeStartTimeUtc).TotalMilliseconds) <=
                       ProcessStartTimeTolerance.TotalMilliseconds;
        }

        public static string GetExpectedClientPath()
        {
            DirectoryInfo serviceProject = FindServiceProjectDirectory();
            string serviceRoot = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            DirectoryInfo installRoot = serviceProject == null
                ? new DirectoryInfo(serviceRoot).Parent
                : serviceProject.Parent;

            return Path.Combine(installRoot == null ? serviceRoot : installRoot.FullName, ExpectedClientFileName);
        }

        public static bool TryCapture(NamedPipeServerStream pipe, out PipeClientIdentity identity, out string reason)
        {
            identity = null;
            reason = null;

            uint clientProcessId;
            if (pipe == null ||
                !GetNamedPipeClientProcessId(pipe.SafePipeHandle.DangerousGetHandle(), out clientProcessId))
            {
                reason = "GetNamedPipeClientProcessId failed with Win32 error " + Marshal.GetLastWin32Error();
                return false;
            }

            uint clientSessionId;
            if (!GetNamedPipeClientSessionId(pipe.SafePipeHandle.DangerousGetHandle(), out clientSessionId))
            {
                reason = "GetNamedPipeClientSessionId failed with Win32 error " + Marshal.GetLastWin32Error();
                return false;
            }

            int pid = (int)clientProcessId;
            if (pid <= 0)
            {
                reason = "invalid client PID " + clientProcessId;
                return false;
            }

            string exePath;
            DateTime startTimeUtc;
            int processSessionId;
            try
            {
                using (Process process = Process.GetProcessById(pid))
                {
                    exePath = process.MainModule == null ? null : process.MainModule.FileName;
                    startTimeUtc = process.StartTime.ToUniversalTime();
                    processSessionId = process.SessionId;
                }
            }
            catch (Exception ex)
            {
                reason = "client process " + pid + " is not accessible: " + ex.Message;
                return false;
            }

            string userSid = null;
            try
            {
                pipe.RunAsClient(delegate
                {
                    using (WindowsIdentity current = WindowsIdentity.GetCurrent(true))
                    {
                        if (current != null && current.User != null)
                            userSid = current.User.Value;
                    }
                });
            }
            catch (Exception ex)
            {
                reason = "client token is not accessible: " + ex.Message;
                return false;
            }

            if (string.IsNullOrEmpty(userSid) || string.IsNullOrEmpty(exePath))
            {
                reason = "client token or executable path is empty";
                return false;
            }

            string normalizedPath;
            try
            {
                normalizedPath = Path.GetFullPath(exePath);
            }
            catch (Exception ex)
            {
                reason = "invalid client executable path: " + ex.Message;
                return false;
            }

            bool expectedPath = IsExpectedClientPath(normalizedPath);
            uint activeConsoleSession = GetActiveConsoleSessionId();
            bool expectedSession = processSessionId == (int)clientSessionId &&
                                   activeConsoleSession != uint.MaxValue &&
                                   clientSessionId == activeConsoleSession;

            identity = new PipeClientIdentity
            {
                Pid = pid,
                UserSid = userSid,
                SessionId = (int)clientSessionId,
                ExePath = normalizedPath,
                ExeStartTimeUtc = startTimeUtc,
                IsExpectedClient = expectedPath && expectedSession
            };

            if (!identity.IsExpectedClient)
            {
                reason = !expectedPath
                    ? "client executable is not an approved WiimoteGun.exe path"
                    : "client is not running in the active console session";
                return false;
            }

            return true;
        }

        public static bool IsSameProcess(int pid, DateTime exeStartTimeUtc, string expectedExePath)
        {
            try
            {
                using (Process process = Process.GetProcessById(pid))
                {
                    string currentPath = process.MainModule == null ? null : process.MainModule.FileName;
                    return !string.IsNullOrEmpty(currentPath) &&
                           string.Equals(Path.GetFullPath(currentPath), expectedExePath, StringComparison.OrdinalIgnoreCase) &&
                           Math.Abs((process.StartTime.ToUniversalTime() - exeStartTimeUtc).TotalMilliseconds) <=
                               ProcessStartTimeTolerance.TotalMilliseconds;
                }
            }
            catch
            {
                return false;
            }
        }

        private static bool IsExpectedClientPath(string exePath)
        {
            if (!string.Equals(Path.GetFileName(exePath), ExpectedClientFileName, StringComparison.OrdinalIgnoreCase))
                return false;

            if (string.Equals(exePath, Path.GetFullPath(GetExpectedClientPath()), StringComparison.OrdinalIgnoreCase))
                return true;

            DirectoryInfo serviceProject = FindServiceProjectDirectory();
            if (serviceProject == null || serviceProject.Parent == null)
                return false;

            string developmentAppBin = Path.GetFullPath(Path.Combine(
                serviceProject.Parent.FullName, "WiimoteGun", "bin")) + Path.DirectorySeparatorChar;
            return exePath.StartsWith(developmentAppBin, StringComparison.OrdinalIgnoreCase);
        }

        private static DirectoryInfo FindServiceProjectDirectory()
        {
            try
            {
                var current = new DirectoryInfo(Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory));
                while (current != null)
                {
                    if (string.Equals(current.Name, ServiceProjectDirectoryName, StringComparison.OrdinalIgnoreCase))
                        return current;
                    current = current.Parent;
                }
            }
            catch
            {
            }
            return null;
        }

        internal static uint GetActiveConsoleSessionId()
        {
            return WTSGetActiveConsoleSessionId();
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientProcessId(IntPtr pipe, out uint clientProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientSessionId(IntPtr pipe, out uint clientSessionId);

        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();
    }
}