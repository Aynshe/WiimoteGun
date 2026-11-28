using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace WiimoteGun.Controls
{
    /// <summary>
    /// User-facing diagnostics report workflow. Report generation runs off the
    /// UI thread; the three raw logs and the condensed analysis are bundled.
    /// </summary>
    public partial class DiagnosticsControl : UserControl
    {
        private string _lastZipPath;

        public DiagnosticsControl()
        {
            InitializeComponent();
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.FromArgb(24, 24, 24);
            ForeColor = Color.White;
            WiimoteGun.UI.UiScaler.ApplyFonts(this);
            UpdateResponsiveTextWidths();
            _status.Text = "Current log level: " + Options.Instance.LoggingLevel + ". Reproduce the problem before generating the report.";
        }

        private void DiagnosticsControl_Resize(object sender, EventArgs e)
        {
            UpdateResponsiveTextWidths();
        }

        private void UpdateResponsiveTextWidths()
        {
            if (layoutDiagnostics == null) return;
            int width = Math.Max(220, layoutDiagnostics.ClientSize.Width - layoutDiagnostics.Padding.Horizontal);
            var maximum = new Size(width, 0);
            lblTitle.MaximumSize = maximum;
            lblInstructions.MaximumSize = maximum;
            lblDescriptionTitle.MaximumSize = maximum;
            lblPrivacy.MaximumSize = maximum;
            _status.MaximumSize = maximum;
        }

        private void Generate_Click(object sender, EventArgs e)
        {
            string description = _description.Text.Trim();
            if (description.Length == 0)
            {
                _status.ForeColor = Color.FromArgb(255, 170, 40);
                _status.Text = "Describe the problem first / Décrivez d'abord le problème.";
                _description.Focus();
                return;
            }

            _generate.Enabled = false;
            _status.ForeColor = Color.FromArgb(200, 200, 200);
            _status.Text = "Generating report / Génération du rapport...";
            Task.Run(() =>
            {
                try
                {
                    var result = DiagnosticsReportGenerator.Generate(description);
                    RunOnUi(() =>
                    {
                        _lastZipPath = result.ZipPath;
                        _status.ForeColor = Color.FromArgb(120, 200, 120);
                        _status.Text = "Report created: " + result.ZipPath + "\r\nErrors: " + result.TotalErrors + " | Warnings: " + result.TotalWarnings;
                        SimpleLogger.Instance.Info("[Diagnostics] Report generated: " + result.ZipPath);
                    });
                }
                catch (Exception ex)
                {
                    RunOnUi(() =>
                    {
                        _status.ForeColor = Color.FromArgb(220, 120, 120);
                        _status.Text = "Report failed / Échec du rapport: " + ex.Message;
                    });
                }
                finally
                {
                    RunOnUi(() => _generate.Enabled = true);
                }
            });
        }

        private void OpenFolder_Click(object sender, EventArgs e)
        {
            try
            {
                if (!string.IsNullOrEmpty(_lastZipPath) && File.Exists(_lastZipPath))
                {
                    Process.Start("explorer.exe", "/select,\"" + _lastZipPath + "\"");
                    return;
                }

                string directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Diagnostics");
                Directory.CreateDirectory(directory);
                Process.Start("explorer.exe", "\"" + directory + "\"");
            }
            catch (Exception ex)
            {
                _status.ForeColor = Color.FromArgb(220, 120, 120);
                _status.Text = "Cannot open report folder: " + ex.Message;
            }
        }

        private void GitHub_Click(object sender, EventArgs e)
        {
            Process.Start("https://github.com/Aynshe/WiimoteGun/issues");
        }

        private void RunOnUi(Action action)
        {
            if (IsDisposed || Disposing) return;
            if (InvokeRequired) BeginInvoke(action);
            else action();
        }
    }
}