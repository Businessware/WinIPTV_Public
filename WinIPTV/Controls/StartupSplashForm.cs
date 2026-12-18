// WinIPTV: Copyright (c) Businessware Architects
// Licensed under the GNU General Public License v3.0 or later
// See: https://winiptv.github.io/WinIPTV/LICENSE.txt

using System.Drawing.Drawing2D;
using Microsoft.Web.WebView2.WinForms;
using WinIPTV.Properties;

namespace WinIPTV.Controls
{
    internal readonly record struct StartupSplashPalette(
        Color Background,
        Color PrimaryText,
        Color SecondaryText,
        Color Accent,
        Color ProgressTrack,
        Color ProgressFill,
        Color VersionText,
        string LogoSvg);

    internal sealed class StartupSplashForm : Form
    {
        private readonly Form _owner;
        private readonly float _scale;
        private readonly Control _logoControl;
        private readonly Label _statusLabel;
        private readonly ThemedMarqueeProgressBar _progressBar;
        private readonly System.Windows.Forms.Timer _fadeTimer;
        private DateTimeOffset _fadeStartedAt;
        private double _fadeStartOpacity;
        private double _fadeTargetOpacity;
        private bool _isClosing;

        public StartupSplashForm(Form owner, StartupSplashPalette palette)
        {
            _owner = owner;
            _scale = GetDpiScale(owner);
            _logoControl = CreateLogoControl(palette, _scale);
            _statusLabel = CreateStatusLabel(palette, _scale);
            _progressBar = new ThemedMarqueeProgressBar(palette, _scale);
            _fadeTimer = new System.Windows.Forms.Timer { Interval = 16 };

            AutoScaleMode = AutoScaleMode.None;
            BackColor = palette.Background;
            ControlBox = false;
            FormBorderStyle = FormBorderStyle.None;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowIcon = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            Text = "WinIPTV";
            Opacity = 0;

            Controls.Add(CreateContent(palette));

            _fadeTimer.Tick += OnFadeTimerTick;
            _owner.LocationChanged += OnOwnerBoundsChanged;
            _owner.SizeChanged += OnOwnerBoundsChanged;
            _owner.FormClosed += OnOwnerClosed;
        }

        public void ShowSplash()
        {
            AlignToOwner();
            if (!Visible)
            {
                Show(_owner);
            }

            FadeTo(1, TimeSpan.FromMilliseconds(240));
        }

        public void AlignToOwner()
        {
            if (_owner.IsDisposed)
            {
                return;
            }

            if (!_owner.Visible)
            {
                var ownerBounds = _owner.Bounds;
                var workingArea = Screen.FromControl(_owner).WorkingArea;
                var width = Math.Min(ownerBounds.Width > 0 ? ownerBounds.Width : Width, workingArea.Width);
                var height = Math.Min(ownerBounds.Height > 0 ? ownerBounds.Height : Height, workingArea.Height);
                Bounds = new Rectangle(
                    workingArea.Left + Math.Max(0, (workingArea.Width - width) / 2),
                    workingArea.Top + Math.Max(0, (workingArea.Height - height) / 2),
                    width,
                    height);
                return;
            }

            Bounds = _owner.Bounds;
        }

        public void SetStatus(string status)
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke(new Action<string>(SetStatus), status);
                return;
            }

            _statusLabel.Text = status;
        }

        public void BeginClose()
        {
            if (IsDisposed || _isClosing)
            {
                return;
            }

            _isClosing = true;
            FadeTo(0, TimeSpan.FromMilliseconds(420));
        }

        private Control CreateContent(StartupSplashPalette palette)
        {
            var root = new TableLayoutPanel
            {
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 3,
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, Scale(420)));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(224)));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

            var panel = new TableLayoutPanel
            {
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(Scale(24), Scale(12), Scale(24), Scale(12)),
            };
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(76)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(28)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(28)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(40)));
            panel.RowStyles.Add(new RowStyle(SizeType.Absolute, Scale(28)));

            panel.Controls.Add(_logoControl, 0, 0);
            panel.Controls.Add(CreateTaglineLabel(palette, _scale), 0, 1);
            panel.Controls.Add(_progressBar, 0, 2);
            panel.Controls.Add(_statusLabel, 0, 3);
            panel.Controls.Add(CreateVersionLabel(palette, _scale), 0, 4);

            root.Controls.Add(panel, 1, 1);
            return root;
        }

        private static Label CreateBrandLabel(StartupSplashPalette palette, float scale)
        {
            return new Label
            {
                AutoEllipsis = true,
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                Font = CreateScaledFont(36, FontStyle.Bold, scale),
                ForeColor = palette.PrimaryText,
                Text = "WinIPTV",
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = false,
            };
        }

        private static Control CreateLogoControl(StartupSplashPalette palette, float scale)
        {
            if (string.IsNullOrWhiteSpace(palette.LogoSvg))
            {
                return CreateBrandLabel(palette, scale);
            }

            var webView = new WebView2
            {
                AllowExternalDrop = false,
                BackColor = palette.Background,
                DefaultBackgroundColor = palette.Background,
                Dock = DockStyle.Fill,
                TabStop = false,
            };

            _ = InitializeLogoWebViewAsync(webView, palette, scale);
            return webView;
        }

        private static async Task InitializeLogoWebViewAsync(
            WebView2 webView,
            StartupSplashPalette palette,
            float scale)
        {
            try
            {
                await webView.EnsureCoreWebView2Async();
                webView.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
                webView.CoreWebView2.Settings.AreDevToolsEnabled = false;
                webView.CoreWebView2.Settings.AreHostObjectsAllowed = false;
                webView.CoreWebView2.Settings.IsBuiltInErrorPageEnabled = false;
                webView.CoreWebView2.Settings.IsScriptEnabled = false;
                webView.CoreWebView2.Settings.IsStatusBarEnabled = false;
                webView.CoreWebView2.Settings.IsWebMessageEnabled = false;
                webView.NavigateToString(BuildLogoHtml(palette));
            }
            catch
            {
                // The text status below still keeps startup understandable if WebView2 is unavailable.
            }
        }

        private static string BuildLogoHtml(StartupSplashPalette palette)
        {
            var background = ToCssColor(palette.Background);
            var logoDataUri = BuildSvgDataUri(palette.LogoSvg);
            return $$"""
                <!doctype html>
                <html>
                <head>
                  <meta charset="utf-8">
                  <style>
                    html, body {
                      width: 100%;
                      height: 100%;
                      margin: 0;
                      overflow: hidden;
                      background: {{background}};
                    }

                    body {
                      display: flex;
                      align-items: center;
                      justify-content: center;
                    }

                    img {
                      display: block;
                      width: 100%;
                      height: 100%;
                      object-fit: contain;
                    }
                  </style>
                </head>
                <body>
                  <img src="{{logoDataUri}}" alt="WinIPTV">
                </body>
                </html>
                """;
        }

        private static string BuildSvgDataUri(string svgContent)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(svgContent);
            return $"data:image/svg+xml;base64,{Convert.ToBase64String(bytes)}";
        }

        private static string ToCssColor(Color color) =>
            $"rgba({color.R}, {color.G}, {color.B}, {color.A / 255d:0.###})";

        private static Label CreateTaglineLabel(StartupSplashPalette palette, float scale)
        {
            return new Label
            {
                AutoEllipsis = true,
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                Font = CreateScaledFont(13, FontStyle.Regular, scale),
                ForeColor = palette.SecondaryText,
                Text = "Preparing your IPTV workspace",
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = false,
            };
        }

        private static Label CreateStatusLabel(StartupSplashPalette palette, float scale)
        {
            return new Label
            {
                AutoEllipsis = true,
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                Font = CreateScaledFont(13, FontStyle.Regular, scale),
                ForeColor = palette.PrimaryText,
                Text = "Starting WinIPTV...",
                TextAlign = ContentAlignment.MiddleCenter,
                UseCompatibleTextRendering = false,
            };
        }

        private static Label CreateVersionLabel(StartupSplashPalette palette, float scale)
        {
            var text = AssemblyInfo.ProductVersion is { Length: > 0 } version
                ? $"v{version}"
                : string.Empty;

            return new Label
            {
                AutoEllipsis = true,
                BackColor = palette.Background,
                Dock = DockStyle.Fill,
                Font = CreateScaledFont(10, FontStyle.Regular, scale),
                ForeColor = palette.VersionText,
                Text = text,
                TextAlign = ContentAlignment.BottomCenter,
                UseCompatibleTextRendering = false,
            };
        }

        private static float GetDpiScale(Control owner)
        {
            var dpi = owner.DeviceDpi;
            if (dpi <= 0 && owner.IsHandleCreated)
            {
                using var graphics = Graphics.FromHwnd(owner.Handle);
                dpi = (int)Math.Round(graphics.DpiX);
            }

            return Math.Clamp(dpi / 96f, 1f, 4f);
        }

        private int Scale(int value) => (int)Math.Round(value * _scale);

        private static Font CreateScaledFont(float pixelSize, FontStyle style, float scale) =>
            new("Segoe UI", pixelSize * scale, style, GraphicsUnit.Pixel);

        private void FadeTo(double targetOpacity, TimeSpan duration)
        {
            _fadeStartedAt = DateTimeOffset.UtcNow;
            _fadeStartOpacity = Opacity;
            _fadeTargetOpacity = targetOpacity;
            _fadeTimer.Tag = duration;
            _fadeTimer.Start();
        }

        private void OnFadeTimerTick(object? sender, EventArgs e)
        {
            var duration = (TimeSpan)(_fadeTimer.Tag ?? TimeSpan.FromMilliseconds(1));
            var elapsed = DateTimeOffset.UtcNow - _fadeStartedAt;
            var progress = Math.Clamp(elapsed.TotalMilliseconds / duration.TotalMilliseconds, 0, 1);
            var eased = 1 - Math.Pow(1 - progress, 3);

            Opacity = _fadeStartOpacity + ((_fadeTargetOpacity - _fadeStartOpacity) * eased);

            if (progress < 1)
            {
                return;
            }

            _fadeTimer.Stop();
            Opacity = _fadeTargetOpacity;

            if (_isClosing)
            {
                Close();
            }
        }

        private void OnOwnerBoundsChanged(object? sender, EventArgs e)
        {
            if (Visible)
            {
                AlignToOwner();
            }
        }

        private void OnOwnerClosed(object? sender, FormClosedEventArgs e)
        {
            if (!IsDisposed)
            {
                Close();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _progressBar.Dispose();
                _fadeTimer.Stop();
                _fadeTimer.Tick -= OnFadeTimerTick;
                _fadeTimer.Dispose();
                _owner.LocationChanged -= OnOwnerBoundsChanged;
                _owner.SizeChanged -= OnOwnerBoundsChanged;
                _owner.FormClosed -= OnOwnerClosed;
            }

            base.Dispose(disposing);
        }
    }

    internal sealed class ThemedMarqueeProgressBar : Control
    {
        private readonly StartupSplashPalette _palette;
        private readonly float _scale;
        private readonly System.Windows.Forms.Timer _timer;
        private float _progress;

        public ThemedMarqueeProgressBar(StartupSplashPalette palette, float scale)
        {
            _palette = palette;
            _scale = scale;
            _timer = new System.Windows.Forms.Timer { Interval = 20 };

            BackColor = palette.Background;
            Dock = DockStyle.Fill;
            SetStyle(
                ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint,
                true);

            _timer.Tick += (_, _) =>
            {
                _progress = (_progress + 0.0125f) % 1f;
                Invalidate();
            };
            _timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(_palette.Background);

            var height = Math.Min(Scale(7), Math.Max(Scale(4), ClientSize.Height / 4));
            var width = Math.Max(1, ClientSize.Width - Scale(32));
            var bounds = new RectangleF(
                (ClientSize.Width - width) / 2f,
                (ClientSize.Height - height) / 2f,
                width,
                height);

            using var trackBrush = new SolidBrush(_palette.ProgressTrack);
            using var fillBrush = new LinearGradientBrush(
                bounds,
                _palette.ProgressFill,
                BlendWith(_palette.ProgressFill, _palette.Accent, 0.35f),
                LinearGradientMode.Horizontal);

            g.FillRectangle(trackBrush, bounds);

            var fillWidth = bounds.Width * 0.32f;
            var travel = bounds.Width + fillWidth;
            var fillLeft = bounds.Left - fillWidth + travel * _progress;
            var fillBounds = new RectangleF(fillLeft, bounds.Top, fillWidth, bounds.Height);
            g.SetClip(bounds);
            g.FillRectangle(fillBrush, fillBounds);
            g.ResetClip();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _timer.Stop();
                _timer.Dispose();
            }

            base.Dispose(disposing);
        }

        private static Color BlendWith(Color source, Color target, float amount)
        {
            amount = Math.Clamp(amount, 0, 1);
            return Color.FromArgb(
                source.A,
                (int)(source.R + (target.R - source.R) * amount),
                (int)(source.G + (target.G - source.G) * amount),
                (int)(source.B + (target.B - source.B) * amount));
        }

        private int Scale(int value) => (int)Math.Round(value * _scale);
    }
}
