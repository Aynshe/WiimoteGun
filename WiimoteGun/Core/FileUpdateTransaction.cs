using System;
using System.Collections.Generic;
using System.IO;

namespace WiimoteGun
{
    /// <summary>
    /// Per-file backup/rollback transaction for application updates. It covers
    /// file copies only; driver, PnP and service side effects are out of scope.
    /// </summary>
    internal sealed class FileUpdateTransaction
    {
        private readonly string _targetRoot;
        private readonly string _backupRoot;
        private readonly Dictionary<string, string> _backups = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _createdFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _committed;
        private bool _rolledBack;

        internal FileUpdateTransaction(string targetRoot, string backupRoot)
        {
            if (string.IsNullOrEmpty(targetRoot)) throw new ArgumentNullException("targetRoot");
            if (string.IsNullOrEmpty(backupRoot)) throw new ArgumentNullException("backupRoot");
            _targetRoot = Path.GetFullPath(targetRoot).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            _backupRoot = Path.GetFullPath(backupRoot);
        }

        internal void CopyFile(string source, string target)
        {
            if (_committed) throw new InvalidOperationException("The transaction is already committed.");
            if (_rolledBack) throw new InvalidOperationException("The transaction was already rolled back.");

            string fullTarget = ValidateTarget(target);
            try
            {
                if (!_backups.ContainsKey(fullTarget))
                {
                    if (File.Exists(fullTarget))
                    {
                        string relative = fullTarget.Substring(_targetRoot.Length);
                        string backup = Path.Combine(_backupRoot, relative);
                        Directory.CreateDirectory(Path.GetDirectoryName(backup));
                        File.Copy(fullTarget, backup, true);
                        _backups.Add(fullTarget, backup);
                    }
                    else
                    {
                        _createdFiles.Add(fullTarget);
                    }
                }

                Directory.CreateDirectory(Path.GetDirectoryName(fullTarget));
                File.Copy(source, fullTarget, true);
            }
            catch
            {
                Rollback();
                throw;
            }
        }

        internal void Commit()
        {
            if (_rolledBack) throw new InvalidOperationException("A rolled-back transaction cannot be committed.");
            _committed = true;
        }

        internal void Rollback()
        {
            if (_committed || _rolledBack) return;

            foreach (string created in _createdFiles)
            {
                try { if (File.Exists(created)) File.Delete(created); } catch { }
            }

            foreach (KeyValuePair<string, string> backup in _backups)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(backup.Key));
                    File.Copy(backup.Value, backup.Key, true);
                }
                catch
                {
                    // Continue restoring the remaining files. The setup logs the
                    // original failure and the caller keeps the backup directory.
                }
            }
            _rolledBack = true;
        }

        private string ValidateTarget(string target)
        {
            string fullTarget = Path.GetFullPath(target);
            if (!fullTarget.StartsWith(_targetRoot, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Update target is outside the installation root: " + fullTarget);
            return fullTarget;
        }
    }
}