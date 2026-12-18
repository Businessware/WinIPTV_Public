namespace WinIPTV
{
    partial class MainForm
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            var resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            BlazorWebView = new Microsoft.AspNetCore.Components.WebView.WindowsForms.BlazorWebView();
            OverlayPanel = new Panel();
            SuspendLayout();
            // 
            // BlazorWebView
            // 
            BlazorWebView.BackColor = Color.FromArgb(50, 51, 61);
            BlazorWebView.Dock = DockStyle.Fill;
            BlazorWebView.Location = new Point(0, 0);
            BlazorWebView.Name = "BlazorWebView";
            BlazorWebView.Size = new Size(1008, 537);
            BlazorWebView.TabIndex = 0;
            BlazorWebView.Text = "BlazorWebView";
            BlazorWebView.SizeChanged += OnBlazorWebViewSizeChanged;
            // 
            // OverlayPanel
            // 
            OverlayPanel.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            OverlayPanel.BackColor = Color.FromArgb(50, 51, 61);
            OverlayPanel.Location = new Point(0, -61);
            OverlayPanel.Name = "OverlayPanel";
            OverlayPanel.Size = new Size(1008, 598);
            OverlayPanel.TabIndex = 1;
            OverlayPanel.Visible = false;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(50, 51, 61);
            ClientSize = new Size(1008, 537);
            Controls.Add(OverlayPanel);
            Controls.Add(BlazorWebView);
            Icon = (Icon)resources.GetObject("$this.Icon");
            MinimumSize = new Size(1024, 576);
            Name = "MainForm";
            RightToLeft = RightToLeft.No;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "WinIPTV";
            FormClosing += OnFormClosing;
            FormClosed += OnClosed;
            Load += OnLoad;
            ResizeEnd += OnResizeEnd;
            ResumeLayout(false);
        }

        #endregion

        public Microsoft.AspNetCore.Components.WebView.WindowsForms.BlazorWebView BlazorWebView;
        private Panel OverlayPanel;
    }
}
