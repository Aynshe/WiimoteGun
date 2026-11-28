namespace WiimoteGun.Controls
{
    partial class DiagnosticsControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel panelDiagnostics;
        private System.Windows.Forms.TableLayoutPanel layoutDiagnostics;
        private System.Windows.Forms.FlowLayoutPanel titleFlow;
        private System.Windows.Forms.PictureBox picDiagnosticsIcon;
        private System.Windows.Forms.Label lblTitle;
        private System.Windows.Forms.Label lblInstructions;
        private System.Windows.Forms.Label lblDescriptionTitle;
        private System.Windows.Forms.TextBox _description;
        private System.Windows.Forms.Label lblPrivacy;
        private System.Windows.Forms.Label _status;
        private System.Windows.Forms.FlowLayoutPanel buttonFlow;
        private System.Windows.Forms.Button _generate;
        private System.Windows.Forms.Button btnOpenFolder;
        private System.Windows.Forms.Button btnGitHub;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.panelDiagnostics = new System.Windows.Forms.Panel();
            this.layoutDiagnostics = new System.Windows.Forms.TableLayoutPanel();
            this.titleFlow = new System.Windows.Forms.FlowLayoutPanel();
            this.picDiagnosticsIcon = new System.Windows.Forms.PictureBox();
            this.lblTitle = new System.Windows.Forms.Label();
            this.lblInstructions = new System.Windows.Forms.Label();
            this.lblDescriptionTitle = new System.Windows.Forms.Label();
            this._description = new System.Windows.Forms.TextBox();
            this.lblPrivacy = new System.Windows.Forms.Label();
            this._status = new System.Windows.Forms.Label();
            this.buttonFlow = new System.Windows.Forms.FlowLayoutPanel();
            this._generate = new System.Windows.Forms.Button();
            this.btnOpenFolder = new System.Windows.Forms.Button();
            this.btnGitHub = new System.Windows.Forms.Button();
            this.panelDiagnostics.SuspendLayout();
            this.layoutDiagnostics.SuspendLayout();
            this.titleFlow.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picDiagnosticsIcon)).BeginInit();
            this.buttonFlow.SuspendLayout();
            this.SuspendLayout();
            // 
            // panelDiagnostics
            // 
            this.panelDiagnostics.AutoScroll = true;
            this.panelDiagnostics.Controls.Add(this.layoutDiagnostics);
            this.panelDiagnostics.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelDiagnostics.Location = new System.Drawing.Point(0, 0);
            this.panelDiagnostics.Name = "panelDiagnostics";
            this.panelDiagnostics.Size = new System.Drawing.Size(700, 650);
            this.panelDiagnostics.TabIndex = 0;
            // 
            // layoutDiagnostics
            // 
            this.layoutDiagnostics.AutoSize = true;
            this.layoutDiagnostics.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this.layoutDiagnostics.ColumnCount = 1;
            this.layoutDiagnostics.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this.layoutDiagnostics.Controls.Add(this.titleFlow, 0, 0);
            this.layoutDiagnostics.Controls.Add(this.lblInstructions, 0, 1);
            this.layoutDiagnostics.Controls.Add(this.lblDescriptionTitle, 0, 2);
            this.layoutDiagnostics.Controls.Add(this._description, 0, 3);
            this.layoutDiagnostics.Controls.Add(this.lblPrivacy, 0, 4);
            this.layoutDiagnostics.Controls.Add(this._status, 0, 5);
            this.layoutDiagnostics.Controls.Add(this.buttonFlow, 0, 6);
            this.layoutDiagnostics.Dock = System.Windows.Forms.DockStyle.Top;
            this.layoutDiagnostics.Location = new System.Drawing.Point(0, 0);
            this.layoutDiagnostics.Name = "layoutDiagnostics";
            this.layoutDiagnostics.Padding = new System.Windows.Forms.Padding(16, 12, 16, 0);
            this.layoutDiagnostics.RowCount = 7;
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 136F));
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this.layoutDiagnostics.Size = new System.Drawing.Size(700, 650);
            this.layoutDiagnostics.TabIndex = 0;
            // 
            // titleFlow
            // 
            this.titleFlow.AutoSize = true;
            this.titleFlow.Controls.Add(this.picDiagnosticsIcon);
            this.titleFlow.Controls.Add(this.lblTitle);
            this.titleFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.titleFlow.Location = new System.Drawing.Point(16, 12);
            this.titleFlow.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this.titleFlow.Name = "titleFlow";
            this.titleFlow.Size = new System.Drawing.Size(668, 32);
            this.titleFlow.TabIndex = 0;
            this.titleFlow.WrapContents = false;
            // 
            // picDiagnosticsIcon
            // 
            this.picDiagnosticsIcon.Image = System.Drawing.SystemIcons.Information.ToBitmap();
            this.picDiagnosticsIcon.Location = new System.Drawing.Point(0, 0);
            this.picDiagnosticsIcon.Margin = new System.Windows.Forms.Padding(0, 0, 10, 0);
            this.picDiagnosticsIcon.Name = "picDiagnosticsIcon";
            this.picDiagnosticsIcon.Size = new System.Drawing.Size(32, 32);
            this.picDiagnosticsIcon.SizeMode = System.Windows.Forms.PictureBoxSizeMode.Zoom;
            this.picDiagnosticsIcon.TabIndex = 0;
            this.picDiagnosticsIcon.TabStop = false;
            // 
            // lblTitle
            // 
            this.lblTitle.AutoSize = true;
            this.lblTitle.Font = new System.Drawing.Font("Segoe UI", 16F, System.Drawing.FontStyle.Bold);
            this.lblTitle.ForeColor = System.Drawing.Color.FromArgb(0, 153, 220);
            this.lblTitle.Location = new System.Drawing.Point(42, 0);
            this.lblTitle.Margin = new System.Windows.Forms.Padding(0, 2, 0, 0);
            this.lblTitle.Name = "lblTitle";
            this.lblTitle.Size = new System.Drawing.Size(204, 30);
            this.lblTitle.TabIndex = 1;
            this.lblTitle.Text = "Diagnostics report";
            // 
            // lblInstructions
            // 
            this.lblInstructions.AutoSize = true;
            this.lblInstructions.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblInstructions.Location = new System.Drawing.Point(16, 50);
            this.lblInstructions.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.lblInstructions.Name = "lblInstructions";
            this.lblInstructions.Size = new System.Drawing.Size(668, 164);
            this.lblInstructions.TabIndex = 1;
            this.lblInstructions.Text = "1. Enable logging and select ALL in General before reproducing the issue.\r\n" +
                "2. Reproduce the problem several times with the same steps; note approximate times.\r\n" +
                "3. Describe expected vs actual behavior, game/emulator, players, mode and hardware.\r\n" +
                "4. Generate the ZIP after reproduction. It includes a condensed analysis and the 3 raw logs.\r\n\r\n" +
                "FR : Activez les logs en ALL, reproduisez plusieurs fois le problème, notez les heures,\r\n" +
                "puis décrivez le comportement attendu/obtenu, le jeu, les joueurs, le mode et le matériel.\r\n" +
                "Le ZIP contient l'analyse condensée et les 3 logs bruts.";
            // 
            // lblDescriptionTitle
            // 
            this.lblDescriptionTitle.AutoSize = true;
            this.lblDescriptionTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblDescriptionTitle.ForeColor = System.Drawing.Color.FromArgb(0, 153, 220);
            this.lblDescriptionTitle.Location = new System.Drawing.Point(16, 226);
            this.lblDescriptionTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 5);
            this.lblDescriptionTitle.Name = "lblDescriptionTitle";
            this.lblDescriptionTitle.Size = new System.Drawing.Size(668, 15);
            this.lblDescriptionTitle.TabIndex = 2;
            this.lblDescriptionTitle.Text = "Problem description (required) / Description du problème (obligatoire) :";
            // 
            // _description
            // 
            this._description.AcceptsReturn = true;
            this._description.AcceptsTab = true;
            this._description.BackColor = System.Drawing.Color.FromArgb(35, 35, 35);
            this._description.Dock = System.Windows.Forms.DockStyle.Fill;
            this._description.ForeColor = System.Drawing.Color.White;
            this._description.Location = new System.Drawing.Point(16, 246);
            this._description.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this._description.Multiline = true;
            this._description.Name = "_description";
            this._description.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this._description.Size = new System.Drawing.Size(668, 130);
            this._description.TabIndex = 3;
            // 
            // lblPrivacy
            // 
            this.lblPrivacy.AutoSize = true;
            this.lblPrivacy.Dock = System.Windows.Forms.DockStyle.Fill;
            this.lblPrivacy.Location = new System.Drawing.Point(16, 384);
            this.lblPrivacy.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this.lblPrivacy.Name = "lblPrivacy";
            this.lblPrivacy.Size = new System.Drawing.Size(668, 30);
            this.lblPrivacy.TabIndex = 4;
            this.lblPrivacy.Text = "The ZIP may contain paths and user names. Review before sharing on RetroBat Discord or GitHub.\r\n" +
                "FR : Le ZIP peut contenir chemins et noms d'utilisateur. Vérifiez avant partage.";
            // 
            // _status
            // 
            this._status.AutoSize = true;
            this._status.Dock = System.Windows.Forms.DockStyle.Fill;
            this._status.ForeColor = System.Drawing.Color.FromArgb(200, 200, 200);
            this._status.Location = new System.Drawing.Point(16, 424);
            this._status.Margin = new System.Windows.Forms.Padding(0, 0, 0, 10);
            this._status.Name = "_status";
            this._status.Size = new System.Drawing.Size(668, 15);
            this._status.TabIndex = 5;
            // 
            // buttonFlow
            // 
            this.buttonFlow.AutoSize = true;
            this.buttonFlow.Controls.Add(this._generate);
            this.buttonFlow.Controls.Add(this.btnOpenFolder);
            this.buttonFlow.Controls.Add(this.btnGitHub);
            this.buttonFlow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.buttonFlow.Location = new System.Drawing.Point(16, 449);
            this.buttonFlow.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this.buttonFlow.Name = "buttonFlow";
            this.buttonFlow.Size = new System.Drawing.Size(668, 36);
            this.buttonFlow.TabIndex = 6;
            this.buttonFlow.WrapContents = true;
            // 
            // _generate
            // 
            this._generate.AutoSize = true;
            this._generate.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this._generate.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._generate.ForeColor = System.Drawing.Color.White;
            this._generate.Location = new System.Drawing.Point(0, 0);
            this._generate.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this._generate.MinimumSize = new System.Drawing.Size(130, 36);
            this._generate.Name = "_generate";
            this._generate.Size = new System.Drawing.Size(130, 36);
            this._generate.TabIndex = 0;
            this._generate.Text = "Generate ZIP";
            this._generate.UseVisualStyleBackColor = false;
            this._generate.Click += new System.EventHandler(this.Generate_Click);
            // 
            // btnOpenFolder
            // 
            this.btnOpenFolder.AutoSize = true;
            this.btnOpenFolder.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.btnOpenFolder.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnOpenFolder.ForeColor = System.Drawing.Color.White;
            this.btnOpenFolder.Location = new System.Drawing.Point(138, 0);
            this.btnOpenFolder.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnOpenFolder.MinimumSize = new System.Drawing.Size(130, 36);
            this.btnOpenFolder.Name = "btnOpenFolder";
            this.btnOpenFolder.Size = new System.Drawing.Size(130, 36);
            this.btnOpenFolder.TabIndex = 1;
            this.btnOpenFolder.Text = "Open folder";
            this.btnOpenFolder.UseVisualStyleBackColor = false;
            this.btnOpenFolder.Click += new System.EventHandler(this.OpenFolder_Click);
            // 
            // btnGitHub
            // 
            this.btnGitHub.AutoSize = true;
            this.btnGitHub.BackColor = System.Drawing.Color.FromArgb(0, 122, 204);
            this.btnGitHub.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnGitHub.ForeColor = System.Drawing.Color.White;
            this.btnGitHub.Location = new System.Drawing.Point(276, 0);
            this.btnGitHub.Margin = new System.Windows.Forms.Padding(0, 0, 8, 8);
            this.btnGitHub.MinimumSize = new System.Drawing.Size(130, 36);
            this.btnGitHub.Name = "btnGitHub";
            this.btnGitHub.Size = new System.Drawing.Size(130, 36);
            this.btnGitHub.TabIndex = 2;
            this.btnGitHub.Text = "GitHub Issues";
            this.btnGitHub.UseVisualStyleBackColor = false;
            this.btnGitHub.Click += new System.EventHandler(this.GitHub_Click);
            // 
            // DiagnosticsControl
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(24, 24, 24);
            this.Controls.Add(this.panelDiagnostics);
            this.ForeColor = System.Drawing.Color.White;
            this.Name = "DiagnosticsControl";
            this.Size = new System.Drawing.Size(700, 650);
            this.Resize += new System.EventHandler(this.DiagnosticsControl_Resize);
            this.panelDiagnostics.ResumeLayout(false);
            this.panelDiagnostics.PerformLayout();
            this.layoutDiagnostics.ResumeLayout(false);
            this.layoutDiagnostics.PerformLayout();
            this.titleFlow.ResumeLayout(false);
            this.titleFlow.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.picDiagnosticsIcon)).EndInit();
            this.buttonFlow.ResumeLayout(false);
            this.buttonFlow.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}