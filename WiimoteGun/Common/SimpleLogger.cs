using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.IO;

namespace WiimoteGun
{
    public enum LogLevel
    {
        ALL = 0,
        TRACE = 1,
        DEBUG = 2,
        INFO = 3,
        WARNING = 4,
        ERROR = 5,
        FATAL = 6,
        NONE = 7
    }

    public class SimpleLogger
    {        
        private static SimpleLogger _instance;

        public static SimpleLogger Instance
        {
            get
            {
                if (_instance == null)
                    _instance = new SimpleLogger();

                return _instance;
            }
        }

        public LogLevel Threshold { get; set; } = LogLevel.INFO;

        private void WriteFormattedLog(LogLevel level, string text)
        {
            if (Threshold == LogLevel.NONE) return;
            // threshold filtering logic (EN/FR: Logique de filtrage par seuil)
            if (level < Threshold && Threshold != LogLevel.ALL) return;

            string pretext;
            switch (level)
            {
                case LogLevel.TRACE:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [TRACE]   ";
                    break;
                case LogLevel.INFO:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [INFO]    ";
                    break;
                case LogLevel.DEBUG:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [DEBUG]   ";
                    break;
                case LogLevel.WARNING:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [WARNING] ";
                    break;
                case LogLevel.ERROR:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [ERROR]   ";
                    break;
                case LogLevel.FATAL:
                    pretext = System.DateTime.Now.ToString(datetimeFormat) + " [FATAL]   ";
                    break;
                default:
                    pretext = "";
                    break;
            }

            WriteLine(pretext + text);
        }

        private const string FILE_EXT = ".log";
        internal const long MaxLogFileBytes = 3L * 1024L * 1024L;
        private readonly string datetimeFormat;
        private readonly string logFilename;

        /// <summary>
        /// Initiate an instance of SimpleLogger class constructor.
        /// If log file does not exist, it will be created automatically.
        /// </summary>
        private SimpleLogger()
            : this(GetDefaultLogFilename())
        {
        }

        internal SimpleLogger(string logFilePath)
        {
            datetimeFormat = "yyyy-MM-dd HH:mm:ss.fff";
            logFilename = logFilePath;
            CheckRotation();
        }

        private static string GetDefaultLogFilename()
        {
            var entryAssembly = System.Reflection.Assembly.GetEntryAssembly();
            string assemblyPath = entryAssembly != null ? entryAssembly.Location : System.Reflection.Assembly.GetExecutingAssembly().Location;
            return Path.ChangeExtension(assemblyPath, FILE_EXT);
        }

        /// <summary>
        /// Log a DEBUG message
        /// </summary>
        /// <param name="text">Message</param>
        public void Debug(string text)
        {
            if (Threshold <= LogLevel.DEBUG)
                WriteFormattedLog(LogLevel.DEBUG, text);
        }

        /// <summary>
        /// Log an ERROR message
        /// </summary>
        /// <param name="text">Message</param>
        public void Error(string text)
        {
            if (Threshold <= LogLevel.ERROR)
                WriteFormattedLog(LogLevel.ERROR, text);
        }

        /// <summary>
        /// Log a FATAL ERROR message
        /// </summary>
        /// <param name="text">Message</param>
        public void Fatal(string text)
        {
            if (Threshold <= LogLevel.FATAL)
                WriteFormattedLog(LogLevel.FATAL, text);
        }

        /// <summary>
        /// Log an INFO message
        /// </summary>
        /// <param name="text">Message</param>
        public void Info(string text)
        {
            if (Threshold <= LogLevel.INFO)
                WriteFormattedLog(LogLevel.INFO, text);
        }

        /// <summary>
        /// Log a TRACE message
        /// </summary>
        /// <param name="text">Message</param>
        public void Trace(string text)
        {
            if (Threshold <= LogLevel.TRACE)
                WriteFormattedLog(LogLevel.TRACE, text);
        }

        /// <summary>
        /// Log a WARNING message
        /// </summary>
        /// <param name="text">Message</param>
        public void Warning(string text)
        {
            if (Threshold <= LogLevel.WARNING)
                WriteFormattedLog(LogLevel.WARNING, text);
        }

        private object _lock = new object();

        // [V70-BT-BURST] EN/FR: the writer used to OPEN + CLOSE the file on EVERY line, plus a
        //     FileInfo stat for the rotation check. At logging level ALL (used for the timing
        //     diagnostics) the library logs every HID read/write — hundreds of lines per second
        //     — and those per-line file operations blocked the Wiimote read thread for up to 1
        //     second (observed: Write Timeouts + a 1036 ms gap in the diagnostics).
        //     Now: ONE persistent buffered StreamWriter, rotation checked only when flushing.
        //     FR: l'écrivain OUVAIT + FERMAIT le fichier à CHAQUE ligne, plus un stat FileInfo
        //     pour la rotation. Au niveau de log ALL (utilisé pour les diagnostics de timings),
        //     la bibliothèque journalise chaque lecture/écriture HID — des centaines de lignes
        //     par seconde — et ces opérations bloquaient le thread de lecture jusqu'à 1 s
        //     (constaté : Write Timeouts + un trou de 1036 ms dans les diagnostics).
        //     Maintenant : UN StreamWriter tamponné persistant, rotation vérifiée au flush seul.
        private StreamWriter _writer;
        private int _linesSinceFlush;
        private DateTime _lastFlushUtc = DateTime.MinValue;
        private const int FlushEveryLines = 200;
        private const int FlushEveryMs = 250;

        private void CheckRotation()
        {
            try
            {
                if (!File.Exists(logFilename) || new FileInfo(logFilename).Length < MaxLogFileBytes)
                    return;

                // EN/FR: close the current handle BEFORE renaming the file. Keeping it open
                // makes File.Move fail on Windows and was the cause of unbounded log growth.
                StreamWriter writer = _writer;
                _writer = null;
                if (writer != null)
                {
                    try { writer.Flush(); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("SimpleLogger flush before rotation failed for '" + logFilename + "': " + ex); }
                    try { writer.Dispose(); }
                    catch (Exception ex) { System.Diagnostics.Debug.WriteLine("SimpleLogger close before rotation failed for '" + logFilename + "': " + ex); }
                }

                RotateLogFiles(logFilename);
                _linesSinceFlush = 0;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("SimpleLogger rotation failed for '" + logFilename + "': " + ex);
            }
        }

        private static void RotateLogFiles(string logFilePath)
        {
            string legacyLog = logFilePath + ".old";
            string old1Log = logFilePath + ".old1";
            string old2Log = logFilePath + ".old2";

            if (File.Exists(old2Log)) File.Delete(old2Log);
            if (File.Exists(old1Log)) File.Move(old1Log, old2Log);

            // EN/FR: preserve the previous single-generation format during the first rotation.
            if (File.Exists(legacyLog))
            {
                if (!File.Exists(old2Log)) File.Move(legacyLog, old2Log);
                else File.Delete(legacyLog);
            }

            File.Move(logFilePath, old1Log);
        }

        private void WriteLine(string text, bool append = true)
        {
            if (string.IsNullOrEmpty(text)) return;
            lock (_lock)
            {
                try
                {
                    if (_writer == null)
                    {
                        CheckRotation();
                        _writer = new System.IO.StreamWriter(logFilename, append, System.Text.Encoding.UTF8, 65536);
                    }

                    System.Diagnostics.Debug.WriteLine(text);
                    _writer.WriteLine(text);
                    _linesSinceFlush++;

                    bool important = text.IndexOf("[WARNING]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     text.IndexOf("[ERROR]", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                     text.IndexOf("[FATAL]", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool timeToFlush = (DateTime.UtcNow - _lastFlushUtc).TotalMilliseconds >= FlushEveryMs;

                    if (important || _linesSinceFlush >= FlushEveryLines || timeToFlush)
                    {
                        _writer.Flush();
                        _linesSinceFlush = 0;
                        _lastFlushUtc = DateTime.UtcNow;
                        CheckRotation();
                    }
                }
                catch { }
            }
        }

        /// <summary>
        /// EN: flush + close the log file (call at app exit so the last lines are not lost).
        /// FR: vide + ferme le fichier de log (appeler à la fermeture pour ne pas perdre la fin).
        /// </summary>
        public void FlushAndClose()
        {
            lock (_lock)
            {
                try
                {
                    if (_writer != null)
                    {
                        _writer.Flush();
                        _writer.Dispose();
                        _writer = null;
                    }
                    _linesSinceFlush = 0;
                }
                catch { }
            }
        }
    }
}
