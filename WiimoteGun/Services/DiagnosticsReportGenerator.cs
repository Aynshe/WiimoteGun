using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;

namespace WiimoteGun
{
    internal sealed class DiagnosticsLogAnalysis
    {
        internal string FilePath;
        internal bool IncludesRotatedLog;
        internal readonly List<string> RotatedFilePaths = new List<string>();
        internal int LineCount;
        internal int ErrorCount;
        internal int WarningCount;
        internal string LatestMode = "unknown";
        internal long LatestBinaryFrames;
        internal long MaxQueueHigh;
        internal long MaxSaturations;
        internal long? LatestQueueNow;
        internal readonly List<string> RecentErrors = new List<string>();
        internal readonly List<string> RecentStats = new List<string>();
        internal string LastForeground;
        internal string LastGameEvent;
        internal readonly System.Collections.Generic.List<DiagnosticsSession> Sessions = new System.Collections.Generic.List<DiagnosticsSession>();
    }

    internal sealed class DiagnosticsSession
    {
        internal int Index;
        internal string StartTime;
        internal string EndTime;
        internal int ErrorCount;
        internal int WarningCount;
        internal string LatestMode = "unknown";
        internal long LatestBinaryFrames;
        internal long MaxQueueHigh;
        internal long MaxSaturations;
        internal long? LatestQueueNow;
        internal readonly System.Collections.Generic.List<string> RecentStats = new System.Collections.Generic.List<string>();
        internal readonly System.Collections.Generic.List<DiagnosticsDevice> Devices = new System.Collections.Generic.List<DiagnosticsDevice>();
    }

    internal sealed class DiagnosticsDevice
    {
        internal string Id;
        internal string Kind;
        internal string FirstSeen;
        internal string Evidence;
    }

    internal sealed class DiagnosticsReportResult
    {
        internal string ZipPath;
        internal int TotalErrors;
        internal int TotalWarnings;
        internal readonly List<string> MissingLogs = new List<string>();
    }

    /// <summary>
    /// Creates a compact, shareable report and bundles the raw logs. The report
    /// directory and application directory are injectable for isolated tests.
    /// </summary>
    internal static class DiagnosticsReportGenerator
    {
        private static List<string> GetLogGenerationPaths(string filePath)
        {
            var paths = new List<string>();
            foreach (string suffix in new[] { ".old", ".old2", ".old1" })
            {
                string rotatedPath = filePath + suffix;
                if (File.Exists(rotatedPath)) paths.Add(rotatedPath);
            }
            if (File.Exists(filePath)) paths.Add(filePath);
            return paths;
        }

        internal static DiagnosticsReportResult Generate(string description, string applicationDirectory = null, string outputDirectory = null)
        {
            string appDir = string.IsNullOrEmpty(applicationDirectory)
                ? AppDomain.CurrentDomain.BaseDirectory
                : applicationDirectory;
            string reportDir = string.IsNullOrEmpty(outputDirectory)
                ? Path.Combine(appDir, "Diagnostics")
                : outputDirectory;
            Directory.CreateDirectory(reportDir);

            var app = AnalyzeLogFile(Path.Combine(appDir, "WiimoteGun.log"));
            var service = AnalyzeLogFile(Path.Combine(appDir, "WiimoteGun.Service", "WiimoteGunService.log"));
            var host = AnalyzeLogFile(Path.Combine(appDir, "WiimoteGun.Service", "HmHost", "HmHost.log"));
            var analyses = new[] { app, service, host };

            var result = new DiagnosticsReportResult();
            foreach (var analysis in analyses)
            {
                if (analysis.LineCount == 0 && GetLogGenerationPaths(analysis.FilePath).Count == 0)
                    result.MissingLogs.Add(Path.GetFileName(analysis.FilePath));
                result.TotalErrors += analysis.ErrorCount;
                result.TotalWarnings += analysis.WarningCount;
            }

            string summary = BuildSummary(description, analyses, result, appDir);
            string json = BuildJson(description, analyses, result, appDir);
            string zipPath = GetUniqueReportPath(reportDir);
            string tempZip = zipPath + ".tmp-" + Guid.NewGuid().ToString("N");

            try
            {
                using (var stream = new FileStream(tempZip, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
                using (var archive = new ZipArchive(stream, ZipArchiveMode.Create))
                {
                    WriteTextEntry(archive, "DiagnosticsSummary.txt", summary);
                    WriteTextEntry(archive, "report.json", json);
                    foreach (var analysis in analyses)
                        AddLogWithRotation(archive, analysis.FilePath);
                    AddOptionalFile(archive, Path.Combine(appDir, "settings.cfg"), "config/settings.cfg");
                }

                if (File.Exists(zipPath)) File.Delete(zipPath);
                File.Move(tempZip, zipPath);
                result.ZipPath = zipPath;
                return result;
            }
            finally
            {
                try { if (File.Exists(tempZip)) File.Delete(tempZip); } catch { }
            }
        }

        internal static DiagnosticsLogAnalysis AnalyzeLogFile(string filePath)
        {
            var result = new DiagnosticsLogAnalysis { FilePath = filePath };
            foreach (string path in GetLogGenerationPaths(filePath))
            {
                if (!string.Equals(path, filePath, StringComparison.OrdinalIgnoreCase))
                {
                    result.IncludesRotatedLog = true;
                    result.RotatedFilePaths.Add(path);
                }
                AnalyzeFileInto(result, path);
            }
            return result;
        }

        private static void AnalyzeFileInto(DiagnosticsLogAnalysis result, string filePath)
        {
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream, Encoding.UTF8, true))
            {
                string line;
                DiagnosticsSession session = null;
                while ((line = reader.ReadLine()) != null)
                {
                    result.LineCount++;
                    session = TrackSession(result, session, line);
                    bool isError = line.IndexOf("[ERROR]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   line.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (isError)
                    {
                        result.ErrorCount++;
                        session.ErrorCount++;
                        AddRecent(result.RecentErrors, line, 8);
                    }
                    else if (line.IndexOf("[WARNING]", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.WarningCount++;
                        session.WarningCount++;
                        AddRecent(result.RecentErrors, line, 8);
                    }

                    if (line.IndexOf("HM2 binary mode", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.LatestMode = "HM2";
                        session.LatestMode = "HM2";
                    }
                    else if (line.IndexOf("legacy text mode", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.LatestMode = "legacy text";
                        session.LatestMode = "legacy text";
                    }
                    else if (line.IndexOf("HM2 binary protocol enabled", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        result.LatestMode = "HM2";
                        session.LatestMode = "HM2";
                    }

                    if (line.IndexOf("[HmFrameClient] Stats", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        AddRecent(result.RecentStats, line, 4);
                        AddRecent(session.RecentStats, line, 4);
                        session.LatestBinaryFrames = ReadNamedLong(line, "binary=");
                        session.MaxQueueHigh = Math.Max(session.MaxQueueHigh, ReadNamedLong(line, "queueHigh="));
                        session.MaxSaturations = Math.Max(session.MaxSaturations, ReadNamedLong(line, "saturations="));
                        session.LatestQueueNow = ReadNamedLong(line, "queueNow=");
                        result.LatestBinaryFrames = session.LatestBinaryFrames;
                        result.MaxQueueHigh = Math.Max(result.MaxQueueHigh, session.MaxQueueHigh);
                        result.MaxSaturations = Math.Max(result.MaxSaturations, session.MaxSaturations);
                        result.LatestQueueNow = session.LatestQueueNow;
                    }

                    TryAddDevice(session, line);

                    if (line.IndexOf("Foreground changed to:", StringComparison.OrdinalIgnoreCase) >= 0)
                        result.LastForeground = line.Trim();
                    if (line.IndexOf("game-start", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        line.IndexOf("game-end", StringComparison.OrdinalIgnoreCase) >= 0)
                        result.LastGameEvent = line.Trim();
                }
            }
        }

        private static readonly Regex MacAddressRegex = new Regex(@"\b(?:[0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}\b", RegexOptions.Compiled);

        private static DiagnosticsSession TrackSession(DiagnosticsLogAnalysis result, DiagnosticsSession current, string line)
        {
            string timestamp = ExtractTimestamp(line);
            bool newSession = current == null || IsSessionStart(line);
            if (newSession)
            {
                current = new DiagnosticsSession
                {
                    Index = result.Sessions.Count + 1,
                    StartTime = timestamp ?? "unknown",
                    EndTime = timestamp
                };
                result.Sessions.Add(current);
            }
            else if (!string.IsNullOrEmpty(timestamp))
            {
                if (current.StartTime == "unknown") current.StartTime = timestamp;
                current.EndTime = timestamp;
            }
            return current;
        }

        private static bool IsSessionStart(string line)
        {
            return line.IndexOf("Program.Main: Starting WiimoteGun", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   line.IndexOf("WiimoteGun started at", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string ExtractTimestamp(string line)
        {
            if (line.Length < 23) return null;
            string prefix = line.Substring(0, 23);
            DateTime parsed;
            return DateTime.TryParseExact(prefix, "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out parsed) ? prefix : null;
        }

        private static void TryAddDevice(DiagnosticsSession session, string line)
        {
            string lower = line.ToLowerInvariant();
            if (lower.Contains("disconnect") || lower.Contains("failed") || lower.Contains("not connected")) return;
            bool connectionEvidence = lower.Contains("connected") ||
                                      (lower.Contains("found") && lower.Contains("wiimote")) ||
                                      lower.Contains("wiimote detected") || lower.Contains("hid path") ||
                                      lower.Contains("nintendo") || lower.Contains("dolphin");
            if (!connectionEvidence) return;

            string kind = lower.Contains("dolphin") || lower.Contains("mayflash") ? "DolphinBar" :
                          lower.Contains("rvl-cnt-01-tr") || lower.Contains("motionplus") || lower.Contains("wiimote plus") ? "WiimotePlus" :
                          lower.Contains("original") || lower.Contains("rvl-cnt-01") ? "Original Wiimote" : "Wiimote";
            string id = null;
            var match = MacAddressRegex.Match(line);
            if (match.Success) id = match.Value;
            if (id == null)
            {
                int hidIndex = line.IndexOf(@"\\?\hid#", StringComparison.OrdinalIgnoreCase);
                if (hidIndex >= 0)
                {
                    string tail = line.Substring(hidIndex);
                    int end = tail.IndexOfAny(new[] { '"', ' ', '\t' });
                    id = end > 0 ? tail.Substring(0, end) : tail;
                }
            }
            if (id == null && kind == "DolphinBar") id = "DolphinBar (unidentified)";
            if (id == null) return;

            foreach (var device in session.Devices)
            {
                if (string.Equals(device.Id, id, StringComparison.OrdinalIgnoreCase)) return;
            }
            session.Devices.Add(new DiagnosticsDevice
            {
                Id = id,
                Kind = kind,
                FirstSeen = ExtractTimestamp(line) ?? "unknown",
                Evidence = line.Length > 240 ? line.Substring(0, 240) : line
            });
        }

        private static string DescribeFile(DiagnosticsLogAnalysis analysis)
        {
            if (analysis == null) return "";
            if (analysis.RotatedFilePaths.Count == 0) return analysis.FilePath;
            string[] names = analysis.RotatedFilePaths.ConvertAll(path => Path.GetFileName(path)).ToArray();
            return analysis.FilePath + " (+ " + string.Join(", ", names) + ")";
        }

        private static string BuildSummary(string description, DiagnosticsLogAnalysis[] analyses, DiagnosticsReportResult result, string appDir)
        {
            var sb = new StringBuilder();
            sb.AppendLine("WIIMOTE4GUNS DIAGNOSTICS REPORT");
            sb.AppendLine("================================");
            sb.AppendLine("Generated (local): " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("Generated (UTC): " + DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("Application version: " + System.Windows.Forms.Application.ProductVersion);
            sb.AppendLine("Service version: " + ReadFileVersion(Path.Combine(appDir, "WiimoteGun.Service", "WiimoteGun.Service.exe")));
            sb.AppendLine("HmHost version: " + ReadFileVersion(Path.Combine(appDir, "WiimoteGun.Service", "HmHost", "HmHost.exe")));
            sb.AppendLine("OS: " + Environment.OSVersion);
            sb.AppendLine("Process: " + (Environment.Is64BitProcess ? "x64" : "x86") + " | CLR: " + Environment.Version);
            sb.AppendLine("Log level: " + SafeRead(() => Options.Instance.LoggingLevel.ToString(), "unknown"));
            sb.AppendLine("Mouse backend: " + SafeRead(() => Options.Instance.DefaultMouseMode.ToString(), "unknown"));
            sb.AppendLine("HM2 binary transport: " + SafeRead(() => Options.Instance.UseBinaryHidTransport.ToString(), "unknown"));
            sb.AppendLine("Active remap profile: " + SafeRead(() => Path.GetFileNameWithoutExtension(Program.GetActiveRemapProfile() ?? "default.remap"), "default.remap"));
            sb.AppendLine("Active GamePad profile: " + SafeRead(() => Program.GetActiveGamePadProfileName(), "default.remap"));
            sb.AppendLine("Selected backend: " + DescribeBackend());
            sb.AppendLine("VMulti installed/detected: " + SafeRead(() => VMultiDeviceDetector.IsAnyVMultiInstalled() ? "yes" : "no", "unknown"));
            sb.AppendLine("UMDF2/HIDMaestro host present: " + (File.Exists(Path.Combine(appDir, "WiimoteGun.Service", "HmHost", "HmHost.exe")) ? "yes" : "no"));
            sb.AppendLine("Driver guidance: UMDF2/HIDMaestro is recommended for new installations (no signed kernel driver required).");
            sb.AppendLine("SELECTED OPTIONS / OPTIONS SÉLECTIONNÉES");
            sb.AppendLine("  LED layout: " + SafeRead(() => Options.Instance.LEDLayout.ToString(), "unknown"));
            sb.AppendLine("  HM2: " + SafeRead(() => Options.Instance.UseBinaryHidTransport.ToString(), "unknown") + " | Virtual polling: " + SafeRead(() => Options.Instance.EnableVirtualPolling.ToString(), "unknown"));
            sb.AppendLine("  Polling rates: " + SafeRead(() => Options.Instance.VirtualPollingRate + " Hz (V2: " + Options.Instance.VirtualPollingRateV2 + " Hz)", "unknown"));
            sb.AppendLine("  PersistentGamePads: " + SafeRead(() => Options.Instance.PersistentGamePads.ToString(), "unknown") + " | GamePad swap: " + SafeRead(() => Options.Instance.EnableGamePadSwapMode.ToString(), "unknown"));
            sb.AppendLine("  Homography cache: " + SafeRead(() => Options.Instance.EnableHomographyCache.ToString(), "unknown") + " | IR extrapolation: " + SafeRead(() => Options.Instance.UseIRExtrapolation.ToString(), "unknown"));
            sb.AppendLine("CALIBRATION / CALIBRATION DES JOUEURS");
            for (int player = 1; player <= 4; player++)
            {
                sb.AppendLine("  P" + player + ": Dynamic Perspective (automatic) = " + SafeRead(() => Options.Instance.GetUseDynamicPerspective(player).ToString(), "unknown") + " | Calibration: " + DescribeCalibration(player));
            }
            sb.AppendLine("  Note: tracking works without calibration through fallback mapping, but valid calibration or Dynamic Perspective is recommended for accurate tracking.");
            sb.AppendLine();
            sb.AppendLine("Total errors: " + result.TotalErrors + " | Total warnings: " + result.TotalWarnings);
            if (result.MissingLogs.Count > 0)
                sb.AppendLine("Missing logs: " + string.Join(", ", result.MissingLogs.ToArray()));
            sb.AppendLine();
            sb.AppendLine("USER DESCRIPTION / DESCRIPTION UTILISATEUR");
            sb.AppendLine("-----------------------------------------");
            sb.AppendLine(string.IsNullOrWhiteSpace(description) ? "(not provided)" : description.Trim());
            sb.AppendLine();

            sb.AppendLine("SESSIONS WIIMOTEGUN / SESSIONS WIIMOTEGUN");
            foreach (var analysis in analyses)
            {
                if (analysis.Sessions.Count == 0) continue;
                sb.AppendLine("FILE: " + DescribeFile(analysis));
                foreach (var session in analysis.Sessions)
                {
                    sb.AppendLine("  Session " + session.Index + ": " + session.StartTime + " -> " + (session.EndTime ?? "unknown") +
                                  " | Errors: " + session.ErrorCount + " | Warnings: " + session.WarningCount);
                    sb.AppendLine("    Mode: " + session.LatestMode + " | Binary frames: " + session.LatestBinaryFrames +
                                  " | Max queueHigh: " + session.MaxQueueHigh + " | Latest queueNow: " +
                                  (session.LatestQueueNow.HasValue ? session.LatestQueueNow.ToString() : "n/a") +
                                  " | Max saturations: " + session.MaxSaturations);
                    foreach (string stat in session.RecentStats) sb.AppendLine("    " + stat);
                    foreach (var device in session.Devices)
                        sb.AppendLine("    Device: " + device.Kind + " | " + device.Id + " | first seen: " + device.FirstSeen);
                }
            }
            sb.AppendLine();

            foreach (var analysis in analyses)
            {
                sb.AppendLine("FILE: " + DescribeFile(analysis));
                sb.AppendLine("  Lines: " + analysis.LineCount + " | Errors: " + analysis.ErrorCount + " | Warnings: " + analysis.WarningCount);
                sb.AppendLine("  Latest mode: " + analysis.LatestMode + " | Latest binary frames: " + analysis.LatestBinaryFrames);
                sb.AppendLine("  Max queueHigh: " + analysis.MaxQueueHigh + " | Latest queueNow: " + (analysis.LatestQueueNow.HasValue ? analysis.LatestQueueNow.ToString() : "n/a") + " | Max saturations: " + analysis.MaxSaturations);
                if (!string.IsNullOrEmpty(analysis.LastForeground)) sb.AppendLine("  " + analysis.LastForeground);
                if (!string.IsNullOrEmpty(analysis.LastGameEvent)) sb.AppendLine("  " + analysis.LastGameEvent);
                foreach (string stat in analysis.RecentStats) sb.AppendLine("  " + stat);
                foreach (string error in analysis.RecentErrors) sb.AppendLine("  " + error);
                sb.AppendLine();
            }
            sb.AppendLine("Raw logs and settings.cfg are included when present. Review paths/user names before sharing.");
            return sb.ToString();
        }

        private static string BuildJson(string description, DiagnosticsLogAnalysis[] analyses, DiagnosticsReportResult result, string appDir)
        {
            var sb = new StringBuilder();
            sb.Append("{");
            sb.Append("\"generatedUtc\":\"" + Json(DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)) + "\",");
            sb.Append("\"version\":\"" + Json(System.Windows.Forms.Application.ProductVersion) + "\",");
            sb.Append("\"serviceVersion\":\"" + Json(ReadFileVersion(Path.Combine(appDir, "WiimoteGun.Service", "WiimoteGun.Service.exe"))) + "\",");
            sb.Append("\"hmHostVersion\":\"" + Json(ReadFileVersion(Path.Combine(appDir, "WiimoteGun.Service", "HmHost", "HmHost.exe"))) + "\",");
            sb.Append("\"backend\":\"" + Json(DescribeBackend()) + "\",");
            sb.Append("\"ledLayout\":\"" + Json(SafeRead(() => Options.Instance.LEDLayout.ToString(), "unknown")) + "\",");
            sb.Append("\"description\":\"" + Json(description == null ? "" : description.Trim()) + "\",");
            sb.Append("\"errors\":" + result.TotalErrors + ",\"warnings\":" + result.TotalWarnings + ",\"files\":[");
            for (int i = 0; i < analyses.Length; i++)
            {
                var a = analyses[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"path\":\"" + Json(a.FilePath) + "\",");
                sb.Append("\"rotated\":" + (a.IncludesRotatedLog ? "true" : "false") + ",");
                sb.Append("\"rotatedFiles\":[");
                for (int r = 0; r < a.RotatedFilePaths.Count; r++)
                {
                    if (r > 0) sb.Append(',');
                    sb.Append("\"" + Json(Path.GetFileName(a.RotatedFilePaths[r])) + "\"");
                }
                sb.Append("],");
                sb.Append("\"lines\":" + a.LineCount + ",\"errors\":" + a.ErrorCount + ",\"warnings\":" + a.WarningCount + ",");
                sb.Append("\"mode\":\"" + Json(a.LatestMode) + "\",\"binaryFrames\":" + a.LatestBinaryFrames + ",");
                sb.Append("\"queueHigh\":" + a.MaxQueueHigh + ",\"saturations\":" + a.MaxSaturations + ",");
                sb.Append("\"queueNow\":" + (a.LatestQueueNow.HasValue ? a.LatestQueueNow.ToString() : "null") + "}");
            }
            sb.Append("],\"sessions\":[");
            var appSessions = analyses.Length > 0 ? analyses[0].Sessions : new System.Collections.Generic.List<DiagnosticsSession>();
            for (int i = 0; i < appSessions.Count; i++)
            {
                var session = appSessions[i];
                if (i > 0) sb.Append(',');
                sb.Append("{\"index\":" + session.Index + ",\"start\":\"" + Json(session.StartTime) + "\",\"end\":\"" + Json(session.EndTime ?? "") + "\",");
                sb.Append("\"errors\":" + session.ErrorCount + ",\"warnings\":" + session.WarningCount + ",");
                sb.Append("\"mode\":\"" + Json(session.LatestMode) + "\",\"binaryFrames\":" + session.LatestBinaryFrames + ",");
                sb.Append("\"queueHigh\":" + session.MaxQueueHigh + ",\"saturations\":" + session.MaxSaturations + ",");
                sb.Append("\"queueNow\":" + (session.LatestQueueNow.HasValue ? session.LatestQueueNow.ToString() : "null") + ",\"devices\":[");
                for (int d = 0; d < session.Devices.Count; d++)
                {
                    if (d > 0) sb.Append(',');
                    var device = session.Devices[d];
                    sb.Append("{\"kind\":\"" + Json(device.Kind) + "\",\"id\":\"" + Json(device.Id) + "\",\"firstSeen\":\"" + Json(device.FirstSeen) + "\"}");
                }
                sb.Append("]}");
            }
            sb.Append("]}");
            return sb.ToString();
        }

        private static string ReadFileVersion(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return "not found";
                var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(filePath);
                return string.IsNullOrEmpty(info.FileVersion) ? "unknown" : info.FileVersion;
            }
            catch { return "unavailable"; }
        }

        private static string DescribeBackend()
        {
            string mode = SafeRead(() => Options.Instance.DefaultMouseMode.ToString(), "unknown");
            if (mode.IndexOf("umdf", StringComparison.OrdinalIgnoreCase) >= 0)
                return mode + " (UMDF2/HIDMaestro via HmHost)";
            if (mode.IndexOf("vmulti", StringComparison.OrdinalIgnoreCase) >= 0)
                return mode + " (VMulti kernel driver)";
            return mode + " (no UMDF2 backend selected)";
        }

        private static string DescribeCalibration(int player)
        {
            try
            {
                var layout = Options.Instance.LEDLayout;
                bool calibrated;
                if (layout == LEDLayoutType.Gun4IRDiamond)
                    calibrated = HasCalibrationGeometry(Options.Instance.GetGun4IRCalibration(player));
                else if (layout == LEDLayoutType.FourCorners)
                    calibrated = HasCalibrationGeometry(Options.Instance.GetFourCornersCalibration(player));
                else if (layout == LEDLayoutType.TwoWiimoteBar)
                    calibrated = HasCalibrationGeometry(Options.Instance.GetTwoWiimoteBarCalibration(player));
                else
                {
                    var points = Options.Instance.GetCalibrationForPlayer(player);
                    calibrated = HasCalibrationGeometry(points);
                }
                return calibrated ? "calibrated" : "not calibrated (fallback mapping)";
            }
            catch { return "unavailable"; }
        }

        internal static bool HasCalibrationGeometry(WiimoteLib.Geometry.Point2F?[] points)
        {
            if (points == null || points.Length == 0) return false;
            var coordinates = new float[points.Length * 2];
            for (int i = 0; i < points.Length; i++)
            {
                if (!points[i].HasValue) return false;
                coordinates[i * 2] = points[i].Value.X;
                coordinates[i * 2 + 1] = points[i].Value.Y;
            }
            return HasCalibrationGeometry(coordinates);
        }

        internal static bool HasCalibrationGeometry(float[] coordinates)
        {
            if (coordinates == null || coordinates.Length < 8 || coordinates.Length % 2 != 0)
                return false;

            float minX = float.MaxValue, minY = float.MaxValue;
            float maxX = float.MinValue, maxY = float.MinValue;
            for (int i = 0; i < coordinates.Length; i += 2)
            {
                float x = coordinates[i], y = coordinates[i + 1];
                if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y))
                    return false;
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x);
                minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
            }
            return maxX - minX > 0.01f && maxY - minY > 0.01f;
        }

        private static string SafeRead(Func<string> getter, string fallback)
        {
            try { return getter(); }
            catch { return fallback; }
        }

        private static long ReadNamedLong(string line, string name)
        {
            int start = line.IndexOf(name, StringComparison.OrdinalIgnoreCase);
            if (start < 0) return 0;
            start += name.Length;
            int end = start;
            while (end < line.Length && line[end] >= '0' && line[end] <= '9') end++;
            long value;
            return long.TryParse(line.Substring(start, end - start), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) ? value : 0;
        }

        private static void AddRecent(List<string> list, string value, int maximum)
        {
            list.Add(value.Trim());
            if (list.Count > maximum) list.RemoveAt(0);
        }

        private static void AddLogWithRotation(ZipArchive archive, string filePath)
        {
            foreach (string path in GetLogGenerationPaths(filePath))
                AddOptionalFile(archive, path, "logs/" + Path.GetFileName(path));
        }

        private static void AddOptionalFile(ZipArchive archive, string filePath, string entryName)
        {
            if (!File.Exists(filePath)) return;
            var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            using (var output = entry.Open())
            using (var input = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                input.CopyTo(output);
            }
        }

        private static void WriteTextEntry(ZipArchive archive, string entryName, string content)
        {
            var entry = archive.CreateEntry(entryName, CompressionLevel.Optimal);
            using (var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false)))
                writer.Write(content);
        }

        private static string GetUniqueReportPath(string reportDir)
        {
            string baseName = "WiimoteGun-Diagnostics-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string candidate = Path.Combine(reportDir, baseName + ".zip");
            int suffix = 2;
            while (File.Exists(candidate)) candidate = Path.Combine(reportDir, baseName + "-" + suffix++ + ".zip");
            return candidate;
        }

        private static string Json(string value)
        {
            if (value == null) return "";
            var sb = new StringBuilder(value.Length + 8);
            foreach (char c in value)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u" + ((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}