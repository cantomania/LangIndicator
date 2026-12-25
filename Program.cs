using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LangIndicator
{
    internal static class NativeMethods
    {
        public delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        public const int WH_KEYBOARD_LL = 13;
        public const int WM_KEYDOWN = 0x0100;
        public const int WM_SYSKEYDOWN = 0x0104;

        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TRANSPARENT = 0x00000020;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int WS_EX_NOACTIVATE = 0x08000000;

        public const int SW_SHOWNOACTIVATE = 4;
        public static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOSIZE = 0x0001;

        [StructLayout(LayoutKind.Sequential)]
        public struct LASTINPUTINFO
        {
            public uint cbSize;
            public uint dwTime;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct KBDLLHOOKSTRUCT
        {
            public uint vkCode;
            public uint scanCode;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll")]
        public static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetKeyboardLayout(uint idThread);

        [DllImport("user32.dll")]
        public static extern bool GetLastInputInfo(ref LASTINPUTINFO plii);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        public static extern IntPtr GetModuleHandle(string lpModuleName);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool DestroyIcon(IntPtr hIcon);

        public static uint GetIdleMilliseconds()
        {
            LASTINPUTINFO info = new LASTINPUTINFO();
            info.cbSize = (uint)Marshal.SizeOf(typeof(LASTINPUTINFO));
            if (!GetLastInputInfo(ref info))
            {
                return 0;
            }
            return unchecked((uint)Environment.TickCount - info.dwTime);
        }
    }

    internal enum LabelPosition
    {
        BottomCenter = 0,
        Center = 1,
        NearCursor = 2
    }

    internal class AppSettings
    {
        public bool ShowLabel = true;
        public bool PlaySwitchSound = true;
        public bool ShowOnSwitch = true;
        public bool ShowOnIdleWake = true;
        public bool PlayTypingSoundOnEn = false;
        public int IdleSeconds = 300; // default 5 minutes
        public LabelPosition Position = LabelPosition.BottomCenter;
        public double MaxOpacity = 0.42;

        private static string GetConfigPath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "LangIndicator");
            return Path.Combine(dir, "config.ini");
        }

        public static AppSettings Load()
        {
            AppSettings s = new AppSettings();
            try
            {
                string path = GetConfigPath();
                if (!File.Exists(path)) return s;

                string[] lines = File.ReadAllLines(path, Encoding.UTF8);
                foreach (string rawLine in lines)
                {
                    string line = rawLine.Trim();
                    if (string.IsNullOrEmpty(line) || line.StartsWith("#")) continue;
                    int eq = line.IndexOf('=');
                    if (eq <= 0) continue;

                    string key = line.Substring(0, eq).Trim();
                    string val = line.Substring(eq + 1).Trim();
                    bool bVal;
                    int iVal;
                    double dVal;

                    if (key == "ShowLabel" && bool.TryParse(val, out bVal)) s.ShowLabel = bVal;
                    else if (key == "PlaySwitchSound" && bool.TryParse(val, out bVal)) s.PlaySwitchSound = bVal;
                    else if (key == "ShowOnSwitch" && bool.TryParse(val, out bVal)) s.ShowOnSwitch = bVal;
                    else if (key == "ShowOnIdleWake" && bool.TryParse(val, out bVal)) s.ShowOnIdleWake = bVal;
                    else if (key == "PlayTypingSoundOnEn" && bool.TryParse(val, out bVal)) s.PlayTypingSoundOnEn = bVal;
                    else if (key == "IdleSeconds" && int.TryParse(val, out iVal) && iVal >= 5) s.IdleSeconds = iVal;
                    else if (key == "Position" && int.TryParse(val, out iVal) && iVal >= 0 && iVal <= 2) s.Position = (LabelPosition)iVal;
                    else if (key == "MaxOpacity" && double.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out dVal) && dVal >= 0.2 && dVal <= 1.0) s.MaxOpacity = dVal;
                }
            }
            catch
            {
                // Keep defaults on any read error
            }
            return s;
        }

        public void Save()
        {
            try
            {
                string path = GetConfigPath();
                string dir = Path.GetDirectoryName(path);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("ShowLabel=" + ShowLabel);
                sb.AppendLine("PlaySwitchSound=" + PlaySwitchSound);
                sb.AppendLine("ShowOnSwitch=" + ShowOnSwitch);
                sb.AppendLine("ShowOnIdleWake=" + ShowOnIdleWake);
                sb.AppendLine("PlayTypingSoundOnEn=" + PlayTypingSoundOnEn);
                sb.AppendLine("IdleSeconds=" + IdleSeconds);
                sb.AppendLine("Position=" + (int)Position);
                sb.AppendLine("MaxOpacity=" + MaxOpacity.ToString(CultureInfo.InvariantCulture));
                File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
            }
            catch
            {
                // Ignore save errors
            }
        }
    }

    internal static class SoundSynthesizer
    {
        private const int SampleRate = 44100;

        public static byte[] CreateRightAnswerWav()
        {
            // Bright ascending game-show chime: C6? E5 -> B5 -> E6 (short & crisp)
            double durationSec = 0.38;
            int numSamples = (int)(SampleRate * durationSec);
            double[] samples = new double[numSamples];

            AddChimeNote(samples, 0.00, 0.14, 659.25, 0.34); // E5
            AddChimeNote(samples, 0.085, 0.29, 987.77, 0.38); // B5
            AddChimeNote(samples, 0.085, 0.29, 1318.51, 0.14); // subtle E6 shimmer

            return EncodeWav(samples);
        }

        public static byte[] CreateWrongAnswerWav()
        {
            // Classic low descending "wrong answer" two-tone buzzer: Bb3/G3 -> Eb3
            double durationSec = 0.38;
            int numSamples = (int)(SampleRate * durationSec);
            double[] samples = new double[numSamples];

            AddBuzzerNote(samples, 0.00, 0.15, 220.00, 0.28); // A3
            AddBuzzerNote(samples, 0.15, 0.22, 164.81, 0.30); // E3

            return EncodeWav(samples);
        }

        public static byte[] CreateSoftTickWav()
        {
            // Subtle crisp mechanical-style tap for optional English typing sound
            double durationSec = 0.022;
            int numSamples = (int)(SampleRate * durationSec);
            double[] samples = new double[numSamples];
            Random rng = new Random(42);

            for (int i = 0; i < numSamples; i++)
            {
                double t = (double)i / SampleRate;
                double env = Math.Exp(-t * 220.0);
                double body = Math.Sin(2.0 * Math.PI * 1900.0 * t) * 0.65;
                double click = (rng.NextDouble() * 2.0 - 1.0) * 0.35;
                samples[i] = (body + click) * env * 0.22;
            }

            return EncodeWav(samples);
        }

        private static void AddChimeNote(double[] buffer, double startSec, double lengthSec, double freq, double volume)
        {
            int start = (int)(startSec * SampleRate);
            int len = (int)(lengthSec * SampleRate);

            for (int i = 0; i < len && (start + i) < buffer.Length; i++)
            {
                double t = (double)i / SampleRate;
                double attack = Math.Min(1.0, t / 0.008);
                double decay = Math.Exp(-t * 9.5);
                double env = attack * decay;

                double wave = Math.Sin(2.0 * Math.PI * freq * t)
                            + 0.25 * Math.Sin(2.0 * Math.PI * freq * 2.0 * t) * Math.Exp(-t * 14.0)
                            + 0.08 * Math.Sin(2.0 * Math.PI * freq * 3.0 * t) * Math.Exp(-t * 20.0);

                buffer[start + i] += wave * env * volume;
            }
        }

        private static void AddBuzzerNote(double[] buffer, double startSec, double lengthSec, double freq, double volume)
        {
            int start = (int)(startSec * SampleRate);
            int len = (int)(lengthSec * SampleRate);

            for (int i = 0; i < len && (start + i) < buffer.Length; i++)
            {
                double t = (double)i / SampleRate;
                double attack = Math.Min(1.0, t / 0.010);
                double release = 1.0;
                double rem = lengthSec - t;
                if (rem < 0.03) release = Math.Max(0.0, rem / 0.03);
                double env = attack * release * Math.Exp(-t * 3.5);

                // Warm filtered-square / saw hybrid so it sounds unmistakably like a soft "wrong" buzzer
                double p = 2.0 * Math.PI * freq * t;
                double wave = 0.65 * Math.Sin(p)
                            + 0.35 * Math.Sin(2.0 * p)
                            + 0.22 * Math.Sin(3.0 * p)
                            + 0.12 * Math.Sin(4.0 * p);

                buffer[start + i] += wave * env * volume;
            }
        }

        private static byte[] EncodeWav(double[] samples)
        {
            int dataBytes = samples.Length * 2;
            MemoryStream ms = new MemoryStream(44 + dataBytes);
            BinaryWriter bw = new BinaryWriter(ms);

            // RIFF header
            bw.Write(Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(Encoding.ASCII.GetBytes("WAVE"));

            // fmt chunk
            bw.Write(Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1); // PCM
            bw.Write((short)1); // Mono
            bw.Write(SampleRate);
            bw.Write(SampleRate * 2); // ByteRate
            bw.Write((short)2); // BlockAlign
            bw.Write((short)16); // BitsPerSample

            // data chunk
            bw.Write(Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);

            for (int i = 0; i < samples.Length; i++)
            {
                double s = samples[i];
                if (s > 0.98) s = 0.98;
                if (s < -0.98) s = -0.98;
                bw.Write((short)(s * short.MaxValue));
            }

            bw.Flush();
            return ms.ToArray();
        }
    }

    internal class OverlayForm : Form
    {
        private string _labelText = "En";
        private Color _bgColor = Color.FromArgb(30, 107, 255);
        private Color _borderColor = Color.FromArgb(130, 180, 255);
        private Color _fgColor = Color.White;

        private readonly System.Windows.Forms.Timer _animTimer;
        private int _elapsedMs = 0;
        private const int HoldMs = 950;
        private const int FadeMs = 550;
        private double _maxOpacity = 0.42;

        public OverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.StartPosition = FormStartPosition.Manual;
            this.Size = new Size(116, 116);
            this.DoubleBuffered = true;
            this.BackColor = Color.Magenta;
            this.TransparencyKey = Color.Magenta;
            this.Opacity = 0.0;

            _animTimer = new System.Windows.Forms.Timer();
            _animTimer.Interval = 20;
            _animTimer.Tick += OnAnimTick;
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= NativeMethods.WS_EX_LAYERED
                            | NativeMethods.WS_EX_TRANSPARENT
                            | NativeMethods.WS_EX_TOPMOST
                            | NativeMethods.WS_EX_TOOLWINDOW
                            | NativeMethods.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        public void ShowLanguage(string code, LabelPosition pos, double maxOpacity)
        {
            _maxOpacity = maxOpacity;

            if (string.Equals(code, "Th", StringComparison.OrdinalIgnoreCase))
            {
                _labelText = "Th";
                _bgColor = Color.FromArgb(255, 204, 20);       // Bright Yellow
                _borderColor = Color.FromArgb(255, 238, 130);  // Soft highlight
                _fgColor = Color.FromArgb(32, 26, 0);          // Deep dark brown/black for high contrast
            }
            else if (string.Equals(code, "En", StringComparison.OrdinalIgnoreCase))
            {
                _labelText = "En";
                _bgColor = Color.FromArgb(24, 108, 255);       // Crisp Blue
                _borderColor = Color.FromArgb(135, 185, 255);  // Soft highlight
                _fgColor = Color.White;
            }
            else
            {
                _labelText = code;
                _bgColor = Color.FromArgb(90, 96, 110);
                _borderColor = Color.FromArgb(180, 188, 200);
                _fgColor = Color.White;
            }

            Point loc = ComputeLocation(pos);
            this.Location = loc;
            _elapsedMs = 0;
            this.Opacity = _maxOpacity;
            this.Invalidate();

            if (!this.Visible)
            {
                NativeMethods.ShowWindow(this.Handle, NativeMethods.SW_SHOWNOACTIVATE);
            }
            NativeMethods.SetWindowPos(
                this.Handle,
                NativeMethods.HWND_TOPMOST,
                loc.X, loc.Y, 0, 0,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_SHOWWINDOW);

            _animTimer.Start();
        }

        private Point ComputeLocation(LabelPosition pos)
        {
            Screen screen = Screen.FromPoint(Cursor.Position);
            Rectangle wa = screen.WorkingArea;
            int x, y;

            if (pos == LabelPosition.Center)
            {
                x = wa.Left + (wa.Width - this.Width) / 2;
                y = wa.Top + (wa.Height - this.Height) / 2;
            }
            else if (pos == LabelPosition.NearCursor)
            {
                Point cp = Cursor.Position;
                x = cp.X + 18;
                y = cp.Y - this.Height - 12;
                if (x + this.Width > wa.Right - 10) x = cp.X - this.Width - 18;
                if (y < wa.Top + 10) y = cp.Y + 24;
            }
            else
            {
                // BottomCenter
                x = wa.Left + (wa.Width - this.Width) / 2;
                y = wa.Bottom - this.Height - 76;
            }

            return new Point(x, y);
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            _elapsedMs += _animTimer.Interval;

            if (_elapsedMs <= HoldMs)
            {
                this.Opacity = _maxOpacity;
            }
            else if (_elapsedMs <= HoldMs + FadeMs)
            {
                double t = (double)(_elapsedMs - HoldMs) / FadeMs;
                double eased = 1.0 - (t * t);
                this.Opacity = Math.Max(0.0, _maxOpacity * eased);
            }
            else
            {
                _animTimer.Stop();
                this.Opacity = 0.0;
                this.Hide();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.Clear(Color.Magenta);

            Rectangle rect = new Rectangle(2, 2, this.Width - 4, this.Height - 4);
            using (SolidBrush bg = new SolidBrush(_bgColor))
            {
                g.FillEllipse(bg, rect);
            }

            using (Font font = new Font("Segoe UI", 30f, FontStyle.Bold, GraphicsUnit.Point))
            using (SolidBrush fg = new SolidBrush(_fgColor))
            using (StringFormat sf = new StringFormat())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(_labelText, font, fg, rect, sf);
            }
        }

        private static GraphicsPath CreateRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _animTimer.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal class LangIndicatorApp : ApplicationContext
    {
        private const string StartupRunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
        private const string StartupValueName = "LangIndicator";

        private readonly AppSettings _settings;
        private readonly OverlayForm _overlay;
        private readonly NotifyIcon _trayIcon;
        private readonly System.Windows.Forms.Timer _pollTimer;

        private readonly byte[] _rightWav;
        private readonly byte[] _wrongWav;
        private readonly byte[] _tickWav;

        private readonly NativeMethods.LowLevelKeyboardProc _kbProc;
        private IntPtr _kbHook = IntPtr.Zero;

        private string _lastLangCode = "";
        private bool _wasIdle = false;
        private bool _skipFirstLangNotification = true;

        private ToolStripMenuItem _miStatus;
        private ToolStripMenuItem _miShowLabel;
        private ToolStripMenuItem _miPlaySound;
        private ToolStripMenuItem _miShowOnSwitch;
        private ToolStripMenuItem _miShowOnIdle;
        private ToolStripMenuItem _miTypingSound;
        private ToolStripMenuItem _miStartup;

        private ToolStripMenuItem _miIdle10s;
        private ToolStripMenuItem _miIdle1m;
        private ToolStripMenuItem _miIdle3m;
        private ToolStripMenuItem _miIdle5m;
        private ToolStripMenuItem _miIdle10m;
        private ToolStripMenuItem _miIdle15m;

        private ToolStripMenuItem _miPosBottom;
        private ToolStripMenuItem _miPosCenter;
        private ToolStripMenuItem _miPosCursor;

        private ToolStripMenuItem _miOp25;
        private ToolStripMenuItem _miOp42;
        private ToolStripMenuItem _miOp60;
        private ToolStripMenuItem _miOp85;

        private Icon _currentTrayIcon;

        public LangIndicatorApp()
        {
            _settings = AppSettings.Load();
            _overlay = new OverlayForm();
            // Ensure handle exists so BeginInvoke from the keyboard hook always succeeds
            IntPtr ensureHandle = _overlay.Handle;
            if (ensureHandle == IntPtr.Zero) { }

            _rightWav = SoundSynthesizer.CreateRightAnswerWav();
            _wrongWav = SoundSynthesizer.CreateWrongAnswerWav();
            _tickWav = SoundSynthesizer.CreateSoftTickWav();

            _lastLangCode = GetCurrentLanguageCode();

            _trayIcon = new NotifyIcon();
            _trayIcon.Visible = true;
            _trayIcon.ContextMenuStrip = BuildContextMenu();
            _trayIcon.DoubleClick += delegate { TriggerIndicator(_lastLangCode, true); };
            UpdateTrayAppearance(_lastLangCode);

            _kbProc = KeyboardHookCallback;
            InstallKeyboardHook();

            _pollTimer = new System.Windows.Forms.Timer();
            _pollTimer.Interval = 120;
            _pollTimer.Tick += OnPollTick;
            _pollTimer.Start();

            // Show a gentle initial indicator on launch so the user knows it's running
            TriggerIndicator(_lastLangCode, false);
        }

        private ContextMenuStrip BuildContextMenu()
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            _miStatus = new ToolStripMenuItem("Current: " + _lastLangCode);
            _miStatus.Font = new Font(_miStatus.Font, FontStyle.Bold);
            _miStatus.Click += delegate { TriggerIndicator(_lastLangCode, true); };
            menu.Items.Add(_miStatus);
            menu.Items.Add(new ToolStripSeparator());

            _miShowLabel = new ToolStripMenuItem("Show Label (En / Th)");
            _miShowLabel.Checked = _settings.ShowLabel;
            _miShowLabel.Click += delegate
            {
                _settings.ShowLabel = !_settings.ShowLabel;
                _miShowLabel.Checked = _settings.ShowLabel;
                _settings.Save();
            };
            menu.Items.Add(_miShowLabel);

            _miPlaySound = new ToolStripMenuItem("Play Sound (En=Right, Th=Wrong)");
            _miPlaySound.Checked = _settings.PlaySwitchSound;
            _miPlaySound.Click += delegate
            {
                _settings.PlaySwitchSound = !_settings.PlaySwitchSound;
                _miPlaySound.Checked = _settings.PlaySwitchSound;
                _settings.Save();
            };
            menu.Items.Add(_miPlaySound);

            _miShowOnSwitch = new ToolStripMenuItem("Alert on Language Switch");
            _miShowOnSwitch.Checked = _settings.ShowOnSwitch;
            _miShowOnSwitch.Click += delegate
            {
                _settings.ShowOnSwitch = !_settings.ShowOnSwitch;
                _miShowOnSwitch.Checked = _settings.ShowOnSwitch;
                _settings.Save();
            };
            menu.Items.Add(_miShowOnSwitch);

            _miShowOnIdle = new ToolStripMenuItem("Alert After Idle");
            _miShowOnIdle.Checked = _settings.ShowOnIdleWake;
            _miShowOnIdle.Click += delegate
            {
                _settings.ShowOnIdleWake = !_settings.ShowOnIdleWake;
                _miShowOnIdle.Checked = _settings.ShowOnIdleWake;
                _settings.Save();
            };
            menu.Items.Add(_miShowOnIdle);

            _miTypingSound = new ToolStripMenuItem("Soft Click Sound When Typing En");
            _miTypingSound.Checked = _settings.PlayTypingSoundOnEn;
            _miTypingSound.Click += delegate
            {
                _settings.PlayTypingSoundOnEn = !_settings.PlayTypingSoundOnEn;
                _miTypingSound.Checked = _settings.PlayTypingSoundOnEn;
                _settings.Save();
            };
            menu.Items.Add(_miTypingSound);

            menu.Items.Add(new ToolStripSeparator());

            // Idle threshold submenu
            ToolStripMenuItem idleMenu = new ToolStripMenuItem("Idle Time Threshold");
            _miIdle10s = CreateIdleItem("10 seconds (Test)", 10);
            _miIdle1m = CreateIdleItem("1 minute", 60);
            _miIdle3m = CreateIdleItem("3 minutes", 180);
            _miIdle5m = CreateIdleItem("5 minutes", 300);
            _miIdle10m = CreateIdleItem("10 minutes", 600);
            _miIdle15m = CreateIdleItem("15 minutes", 900);
            idleMenu.DropDownItems.AddRange(new ToolStripItem[] { _miIdle10s, _miIdle1m, _miIdle3m, _miIdle5m, _miIdle10m, _miIdle15m });
            menu.Items.Add(idleMenu);

            // Position submenu
            ToolStripMenuItem posMenu = new ToolStripMenuItem("Label Position");
            _miPosBottom = CreatePosItem("Bottom Center", LabelPosition.BottomCenter);
            _miPosCenter = CreatePosItem("Screen Center", LabelPosition.Center);
            _miPosCursor = CreatePosItem("Near Mouse Cursor", LabelPosition.NearCursor);
            posMenu.DropDownItems.AddRange(new ToolStripItem[] { _miPosBottom, _miPosCenter, _miPosCursor });
            menu.Items.Add(posMenu);

            // Opacity submenu
            ToolStripMenuItem opMenu = new ToolStripMenuItem("Label Opacity");
            _miOp25 = CreateOpacityItem("25%", 0.25);
            _miOp42 = CreateOpacityItem("42% (Default)", 0.42);
            _miOp60 = CreateOpacityItem("60%", 0.60);
            _miOp85 = CreateOpacityItem("85%", 0.85);
            opMenu.DropDownItems.AddRange(new ToolStripItem[] { _miOp25, _miOp42, _miOp60, _miOp85 });
            menu.Items.Add(opMenu);

            // Test submenu
            ToolStripMenuItem testMenu = new ToolStripMenuItem("Test Alert");
            ToolStripMenuItem testEn = new ToolStripMenuItem("Test \"En\" (Blue + Right Answer)");
            testEn.Click += delegate { TriggerIndicator("En", true); };
            ToolStripMenuItem testTh = new ToolStripMenuItem("Test \"Th\" (Yellow + Wrong Answer)");
            testTh.Click += delegate { TriggerIndicator("Th", true); };
            testMenu.DropDownItems.Add(testEn);
            testMenu.DropDownItems.Add(testTh);
            menu.Items.Add(testMenu);

            menu.Items.Add(new ToolStripSeparator());

            _miStartup = new ToolStripMenuItem("Start with Windows");
            _miStartup.Checked = IsStartupEnabled();
            _miStartup.Click += delegate
            {
                bool next = !IsStartupEnabled();
                SetStartupEnabled(next);
                _miStartup.Checked = next;
            };
            menu.Items.Add(_miStartup);

            ToolStripMenuItem exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += delegate { ExitApp(); };
            menu.Items.Add(exitItem);

            SyncChecks();
            return menu;
        }

        private ToolStripMenuItem CreateIdleItem(string text, int seconds)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += delegate
            {
                _settings.IdleSeconds = seconds;
                _wasIdle = false;
                SyncChecks();
                _settings.Save();
            };
            return item;
        }

        private ToolStripMenuItem CreatePosItem(string text, LabelPosition pos)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += delegate
            {
                _settings.Position = pos;
                SyncChecks();
                _settings.Save();
            };
            return item;
        }

        private ToolStripMenuItem CreateOpacityItem(string text, double opacity)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(text);
            item.Click += delegate
            {
                _settings.MaxOpacity = opacity;
                SyncChecks();
                _settings.Save();
                _overlay.ShowLanguage(_lastLangCode, _settings.Position, _settings.MaxOpacity);
            };
            return item;
        }

        private void SyncChecks()
        {
            _miIdle10s.Checked = (_settings.IdleSeconds == 10);
            _miIdle1m.Checked = (_settings.IdleSeconds == 60);
            _miIdle3m.Checked = (_settings.IdleSeconds == 180);
            _miIdle5m.Checked = (_settings.IdleSeconds == 300);
            _miIdle10m.Checked = (_settings.IdleSeconds == 600);
            _miIdle15m.Checked = (_settings.IdleSeconds == 900);

            _miPosBottom.Checked = (_settings.Position == LabelPosition.BottomCenter);
            _miPosCenter.Checked = (_settings.Position == LabelPosition.Center);
            _miPosCursor.Checked = (_settings.Position == LabelPosition.NearCursor);

            _miOp25.Checked = Math.Abs(_settings.MaxOpacity - 0.25) < 0.03;
            _miOp42.Checked = Math.Abs(_settings.MaxOpacity - 0.42) < 0.03;
            _miOp60.Checked = Math.Abs(_settings.MaxOpacity - 0.60) < 0.03;
            _miOp85.Checked = Math.Abs(_settings.MaxOpacity - 0.85) < 0.03;
        }

        private void InstallKeyboardHook()
        {
            IntPtr hMod = NativeMethods.GetModuleHandle(null);
            _kbHook = NativeMethods.SetWindowsHookEx(NativeMethods.WH_KEYBOARD_LL, _kbProc, hMod, 0);
        }

        private IntPtr KeyboardHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int msg = wParam.ToInt32();
                if (msg == NativeMethods.WM_KEYDOWN || msg == NativeMethods.WM_SYSKEYDOWN)
                {
                    bool wasIdleNow = _wasIdle;
                    if (wasIdleNow)
                    {
                        _wasIdle = false;
                        if (_settings.ShowOnIdleWake && _overlay.IsHandleCreated)
                        {
                            _overlay.BeginInvoke((MethodInvoker)delegate
                            {
                                string lang = GetCurrentLanguageCode();
                                _lastLangCode = lang;
                                UpdateTrayAppearance(lang);
                                TriggerIndicator(lang, false);
                            });
                        }
                    }
                    else if (_settings.PlayTypingSoundOnEn && string.Equals(_lastLangCode, "En", StringComparison.OrdinalIgnoreCase))
                    {
                        NativeMethods.KBDLLHOOKSTRUCT kb = (NativeMethods.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(NativeMethods.KBDLLHOOKSTRUCT));
                        if (!IsModifierKey(kb.vkCode))
                        {
                            ThreadPool.QueueUserWorkItem(delegate { PlayWavBytes(_tickWav); });
                        }
                    }
                }
            }
            return NativeMethods.CallNextHookEx(_kbHook, nCode, wParam, lParam);
        }

        private static bool IsModifierKey(uint vk)
        {
            // Ignore Shift, Ctrl, Alt, Win, CapsLock
            return vk == 0x10 || vk == 0xA0 || vk == 0xA1
                || vk == 0x11 || vk == 0xA2 || vk == 0xA3
                || vk == 0x12 || vk == 0xA4 || vk == 0xA5
                || vk == 0x5B || vk == 0x5C || vk == 0x14;
        }

        private void OnPollTick(object sender, EventArgs e)
        {
            uint idleMs = NativeMethods.GetIdleMilliseconds();
            uint thresholdMs = (uint)_settings.IdleSeconds * 1000u;

            if (idleMs >= thresholdMs)
            {
                _wasIdle = true;
            }

            string current = GetCurrentLanguageCode();
            if (!string.Equals(current, _lastLangCode, StringComparison.Ordinal))
            {
                _lastLangCode = current;
                UpdateTrayAppearance(current);

                if (_skipFirstLangNotification)
                {
                    _skipFirstLangNotification = false;
                }
                else if (_settings.ShowOnSwitch)
                {
                    TriggerIndicator(current, false);
                }
            }
            else if (_skipFirstLangNotification)
            {
                _skipFirstLangNotification = false;
            }
        }

        private void TriggerIndicator(string langCode, bool forceBoth)
        {
            if (forceBoth || _settings.ShowLabel)
            {
                _overlay.ShowLanguage(langCode, _settings.Position, _settings.MaxOpacity);
            }

            if (forceBoth || _settings.PlaySwitchSound)
            {
                byte[] wav = null;
                if (string.Equals(langCode, "En", StringComparison.OrdinalIgnoreCase))
                {
                    wav = _rightWav;
                }
                else if (string.Equals(langCode, "Th", StringComparison.OrdinalIgnoreCase))
                {
                    wav = _wrongWav;
                }

                if (wav != null)
                {
                    byte[] data = wav;
                    ThreadPool.QueueUserWorkItem(delegate { PlayWavBytes(data); });
                }
            }
        }

        private static void PlayWavBytes(byte[] wavBytes)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(wavBytes))
                using (SoundPlayer sp = new SoundPlayer(ms))
                {
                    sp.PlaySync();
                }
            }
            catch
            {
                // Ignore audio playback errors
            }
        }

        private static string GetCurrentLanguageCode()
        {
            IntPtr hwnd = NativeMethods.GetForegroundWindow();
            uint pid;
            uint tid = NativeMethods.GetWindowThreadProcessId(hwnd, out pid);
            IntPtr hkl = NativeMethods.GetKeyboardLayout(tid);
            int langId = hkl.ToInt32() & 0xFFFF;
            int primaryLang = langId & 0x3FF;

            if (primaryLang == 0x1E) return "Th";
            if (primaryLang == 0x09) return "En";

            try
            {
                CultureInfo ci = new CultureInfo(langId);
                string iso = ci.TwoLetterISOLanguageName;
                if (iso.Length >= 2)
                {
                    return char.ToUpper(iso[0]) + iso.Substring(1, 1).ToLower();
                }
            }
            catch
            {
                // fallback below
            }
            return "En";
        }

        private void UpdateTrayAppearance(string langCode)
        {
            if (_miStatus != null)
            {
                string desc = langCode == "Th" ? "Th (Thai)" : (langCode == "En" ? "En (English)" : langCode);
                _miStatus.Text = "Current: " + desc;
            }

            _trayIcon.Text = "LangIndicator - " + langCode;

            Icon newIcon = CreateTrayIcon(langCode);
            Icon oldIcon = _currentTrayIcon;
            _currentTrayIcon = newIcon;
            _trayIcon.Icon = newIcon;

            if (oldIcon != null)
            {
                NativeMethods.DestroyIcon(oldIcon.Handle);
                oldIcon.Dispose();
            }
        }

        private static Icon CreateTrayIcon(string langCode)
        {
            Bitmap bmp = new Bitmap(32, 32);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.Transparent);

                Color bg = Color.FromArgb(24, 108, 255);
                Color fg = Color.White;
                if (string.Equals(langCode, "Th", StringComparison.OrdinalIgnoreCase))
                {
                    bg = Color.FromArgb(255, 204, 20);
                    fg = Color.FromArgb(32, 26, 0);
                }
                else if (!string.Equals(langCode, "En", StringComparison.OrdinalIgnoreCase))
                {
                    bg = Color.FromArgb(90, 96, 110);
                }

                using (SolidBrush brush = new SolidBrush(bg))
                {
                    g.FillEllipse(brush, new Rectangle(1, 1, 30, 30));
                }

                using (Font font = new Font("Segoe UI", 12.5f, FontStyle.Bold, GraphicsUnit.Point))
                using (SolidBrush textBrush = new SolidBrush(fg))
                using (StringFormat sf = new StringFormat())
                {
                    sf.Alignment = StringAlignment.Center;
                    sf.LineAlignment = StringAlignment.Center;
                    g.DrawString(langCode, font, textBrush, new RectangleF(0, 1, 32, 31), sf);
                }
            }

            IntPtr hIcon = bmp.GetHicon();
            Icon icon = Icon.FromHandle(hIcon);
            bmp.Dispose();
            return icon;
        }

        private static GraphicsPath CreateSmallRoundedRect(Rectangle bounds, int radius)
        {
            int d = radius * 2;
            GraphicsPath path = new GraphicsPath();
            path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private static bool IsStartupEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRunKey, false))
                {
                    if (key == null) return false;
                    return key.GetValue(StartupValueName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetStartupEnabled(bool enable)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRunKey, true))
                {
                    if (key == null) return;
                    if (enable)
                    {
                        key.SetValue(StartupValueName, "\"" + Application.ExecutablePath + "\"");
                    }
                    else
                    {
                        key.DeleteValue(StartupValueName, false);
                    }
                }
            }
            catch
            {
                // Ignore registry errors
            }
        }

        private void ExitApp()
        {
            _pollTimer.Stop();
            if (_kbHook != IntPtr.Zero)
            {
                NativeMethods.UnhookWindowsHookEx(_kbHook);
                _kbHook = IntPtr.Zero;
            }
            _trayIcon.Visible = false;
            _trayIcon.Dispose();
            _overlay.Dispose();
            if (_currentTrayIcon != null)
            {
                NativeMethods.DestroyIcon(_currentTrayIcon.Handle);
                _currentTrayIcon.Dispose();
            }
            Application.Exit();
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\LangIndicator_TH_EN_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new LangIndicatorApp());
            }
        }
    }
}
