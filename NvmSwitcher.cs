using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NvmSwitcher
{
    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main()
        {
            try { SetProcessDPIAware(); } catch { }
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    internal sealed class NodeVersionItem
    {
        public string Version { get; set; }
        public bool IsActive { get; set; }
    }

    internal sealed class MainForm : Form
    {
        private readonly Label _currentLabel;
        private readonly Button _refreshBtn;
        private readonly FlowLayoutPanel _listPanel;
        private readonly Label _statusLabel;
        private readonly float _dpiScale;
        private string _nvmPath;
        private bool _busy;

        private int S(int px) { return (int)Math.Round(px * _dpiScale); }

        private static readonly Color BgColor = Color.FromArgb(247, 248, 250);
        private static readonly Color CardColor = Color.White;
        private static readonly Color CardHoverColor = Color.FromArgb(240, 245, 255);
        private static readonly Color ActiveBgColor = Color.FromArgb(232, 245, 233);
        private static readonly Color ActiveBorderColor = Color.FromArgb(46, 125, 50);
        private static readonly Color ActiveTextColor = Color.FromArgb(27, 94, 32);
        private static readonly Color BorderColor = Color.FromArgb(224, 228, 234);
        private static readonly Color TextPrimary = Color.FromArgb(30, 34, 42);
        private static readonly Color TextMuted = Color.FromArgb(110, 118, 129);
        private static readonly Color ErrorColor = Color.FromArgb(198, 40, 40);

        public MainForm()
        {
            using (var g = CreateGraphics())
                _dpiScale = g.DpiX / 96f;

            Text = "NVM 版本切换";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            BackColor = BgColor;
            Font = new Font("Microsoft YaHei UI", 9.5f, FontStyle.Regular);
            ClientSize = new Size(S(340), S(260));

            // Header panel
            var header = new Panel
            {
                Dock = DockStyle.Top,
                Height = S(56),
                BackColor = Color.White,
                Padding = new Padding(S(16), 0, S(14), 0)
            };
            header.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderColor))
                    e.Graphics.DrawLine(pen, 0, header.Height - 1, header.Width, header.Height - 1);
            };

            _currentLabel = new Label
            {
                Text = "正在读取版本...",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Microsoft YaHei UI", 10.5f, FontStyle.Bold),
                ForeColor = TextPrimary
            };

            _refreshBtn = new Button
            {
                Text = "刷新",
                Width = S(58),
                Height = S(30),
                FlatStyle = FlatStyle.Flat,
                BackColor = BgColor,
                ForeColor = TextPrimary,
                Cursor = Cursors.Hand,
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular)
            };
            _refreshBtn.FlatAppearance.BorderColor = BorderColor;
            _refreshBtn.FlatAppearance.MouseOverBackColor = CardHoverColor;
            _refreshBtn.Location = new Point(header.Width - _refreshBtn.Width - S(14), S(13));
            _refreshBtn.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            _refreshBtn.Click += async (s, e) => await LoadVersionsAsync();

            header.Controls.Add(_refreshBtn);
            header.Controls.Add(_currentLabel);

            // Footer status bar
            var footer = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = S(34),
                BackColor = Color.White,
                Padding = new Padding(S(16), 0, S(16), 0)
            };
            footer.Paint += (s, e) =>
            {
                using (var pen = new Pen(BorderColor))
                    e.Graphics.DrawLine(pen, 0, 0, footer.Width, 0);
            };

            _statusLabel = new Label
            {
                Text = "点击版本号即可一键切换",
                AutoSize = false,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Microsoft YaHei UI", 8.5f, FontStyle.Regular),
                ForeColor = TextMuted
            };
            footer.Controls.Add(_statusLabel);

            // Version list container
            _listPanel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                Padding = new Padding(S(14), S(12), S(14), S(12)),
                BackColor = BgColor
            };

            Controls.Add(_listPanel);
            Controls.Add(header);
            Controls.Add(footer);

            Shown += async (s, e) => await LoadVersionsAsync();
        }

        private string ResolveNvmPath()
        {
            if (!string.IsNullOrEmpty(_nvmPath) && File.Exists(_nvmPath))
                return _nvmPath;

            // 1. nvm-windows v2 default per-user path
            var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var v2Path = Path.Combine(localAppData, "Author Software", "nvm", "nvm.exe");
            if (File.Exists(v2Path))
                return _nvmPath = v2Path;

            // 2. NVM_HOME env var (v1)
            var nvmHome = Environment.GetEnvironmentVariable("NVM_HOME");
            if (!string.IsNullOrEmpty(nvmHome))
            {
                var v1Path = Path.Combine(nvmHome, "nvm.exe");
                if (File.Exists(v1Path))
                    return _nvmPath = v1Path;
            }

            // 3. Search PATH
            var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? string.Empty;
            foreach (var dir in pathEnv.Split(';'))
            {
                var trimmed = dir.Trim().Trim('"');
                if (string.IsNullOrEmpty(trimmed)) continue;
                try
                {
                    var candidate = Path.Combine(trimmed, "nvm.exe");
                    if (File.Exists(candidate))
                        return _nvmPath = candidate;
                }
                catch { }
            }

            return "nvm.exe";
        }

        private async Task<Tuple<int, string, string>> RunNvmAsync(string args)
        {
            var exe = ResolveNvmPath();
            return await Task.Run(() =>
            {
                var psi = new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = args,
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };

                using (var proc = Process.Start(psi))
                {
                    var stdout = proc.StandardOutput.ReadToEnd();
                    var stderr = proc.StandardError.ReadToEnd();
                    proc.WaitForExit();
                    return Tuple.Create(proc.ExitCode, stdout, stderr);
                }
            });
        }

        private static List<NodeVersionItem> ParseVersions(string output)
        {
            var list = new List<NodeVersionItem>();
            if (string.IsNullOrEmpty(output)) return list;

            // Strip ANSI escape codes if any
            var clean = Regex.Replace(output, @"\x1B\[[0-9;]*[A-Za-z]", string.Empty);
            var lines = clean.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var regex = new Regex(@"^\s*(\*)?\s*v?(\d+\.\d+\.\d+)", RegexOptions.Compiled);

            foreach (var line in lines)
            {
                var m = regex.Match(line);
                if (m.Success)
                {
                    list.Add(new NodeVersionItem
                    {
                        Version = m.Groups[2].Value,
                        IsActive = m.Groups[1].Success
                    });
                }
            }
            return list;
        }

        private async Task LoadVersionsAsync(string customStatus = null)
        {
            if (_busy) return;
            SetBusy(true, "正在加载版本列表...");

            try
            {
                var res = await RunNvmAsync("ls");
                if (res.Item1 != 0)
                {
                    var err = string.IsNullOrWhiteSpace(res.Item3) ? res.Item2 : res.Item3;
                    ShowError("读取失败：" + FirstLine(err));
                    _currentLabel.Text = "读取失败";
                    return;
                }

                var versions = ParseVersions(res.Item2);
                RenderVersions(versions);

                var active = versions.Find(v => v.IsActive);
                _currentLabel.Text = active != null
                    ? "当前：v" + active.Version
                    : "当前：未启用";

                SetStatus(customStatus ?? (versions.Count > 0 ? "点击版本号即可一键切换" : "未检测到已安装的 Node 版本"), false);
            }
            catch (Exception ex)
            {
                ShowError("找不到 nvm：" + ex.Message);
                _currentLabel.Text = "未检测到 NVM";
            }
            finally
            {
                SetBusy(false, null);
            }
        }

        private void RenderVersions(List<NodeVersionItem> versions)
        {
            _listPanel.SuspendLayout();
            _listPanel.Controls.Clear();

            // Adjust window height gracefully based on count (between 2 and 8 visible rows)
            int visibleRows = Math.Max(2, Math.Min(versions.Count, 8));
            int targetHeight = S(56 + 34 + 24 + visibleRows * 52);
            ClientSize = new Size(S(340), targetHeight);

            int cardWidth = _listPanel.ClientSize.Width - S(28);
            if (versions.Count > 8) cardWidth -= SystemInformation.VerticalScrollBarWidth;

            foreach (var item in versions)
            {
                var btn = CreateVersionButton(item, cardWidth);
                _listPanel.Controls.Add(btn);
            }

            _listPanel.ResumeLayout();
        }

        private Control CreateVersionButton(NodeVersionItem item, int width)
        {
            var panel = new Panel
            {
                Width = width,
                Height = S(44),
                Margin = new Padding(0, 0, 0, S(8)),
                BackColor = item.IsActive ? ActiveBgColor : CardColor,
                Cursor = item.IsActive ? Cursors.Default : Cursors.Hand,
                Tag = item
            };

            panel.Paint += (s, e) =>
            {
                var rect = new Rectangle(0, 0, panel.Width - 1, panel.Height - 1);
                using (var pen = new Pen(item.IsActive ? ActiveBorderColor : BorderColor, item.IsActive ? 1.5f : 1f))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawRectangle(pen, rect);
                }
            };

            var verLabel = new Label
            {
                Text = "v" + item.Version,
                AutoSize = false,
                Dock = DockStyle.Left,
                Width = S(170),
                Padding = new Padding(S(14), 0, 0, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI", 11f, item.IsActive ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = item.IsActive ? ActiveTextColor : TextPrimary,
                Cursor = panel.Cursor
            };

            var badgeLabel = new Label
            {
                Text = item.IsActive ? "✓ 当前使用" : "点击切换",
                AutoSize = false,
                Dock = DockStyle.Right,
                Width = S(105),
                Padding = new Padding(0, 0, S(14), 0),
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Microsoft YaHei UI", 8.5f, item.IsActive ? FontStyle.Bold : FontStyle.Regular),
                ForeColor = item.IsActive ? ActiveTextColor : TextMuted,
                Cursor = panel.Cursor
            };

            panel.Controls.Add(badgeLabel);
            panel.Controls.Add(verLabel);

            if (!item.IsActive)
            {
                EventHandler onEnter = (s, e) => panel.BackColor = CardHoverColor;
                EventHandler onLeave = (s, e) => panel.BackColor = CardColor;
                EventHandler onClick = async (s, e) => await SwitchVersionAsync(item.Version);

                panel.MouseEnter += onEnter;
                panel.MouseLeave += onLeave;
                panel.Click += onClick;

                verLabel.MouseEnter += onEnter;
                verLabel.MouseLeave += onLeave;
                verLabel.Click += onClick;

                badgeLabel.MouseEnter += onEnter;
                badgeLabel.MouseLeave += onLeave;
                badgeLabel.Click += onClick;
            }

            return panel;
        }

        private async Task SwitchVersionAsync(string version)
        {
            if (_busy) return;
            SetBusy(true, "正在切换到 v" + version + " ...");

            try
            {
                var res = await RunNvmAsync("use " + version);
                if (res.Item1 != 0)
                {
                    var err = string.IsNullOrWhiteSpace(res.Item3) ? res.Item2 : res.Item3;
                    SetBusy(false, null);
                    ShowError("切换失败：" + FirstLine(err));
                    return;
                }

                SetBusy(false, null);
                await LoadVersionsAsync("已切换到 v" + version);
            }
            catch (Exception ex)
            {
                SetBusy(false, null);
                ShowError("切换异常：" + ex.Message);
            }
        }

        private void SetBusy(bool busy, string message)
        {
            _busy = busy;
            _refreshBtn.Enabled = !busy;
            _listPanel.Enabled = !busy;
            if (!string.IsNullOrEmpty(message))
                SetStatus(message, false);
        }

        private void SetStatus(string text, bool isError)
        {
            _statusLabel.Text = text;
            _statusLabel.ForeColor = isError ? ErrorColor : TextMuted;
        }

        private void ShowError(string text)
        {
            SetStatus(text, true);
        }

        private static string FirstLine(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "未知错误";
            var lines = s.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            return lines.Length > 0 ? lines[0].Trim() : "未知错误";
        }
    }
}
