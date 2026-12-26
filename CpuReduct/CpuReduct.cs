// CpuReduct v4.0 - CPU cap (Mem Reduct-style tray) + real memory cleaning.
// Single file, C# 5 compatible (csc.exe .NET Framework 4.x).
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Settings
{
    public int Cap = 70;
    public int UserCap = 70;
    // General
    public bool StartMinimized = true;
    public bool AlwaysOnTop = false;
    public string Language = "en";          // en / bn
    // CPU Reduction
    public bool AutoCap = true;
    public int AutoThreshold = 70;
    public bool IntervalOn = false;
    public int IntervalMinutes = 10;
    public bool HotkeyOn = true;
    public string HotkeyKey = "C";          // C / R  (Ctrl+Alt+key)
    public bool ApplyAC = true;             // plugged in
    public bool ApplyDC = true;             // battery
    public bool DisableTurbo = false;       // cap <100 keeps boost off on most CPUs
    // Appearance
    public bool DarkTheme = false;
    public int FontSize = 9;
    // Tray Icon
    public int WarnPct = 60;
    public int DangerPct = 85;
    public string ColorNormal = "Green";
    public string ColorWarn = "Orange";
    public string ColorDanger = "Red";
    public int TrayTransparency = 100;      // opacity %
    public bool TrayBorder = false;
    public bool TrayRounded = true;
    public string ClickSingle = "Open";     // Open/Reduce/Toggle/Settings/None
    public string ClickDouble = "Open";
    public string ClickMiddle = "Reduce";
    // Advanced
    public bool Logging = false;
    public bool ConfirmReduce = false;
    public bool Notifications = true;
    // Memory cleaning (Mem Reduct-style). Safe defaults: threshold auto-clean
    // at 90%, interval OFF, only working sets + system file cache selected.
    public bool MemAutoThresholdOn = true;
    public int MemAutoThreshold = 90;
    public bool MemIntervalOn = false;
    public int MemIntervalMinutes = 30;
    public bool CleanWorkingSets = true;
    public bool CleanStandbyList = false;
    public bool CleanModifiedList = false;
    public bool CleanSystemFileCache = true;
    public bool MemHotkeyOn = true;         // Ctrl+Alt+M
    public bool ConfirmClean = false;
    public bool LogCleans = true;
    public string TrayShow = "CPU";         // CPU / RAM / Max
    // Per-process extras (comma-separated process names, no .exe needed)
    public bool LimitProcessesOn = false;
    public string LimitProcesses = "";
    public string ExcludeProcesses = "";    // never trim / never limit these

    public static string IniPath
    {
        get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CpuReduct.ini"); }
    }
    public static string LogPath
    {
        get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CpuReduct.log"); }
    }

    public static Settings Load()
    {
        Settings s = new Settings();
        try
        {
            if (!File.Exists(IniPath)) return s;
            foreach (string raw in File.ReadAllLines(IniPath))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq < 1) continue;
                string k = line.Substring(0, eq).Trim().ToLower();
                string v = line.Substring(eq + 1).Trim();
                int n; bool b;
                if (k == "cap" && int.TryParse(v, out n)) { s.Cap = Clamp(n, 30, 100); s.UserCap = s.Cap; }
                else if (k == "usercap" && int.TryParse(v, out n)) s.UserCap = Clamp(n, 30, 100);
                else if (k == "startminimized" && bool.TryParse(v, out b)) s.StartMinimized = b;
                else if (k == "alwaysontop" && bool.TryParse(v, out b)) s.AlwaysOnTop = b;
                else if (k == "language") s.Language = (v.ToLower() == "bn") ? "bn" : "en";
                else if (k == "autocap" && bool.TryParse(v, out b)) s.AutoCap = b;
                else if (k == "autothreshold" && int.TryParse(v, out n)) s.AutoThreshold = Clamp(n, 50, 100);
                else if (k == "intervalon" && bool.TryParse(v, out b)) s.IntervalOn = b;
                else if (k == "intervalminutes" && int.TryParse(v, out n)) s.IntervalMinutes = Clamp(n, 1, 240);
                else if (k == "hotkey" && bool.TryParse(v, out b)) s.HotkeyOn = b;
                else if (k == "hotkeykey") s.HotkeyKey = (v.ToUpper() == "R") ? "R" : "C";
                else if (k == "applyac" && bool.TryParse(v, out b)) s.ApplyAC = b;
                else if (k == "applydc" && bool.TryParse(v, out b)) s.ApplyDC = b;
                else if (k == "disableturbo" && bool.TryParse(v, out b)) s.DisableTurbo = b;
                else if (k == "darktheme" && bool.TryParse(v, out b)) s.DarkTheme = b;
                else if (k == "fontsize" && int.TryParse(v, out n)) s.FontSize = Clamp(n, 8, 14);
                else if (k == "warnpct" && int.TryParse(v, out n)) s.WarnPct = Clamp(n, 10, 99);
                else if (k == "dangerpct" && int.TryParse(v, out n)) s.DangerPct = Clamp(n, 11, 100);
                else if (k == "colornormal") s.ColorNormal = v;
                else if (k == "colorwarn") s.ColorWarn = v;
                else if (k == "colordanger") s.ColorDanger = v;
                else if (k == "traytransparency" && int.TryParse(v, out n)) s.TrayTransparency = Clamp(n, 30, 100);
                else if (k == "trayborder" && bool.TryParse(v, out b)) s.TrayBorder = b;
                else if (k == "trayrounded" && bool.TryParse(v, out b)) s.TrayRounded = b;
                else if (k == "clicksingle") s.ClickSingle = v;
                else if (k == "clickdouble") s.ClickDouble = v;
                else if (k == "clickmiddle") s.ClickMiddle = v;
                else if (k == "logging" && bool.TryParse(v, out b)) s.Logging = b;
                else if (k == "confirmreduce" && bool.TryParse(v, out b)) s.ConfirmReduce = b;
                else if (k == "notifications" && bool.TryParse(v, out b)) s.Notifications = b;
                else if (k == "memautothresholdon" && bool.TryParse(v, out b)) s.MemAutoThresholdOn = b;
                else if (k == "memautothreshold" && int.TryParse(v, out n)) s.MemAutoThreshold = Clamp(n, 50, 99);
                else if (k == "memintervalon" && bool.TryParse(v, out b)) s.MemIntervalOn = b;
                else if (k == "memintervalminutes" && int.TryParse(v, out n)) s.MemIntervalMinutes = Clamp(n, 1, 1440);
                else if (k == "cleanworkingsets" && bool.TryParse(v, out b)) s.CleanWorkingSets = b;
                else if (k == "cleanstandbylist" && bool.TryParse(v, out b)) s.CleanStandbyList = b;
                else if (k == "cleanmodifiedlist" && bool.TryParse(v, out b)) s.CleanModifiedList = b;
                else if (k == "cleansystemfilecache" && bool.TryParse(v, out b)) s.CleanSystemFileCache = b;
                else if (k == "memhotkey" && bool.TryParse(v, out b)) s.MemHotkeyOn = b;
                else if (k == "confirmclean" && bool.TryParse(v, out b)) s.ConfirmClean = b;
                else if (k == "logcleans" && bool.TryParse(v, out b)) s.LogCleans = b;
                else if (k == "trayshow") s.TrayShow = (v == "RAM" || v == "Max") ? v : "CPU";
                else if (k == "limitprocesseson" && bool.TryParse(v, out b)) s.LimitProcessesOn = b;
                else if (k == "limitprocesses") s.LimitProcesses = v;
                else if (k == "excludeprocesses") s.ExcludeProcesses = v;
            }
        }
        catch { }
        if (s.DangerPct <= s.WarnPct) s.DangerPct = s.WarnPct + 1;
        return s;
    }

    public void Save()
    {
        try
        {
            string[] lines = new string[]
            {
                "[CpuReduct]",
                "Cap=" + Cap, "UserCap=" + UserCap,
                "StartMinimized=" + StartMinimized, "AlwaysOnTop=" + AlwaysOnTop,
                "Language=" + Language,
                "AutoCap=" + AutoCap, "AutoThreshold=" + AutoThreshold,
                "IntervalOn=" + IntervalOn, "IntervalMinutes=" + IntervalMinutes,
                "Hotkey=" + HotkeyOn, "HotkeyKey=" + HotkeyKey,
                "ApplyAC=" + ApplyAC, "ApplyDC=" + ApplyDC, "DisableTurbo=" + DisableTurbo,
                "DarkTheme=" + DarkTheme, "FontSize=" + FontSize,
                "WarnPct=" + WarnPct, "DangerPct=" + DangerPct,
                "ColorNormal=" + ColorNormal, "ColorWarn=" + ColorWarn, "ColorDanger=" + ColorDanger,
                "TrayTransparency=" + TrayTransparency, "TrayBorder=" + TrayBorder,
                "TrayRounded=" + TrayRounded,
                "ClickSingle=" + ClickSingle, "ClickDouble=" + ClickDouble, "ClickMiddle=" + ClickMiddle,
                "Logging=" + Logging, "ConfirmReduce=" + ConfirmReduce,
                "Notifications=" + Notifications,
                "MemAutoThresholdOn=" + MemAutoThresholdOn,
                "MemAutoThreshold=" + MemAutoThreshold,
                "MemIntervalOn=" + MemIntervalOn, "MemIntervalMinutes=" + MemIntervalMinutes,
                "CleanWorkingSets=" + CleanWorkingSets,
                "CleanStandbyList=" + CleanStandbyList,
                "CleanModifiedList=" + CleanModifiedList,
                "CleanSystemFileCache=" + CleanSystemFileCache,
                "MemHotkey=" + MemHotkeyOn, "ConfirmClean=" + ConfirmClean,
                "LogCleans=" + LogCleans, "TrayShow=" + TrayShow,
                "LimitProcessesOn=" + LimitProcessesOn,
                "LimitProcesses=" + LimitProcesses,
                "ExcludeProcesses=" + ExcludeProcesses
            };
            File.WriteAllLines(IniPath, lines);
        }
        catch { }
    }

    static int Clamp(int v, int lo, int hi)
    {
        if (v < lo) return lo;
        if (v > hi) return hi;
        return v;
    }
}

class CpuReduct : Form
{
    [DllImport("user32.dll")]
    static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr hIcon);

    const int WM_HOTKEY = 0x0312;
    const int HOTKEY_ID = 1;
    const int HOTKEY_ID_CLEAN = 2;

    // ---- Memory APIs ----
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    class MEMORYSTATUSEX
    {
        public uint dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    static extern bool GlobalMemoryStatusEx([In, Out] MEMORYSTATUSEX lpBuffer);
    [DllImport("psapi.dll", SetLastError = true)]
    static extern bool EmptyWorkingSet(IntPtr hProcess);
    [DllImport("ntdll.dll", SetLastError = true)]
    static extern int NtSetSystemInformation(int infoClass, ref int info, int length);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool SetSystemFileCacheSize(IntPtr min, IntPtr max, uint flags);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr GetCurrentProcess();
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(IntPtr h, uint access, out IntPtr token);
    [DllImport("advapi32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    static extern bool LookupPrivilegeValue(string system, string name, out long luid);
    [StructLayout(LayoutKind.Sequential)]
    struct TOKEN_PRIVILEGES { public uint Count; public long Luid; public uint Attributes; }
    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll,
        ref TOKEN_PRIVILEGES newState, int bufferLength, IntPtr prev, IntPtr retLen);
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern bool CloseHandle(IntPtr h);
    const string VERSION = "4.0";

    Settings cfg;
    NotifyIcon notify;
    System.Windows.Forms.Timer timer;
    TabControl tabs;
    TabPage tabDash, tabGeneral, tabCpu, tabMem, tabAppear, tabTray, tabAdv;
    Label lblUsage, lblCap, lblCpuInfo, lblSlider, lblTop, lblStatus, lblRam, lblMemInfo;
    Panel graph;
    ListView procList;
    TrackBar slider;
    Button btnReduce, btnRestore, btnApply, btnClean;
    List<int> history = new List<int>();
    List<int> historyRam = new List<int>();
    int usage = 0;
    int ramPct = 0;
    bool cleaning = false;
    DateTime lastClean = DateTime.MinValue;
    DateTime lastMemInterval = DateTime.Now;
    Dictionary<int, double> procCpuPrev = new Dictionary<int, double>();
    DateTime procCpuPrevTime = DateTime.MinValue;
    HashSet<int> limitedPids = new HashSet<int>();
    int tickCount = 0;
    DateTime lastApply = DateTime.MinValue;
    DateTime lastInterval = DateTime.Now;
    int aboveCount = 0, belowCount = 0;
    DateTime lastStepDown = DateTime.MinValue;
    DateTime autoPauseUntil = DateTime.MinValue;
    bool exiting = false;

    // settings controls
    CheckBox chkStartup, chkStartMin, chkTop;
    ComboBox cmbLanguage;
    CheckBox chkAutoCap, chkInterval, chkHotkey, chkAC, chkDC, chkTurbo;
    NumericUpDown numThreshold, numInterval;
    ComboBox cmbHotkeyKey;
    CheckBox chkDark;
    NumericUpDown numFont;
    NumericUpDown numWarn, numDanger, numTransparency;
    ComboBox cmbColNormal, cmbColWarn, cmbColDanger;
    CheckBox chkBorder, chkRounded;
    ComboBox cmbClickSingle, cmbClickDouble, cmbClickMiddle;
    CheckBox chkLogging, chkConfirm, chkNotify;
    CheckBox chkMemAuto, chkMemInterval, chkCleanWs, chkCleanStandby,
             chkCleanModified, chkCleanCache, chkMemHotkey, chkConfirmClean,
             chkLogCleans, chkLimitProcs;
    NumericUpDown numMemThreshold, numMemInterval;
    ComboBox cmbTrayShow;
    TextBox txtLimitProcs, txtExcludeProcs;
    ToolStripMenuItem menuStartup;

    string T(string en, string bn) { return cfg.Language == "bn" ? bn : en; }

    [STAThread]
    static void Main(string[] args)
    {
        int cliCap = -1;
        bool restore = false, reduce = false;
        foreach (string a in args)
        {
            string s = a.Trim().ToLower();
            if (s == "-restore" || s == "/restore") restore = true;
            else if (s == "-reduce" || s == "/reduce") reduce = true;
            else if (s.StartsWith("-cap"))
            {
                int n;
                if (int.TryParse(s.Substring(4), out n) && n >= 30 && n <= 100) cliCap = n;
            }
        }
        Settings cfg = Settings.Load();
        if (restore) { ApplyPowerCfg(cfg, 100); cfg.Cap = 100; cfg.Save(); return; }
        if (reduce)
        {
            int next = StepDownLevel(cfg.Cap);
            ApplyPowerCfg(cfg, next);
            cfg.Cap = next;
            cfg.Save();
            Log(cfg, "CLI -reduce: cap -> " + next + "%");
            return;
        }

        bool created;
        using (Mutex mutex = new Mutex(true, "CpuReduct_SingleInstance", out created))
        {
            if (!created) return;
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new CpuReduct(cliCap));
        }
    }

    CpuReduct(int cliCap)
    {
        cfg = Settings.Load();
        if (cliCap > 0) { cfg.Cap = cliCap; cfg.UserCap = cliCap; }

        Text = "CpuReduct " + VERSION;
        Size = new Size(580, 680);
        MinimumSize = new Size(540, 600);
        StartPosition = FormStartPosition.CenterScreen;
        TopMost = cfg.AlwaysOnTop;
        Font = new Font("Segoe UI", cfg.FontSize);

        BuildUi();
        BuildTray();
        ApplyTheme();
        ApplyLanguage();
        RegisterHotkeyIfOn();

        SetCap(cfg.UserCap, false, false);
        Notify("CpuReduct", T("CPU cap ", "CPU cap ") + cfg.UserCap + "% " +
            T("set. Right-click tray icon to change.", "bosano hoyeche. Tray icon-e right-click kore bodlao."));
        Log(cfg, "Started, cap " + cfg.UserCap + "%");

        Usage(); // prime counter
        timer = new System.Windows.Forms.Timer();
        timer.Interval = 1000;
        timer.Tick += delegate { Tick(); };
        timer.Start();
        Tick();

        if (cfg.StartMinimized)
        {
            WindowState = FormWindowState.Minimized;
            ShowInTaskbar = false;
            BeginInvoke(new MethodInvoker(delegate { Hide(); }));
        }
    }

    void RegisterHotkeyIfOn()
    {
        try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        try { UnregisterHotKey(Handle, HOTKEY_ID_CLEAN); } catch { }
        if (cfg.HotkeyOn)
        {
            uint vk = cfg.HotkeyKey == "R" ? 0x52u : 0x43u; // R / C
            RegisterHotKey(Handle, HOTKEY_ID, 0x0002 | 0x0001, vk); // Ctrl+Alt+key
        }
        if (cfg.MemHotkeyOn)
            RegisterHotKey(Handle, HOTKEY_ID_CLEAN, 0x0002 | 0x0001, 0x4Du); // Ctrl+Alt+M
    }

    void BuildUi()
    {
        tabs = new TabControl();
        tabs.Dock = DockStyle.Fill;
        Controls.Add(tabs);
        tabDash = new TabPage("Dashboard");
        tabGeneral = new TabPage("General");
        tabCpu = new TabPage("CPU Reduction");
        tabMem = new TabPage("Memory");
        tabAppear = new TabPage("Appearance");
        tabTray = new TabPage("Tray Icon");
        tabAdv = new TabPage("Advanced");
        TabPage[] pages = new TabPage[] { tabDash, tabGeneral, tabCpu, tabMem, tabAppear, tabTray, tabAdv };
        foreach (TabPage p in pages) { p.AutoScroll = true; tabs.TabPages.Add(p); }

        BuildDashboard(tabDash);
        BuildGeneral(tabGeneral);
        BuildCpuSettings(tabCpu);
        BuildMemorySettings(tabMem);
        BuildAppearance(tabAppear);
        BuildTraySettings(tabTray);
        BuildAdvanced(tabAdv);
    }

    void BuildDashboard(TabPage dash)
    {
        lblCpuInfo = new Label();
        lblCpuInfo.Text = CpuInfo();
        lblCpuInfo.Location = new Point(14, 10);
        lblCpuInfo.Size = new Size(530, 34);
        lblCpuInfo.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        dash.Controls.Add(lblCpuInfo);

        lblUsage = new Label();
        lblUsage.Location = new Point(14, 48);
        lblUsage.Size = new Size(260, 32);
        lblUsage.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        dash.Controls.Add(lblUsage);

        lblCap = new Label();
        lblCap.Location = new Point(300, 48);
        lblCap.Size = new Size(260, 32);
        lblCap.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        lblCap.ForeColor = Color.DarkGreen;
        dash.Controls.Add(lblCap);

        lblRam = new Label();
        lblRam.Location = new Point(14, 82);
        lblRam.Size = new Size(260, 28);
        lblRam.Font = new Font("Segoe UI", 14, FontStyle.Bold);
        lblRam.ForeColor = Color.DarkBlue;
        dash.Controls.Add(lblRam);

        btnClean = new Button();
        btnClean.Text = "Clean Memory";
        btnClean.Location = new Point(443, 80);
        btnClean.Size = new Size(105, 32);
        btnClean.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        btnClean.Click += delegate { CleanMemoryNow(true, "button"); };
        dash.Controls.Add(btnClean);

        lblMemInfo = new Label();
        lblMemInfo.Location = new Point(300, 82);
        lblMemInfo.Size = new Size(140, 44);
        dash.Controls.Add(lblMemInfo);

        graph = new Panel();
        graph.Location = new Point(14, 128);
        graph.Size = new Size(532, 95);
        graph.BackColor = Color.FromArgb(24, 24, 28);
        graph.BorderStyle = BorderStyle.FixedSingle;
        graph.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        graph.Paint += PaintGraph;
        dash.Controls.Add(graph);

        lblTop = new Label();
        lblTop.Location = new Point(14, 230);
        lblTop.Size = new Size(320, 20);
        dash.Controls.Add(lblTop);

        procList = new ListView();
        procList.Location = new Point(14, 252);
        procList.Size = new Size(532, 130);
        procList.View = View.Details;
        procList.FullRowSelect = true;
        procList.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        procList.Columns.Add("Process", 300);
        procList.Columns.Add("CPU %", 90);
        procList.Columns.Add("Memory (MB)", 130);
        dash.Controls.Add(procList);

        int x = 14;
        foreach (int pct in new int[] { 50, 70, 85, 100 })
        {
            Button b = new Button();
            b.Text = pct + "%";
            b.Tag = pct;
            b.Location = new Point(x, 390);
            b.Size = new Size(68, 32);
            b.Click += delegate(object s, EventArgs e)
            {
                int p = (int)((Button)s).Tag;
                slider.Value = p;
                SetCap(p, true, true);
            };
            dash.Controls.Add(b);
            x += 76;
        }

        btnRestore = new Button();
        btnRestore.Location = new Point(330, 390);
        btnRestore.Size = new Size(105, 32);
        btnRestore.Click += delegate { slider.Value = 100; SetCap(100, true, true); };
        dash.Controls.Add(btnRestore);

        btnReduce = new Button();
        btnReduce.Location = new Point(443, 390);
        btnReduce.Size = new Size(105, 32);
        btnReduce.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        btnReduce.Click += delegate { ReduceNow(true); };
        dash.Controls.Add(btnReduce);

        slider = new TrackBar();
        slider.Minimum = 30;
        slider.Maximum = 100;
        slider.Value = cfg.UserCap;
        slider.TickFrequency = 5;
        slider.Location = new Point(14, 430);
        slider.Size = new Size(390, 45);
        slider.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        slider.ValueChanged += delegate { lblSlider.Text = slider.Value + "%"; };
        dash.Controls.Add(slider);

        lblSlider = new Label();
        lblSlider.Text = cfg.UserCap + "%";
        lblSlider.Location = new Point(412, 438);
        lblSlider.Size = new Size(50, 22);
        lblSlider.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        dash.Controls.Add(lblSlider);

        btnApply = new Button();
        btnApply.Location = new Point(468, 434);
        btnApply.Size = new Size(80, 32);
        btnApply.Click += delegate { SetCap(slider.Value, true, true); };
        dash.Controls.Add(btnApply);

        lblStatus = new Label();
        lblStatus.Location = new Point(14, 484);
        lblStatus.Size = new Size(532, 40);
        dash.Controls.Add(lblStatus);
    }

    void BuildGeneral(TabPage page)
    {
        int y = 16;
        chkStartup = AddCheck(page, "Start with Windows", IsStartup(), ref y);
        chkStartMin = AddCheck(page, "Start minimized (tray only)", cfg.StartMinimized, ref y);
        chkTop = AddCheck(page, "Always on top", cfg.AlwaysOnTop, ref y);
        cmbLanguage = AddCombo(page, "Language / Bhasha:", new string[] { "English", "Bangla" },
            cfg.Language == "bn" ? "Bangla" : "English", ref y);
        AddSaveButton(page, ref y);
        Button btnUpdate = new Button();
        btnUpdate.Text = "Check for updates";
        btnUpdate.Location = new Point(170, y - 42);
        btnUpdate.Size = new Size(160, 34);
        btnUpdate.Click += delegate
        {
            MessageBox.Show(T("You are using CpuReduct version ", "Tumi CpuReduct version ") + VERSION +
                T(".\nNo update server is configured; this is the latest build from Muse.",
                  " use korcho.\nUpdate server nai; etai Muse-er banano latest build."),
                "CpuReduct", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        page.Controls.Add(btnUpdate);
        Button btnAbout = new Button();
        btnAbout.Text = "About";
        btnAbout.Location = new Point(14, y + 4);
        btnAbout.Size = new Size(140, 34);
        btnAbout.Click += delegate { ShowAbout(); };
        page.Controls.Add(btnAbout);
    }

    void BuildCpuSettings(TabPage page)
    {
        int y = 16;
        Label h = AddLabel(page, "Cap targets:", ref y);
        h.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        chkAC = AddCheck(page, "Plugged in (AC)", cfg.ApplyAC, ref y);
        chkDC = AddCheck(page, "Battery (DC)", cfg.ApplyDC, ref y);
        chkTurbo = AddCheck(page, "Disable turbo/boost (99% even at 100% cap; boost stays off on most CPUs)", cfg.DisableTurbo, ref y);
        y += 6;
        chkAutoCap = AddCheck(page, "Auto reduction: step cap down while usage stays above threshold (never below your cap)", cfg.AutoCap, ref y);
        numThreshold = AddNum(page, "Auto threshold %:", cfg.AutoThreshold, 50, 100, ref y);
        chkInterval = AddCheck(page, "Auto reduction by interval: one step down every N minutes", cfg.IntervalOn, ref y);
        numInterval = AddNum(page, "Interval (minutes):", cfg.IntervalMinutes, 1, 240, ref y);
        chkHotkey = AddCheck(page, "Global hotkey (cap 70% / 100% toggle)", cfg.HotkeyOn, ref y);
        cmbHotkeyKey = AddCombo(page, "Hotkey:", new string[] { "Ctrl+Alt+C", "Ctrl+Alt+R" },
            "Ctrl+Alt+" + cfg.HotkeyKey, ref y);
        AddSaveButton(page, ref y);
    }

    void BuildMemorySettings(TabPage page)
    {
        int y = 16;
        Label h = AddLabel(page, "Memory areas to clean:", ref y);
        h.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        chkCleanWs = AddCheck(page, "Process working sets (trim apps; they reload data when needed)", cfg.CleanWorkingSets, ref y);
        chkCleanCache = AddCheck(page, "System file cache", cfg.CleanSystemFileCache, ref y);
        chkCleanModified = AddCheck(page, "Modified page list (needs administrator)", cfg.CleanModifiedList, ref y);
        chkCleanStandby = AddCheck(page, "Standby list (needs administrator; may cause a short pause)", cfg.CleanStandbyList, ref y);
        y += 6;
        chkMemAuto = AddCheck(page, "Auto clean when RAM usage reaches threshold", cfg.MemAutoThresholdOn, ref y);
        numMemThreshold = AddNum(page, "RAM threshold %:", cfg.MemAutoThreshold, 50, 99, ref y);
        chkMemInterval = AddCheck(page, "Auto clean by interval", cfg.MemIntervalOn, ref y);
        numMemInterval = AddNum(page, "Interval (minutes):", cfg.MemIntervalMinutes, 1, 1440, ref y);
        chkMemHotkey = AddCheck(page, "Global hotkey Ctrl+Alt+M = Clean Memory", cfg.MemHotkeyOn, ref y);
        chkConfirmClean = AddCheck(page, "Confirm before manual clean", cfg.ConfirmClean, ref y);
        chkLogCleans = AddCheck(page, "Log every clean (CpuReduct.log, next to exe)", cfg.LogCleans, ref y);
        y += 6;
        Label h2 = AddLabel(page, "Per-process (names separated by commas, .exe optional):", ref y);
        h2.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        chkLimitProcs = AddCheck(page, "Limit listed processes (Below Normal priority)", cfg.LimitProcessesOn, ref y);
        txtLimitProcs = AddText(page, "Limit list:", cfg.LimitProcesses, ref y);
        txtExcludeProcs = AddText(page, "Never touch:", cfg.ExcludeProcesses, ref y);
        AddSaveButton(page, ref y);
        Label note = AddLabel(page, "Note: cleaning frees cached RAM, but apps may reload data and feel slower for a moment. Standby/modified cleaning needs administrator rights and fails safely without them.", ref y);
        note.Size = new Size(520, 44);
    }

    TextBox AddText(TabPage page, string text, string val, ref int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(34, y + 2);
        l.Size = new Size(110, 22);
        page.Controls.Add(l);
        TextBox t = new TextBox();
        t.Text = val;
        t.Location = new Point(150, y);
        t.Size = new Size(380, 24);
        page.Controls.Add(t);
        y += 36;
        return t;
    }

    void BuildAppearance(TabPage page)
    {
        int y = 16;
        chkDark = AddCheck(page, "Dark theme", cfg.DarkTheme, ref y);
        numFont = AddNum(page, "Font size:", cfg.FontSize, 8, 14, ref y);
        AddSaveButton(page, ref y);
    }

    void BuildTraySettings(TabPage page)
    {
        int y = 16;
        numWarn = AddNum(page, "Warning level %:", cfg.WarnPct, 10, 99, ref y);
        numDanger = AddNum(page, "Danger level %:", cfg.DangerPct, 11, 100, ref y);
        string[] colors = new string[] { "Green", "Orange", "Red", "Blue", "Purple", "Gray" };
        cmbColNormal = AddCombo(page, "Normal color:", colors, cfg.ColorNormal, ref y);
        cmbColWarn = AddCombo(page, "Warning color:", colors, cfg.ColorWarn, ref y);
        cmbColDanger = AddCombo(page, "Danger color:", colors, cfg.ColorDanger, ref y);
        numTransparency = AddNum(page, "Icon opacity %:", cfg.TrayTransparency, 30, 100, ref y);
        chkBorder = AddCheck(page, "Show border", cfg.TrayBorder, ref y);
        chkRounded = AddCheck(page, "Rounded icon", cfg.TrayRounded, ref y);
        string[] actions = new string[] { "Open", "Reduce", "Toggle", "Clean", "Settings", "None" };
        cmbClickSingle = AddCombo(page, "Single click:", actions, cfg.ClickSingle, ref y);
        cmbClickDouble = AddCombo(page, "Double click:", actions, cfg.ClickDouble, ref y);
        cmbClickMiddle = AddCombo(page, "Middle click:", actions, cfg.ClickMiddle, ref y);
        cmbTrayShow = AddCombo(page, "Tray icon shows:", new string[] { "CPU", "RAM", "Max" },
            cfg.TrayShow, ref y);
        AddSaveButton(page, ref y);
    }

    void BuildAdvanced(TabPage page)
    {
        int y = 16;
        chkLogging = AddCheck(page, "Logging (CpuReduct.log, next to exe)", cfg.Logging, ref y);
        chkConfirm = AddCheck(page, "Confirm before manual reduction", cfg.ConfirmReduce, ref y);
        chkNotify = AddCheck(page, "Show notifications (with result)", cfg.Notifications, ref y);
        AddSaveButton(page, ref y);
        Label note = AddLabel(page, "Settings are saved in CpuReduct.ini (portable, next to exe).", ref y);
        note.Size = new Size(520, 22);
    }

    Label AddLabel(TabPage page, string text, ref int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(14, y);
        l.Size = new Size(520, 22);
        page.Controls.Add(l);
        y += 28;
        return l;
    }

    CheckBox AddCheck(TabPage page, string text, bool val, ref int y)
    {
        CheckBox c = new CheckBox();
        c.Text = text;
        c.Checked = val;
        c.Location = new Point(14, y);
        c.Size = new Size(530, 26);
        page.Controls.Add(c);
        y += 32;
        return c;
    }

    NumericUpDown AddNum(TabPage page, string text, int val, int lo, int hi, ref int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(34, y + 2);
        l.Size = new Size(190, 22);
        page.Controls.Add(l);
        NumericUpDown n = new NumericUpDown();
        n.Minimum = lo;
        n.Maximum = hi;
        n.Value = Math.Max(lo, Math.Min(hi, val));
        n.Location = new Point(230, y);
        n.Size = new Size(85, 24);
        page.Controls.Add(n);
        y += 36;
        return n;
    }

    ComboBox AddCombo(TabPage page, string text, string[] items, string val, ref int y)
    {
        Label l = new Label();
        l.Text = text;
        l.Location = new Point(34, y + 2);
        l.Size = new Size(190, 22);
        page.Controls.Add(l);
        ComboBox c = new ComboBox();
        c.DropDownStyle = ComboBoxStyle.DropDownList;
        c.Items.AddRange(items);
        c.SelectedItem = val;
        if (c.SelectedIndex < 0) c.SelectedIndex = 0;
        c.Location = new Point(230, y);
        c.Size = new Size(160, 24);
        page.Controls.Add(c);
        y += 36;
        return c;
    }

    void AddSaveButton(TabPage page, ref int y)
    {
        Button b = new Button();
        b.Text = "Save settings";
        b.Location = new Point(14, y + 6);
        b.Size = new Size(140, 34);
        b.Click += delegate { SaveSettingsFromUi(); };
        page.Controls.Add(b);
        y += 48;
    }

    void SaveSettingsFromUi()
    {
        cfg.StartMinimized = chkStartMin.Checked;
        cfg.AlwaysOnTop = chkTop.Checked;
        cfg.Language = cmbLanguage.SelectedItem.ToString() == "Bangla" ? "bn" : "en";
        cfg.AutoCap = chkAutoCap.Checked;
        cfg.AutoThreshold = (int)numThreshold.Value;
        cfg.IntervalOn = chkInterval.Checked;
        cfg.IntervalMinutes = (int)numInterval.Value;
        cfg.HotkeyOn = chkHotkey.Checked;
        cfg.HotkeyKey = cmbHotkeyKey.SelectedItem.ToString().EndsWith("R") ? "R" : "C";
        cfg.ApplyAC = chkAC.Checked;
        cfg.ApplyDC = chkDC.Checked;
        cfg.DisableTurbo = chkTurbo.Checked;
        cfg.DarkTheme = chkDark.Checked;
        cfg.FontSize = (int)numFont.Value;
        cfg.WarnPct = (int)numWarn.Value;
        cfg.DangerPct = Math.Max(cfg.WarnPct + 1, (int)numDanger.Value);
        numDanger.Value = cfg.DangerPct;
        cfg.ColorNormal = cmbColNormal.SelectedItem.ToString();
        cfg.ColorWarn = cmbColWarn.SelectedItem.ToString();
        cfg.ColorDanger = cmbColDanger.SelectedItem.ToString();
        cfg.TrayTransparency = (int)numTransparency.Value;
        cfg.TrayBorder = chkBorder.Checked;
        cfg.TrayRounded = chkRounded.Checked;
        cfg.ClickSingle = cmbClickSingle.SelectedItem.ToString();
        cfg.ClickDouble = cmbClickDouble.SelectedItem.ToString();
        cfg.ClickMiddle = cmbClickMiddle.SelectedItem.ToString();
        cfg.MemAutoThresholdOn = chkMemAuto.Checked;
        cfg.MemAutoThreshold = (int)numMemThreshold.Value;
        cfg.MemIntervalOn = chkMemInterval.Checked;
        cfg.MemIntervalMinutes = (int)numMemInterval.Value;
        cfg.CleanWorkingSets = chkCleanWs.Checked;
        cfg.CleanStandbyList = chkCleanStandby.Checked;
        cfg.CleanModifiedList = chkCleanModified.Checked;
        cfg.CleanSystemFileCache = chkCleanCache.Checked;
        cfg.MemHotkeyOn = chkMemHotkey.Checked;
        cfg.ConfirmClean = chkConfirmClean.Checked;
        cfg.LogCleans = chkLogCleans.Checked;
        cfg.LimitProcessesOn = chkLimitProcs.Checked;
        cfg.LimitProcesses = txtLimitProcs.Text.Trim();
        cfg.ExcludeProcesses = txtExcludeProcs.Text.Trim();
        cfg.TrayShow = cmbTrayShow.SelectedItem.ToString();
        lastMemInterval = DateTime.Now;
        cfg.Logging = chkLogging.Checked;
        cfg.ConfirmReduce = chkConfirm.Checked;
        cfg.Notifications = chkNotify.Checked;

        TopMost = cfg.AlwaysOnTop;
        Font = new Font("Segoe UI", cfg.FontSize);
        SetStartup(chkStartup.Checked);
        if (menuStartup != null) menuStartup.Checked = chkStartup.Checked;
        RegisterHotkeyIfOn();
        aboveCount = 0; belowCount = 0;
        lastInterval = DateTime.Now;
        cfg.Save();
        ApplyTheme();
        ApplyLanguage();
        SetCap(cfg.Cap, false, false); // AC/DC/turbo target change hole abar bosao
        Log(cfg, "Settings saved");
        Notify("CpuReduct", T("Settings saved.", "Settings save hoyeche."));
    }

    void ApplyLanguage()
    {
        tabDash.Text = T("Dashboard", "Dashboard");
        tabGeneral.Text = T("General", "General");
        tabCpu.Text = T("CPU Reduction", "CPU Komano");
        tabMem.Text = "Memory";
        tabAppear.Text = T("Appearance", "Chehara");
        tabTray.Text = T("Tray Icon", "Tray Icon");
        tabAdv.Text = T("Advanced", "Advanced");
        lblTop.Text = "Top processes (CPU / memory):  green = CPU, blue = RAM";
        btnRestore.Text = T("Restore 100%", "100% Ferot");
        btnReduce.Text = T("Reduce CPU", "CPU Kamao");
        btnApply.Text = T("Apply", "Bosao");
        UpdateLabels();
    }

    void UpdateLabels()
    {
        if (lblUsage != null) lblUsage.Text = T("CPU usage: ", "CPU usage: ") + usage + "%";
        if (lblCap != null) lblCap.Text = "Cap: " + cfg.Cap + "% (" + T("target ", "target ") + cfg.UserCap + "%)";
        if (lblRam != null) lblRam.Text = "RAM usage: " + ramPct + "%";
        if (lblStatus != null)
            lblStatus.Text = T("Auto reduction ", "Auto komano ") + (cfg.AutoCap ? "ON" : "OFF") +
                " | " + T("Threshold ", "Threshold ") + cfg.AutoThreshold + "%" +
                " | Hotkey " + (cfg.HotkeyOn ? "Ctrl+Alt+" + cfg.HotkeyKey : "OFF");
    }

    void ApplyTheme()
    {
        Color bg = cfg.DarkTheme ? Color.FromArgb(32, 32, 36) : SystemColors.Control;
        Color fg = cfg.DarkTheme ? Color.FromArgb(235, 235, 235) : SystemColors.ControlText;
        ApplyThemeTo(this, bg, fg);
        if (graph != null) graph.BackColor = Color.FromArgb(24, 24, 28);
        if (lblCap != null) lblCap.ForeColor = cfg.DarkTheme ? Color.LightGreen : Color.DarkGreen;
        if (lblRam != null) lblRam.ForeColor = cfg.DarkTheme ? Color.LightSkyBlue : Color.DarkBlue;
    }

    void ApplyThemeTo(Control c, Color bg, Color fg)
    {
        if (c == graph) return;
        c.BackColor = bg;
        c.ForeColor = fg;
        foreach (Control child in c.Controls) ApplyThemeTo(child, bg, fg);
    }

    void ShowAbout()
    {
        MessageBox.Show(
            "CpuReduct " + VERSION + "\n" +
            "Mem Reduct-style tray utility for CPU cap and memory cleaning.\n" +
            T("Caps Maximum processor state (AC/DC), auto-reduces cap by threshold/interval,\n",
              "Maximum processor state cap kore (AC/DC), threshold/interval-e auto cap komay,\n") +
            T("tray % icon, hotkey, portable ini settings.\nMade by Muse.",
              "tray % icon, hotkey, portable ini settings.\nBaniyeche Muse."),
            T("About CpuReduct", "CpuReduct somporke"), MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void BuildTray()
    {
        notify = new NotifyIcon();
        notify.Visible = true;
        // Single click ektu deri kore chalao, jate double-click-e duibar na hoy
        System.Windows.Forms.Timer clickTimer = new System.Windows.Forms.Timer();
        clickTimer.Interval = SystemInformation.DoubleClickTime + 50;
        clickTimer.Tick += delegate { clickTimer.Stop(); DoTrayAction(cfg.ClickSingle); };
        notify.MouseClick += delegate(object s, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { clickTimer.Stop(); clickTimer.Start(); }
            else if (e.Button == MouseButtons.Middle) DoTrayAction(cfg.ClickMiddle);
        };
        notify.DoubleClick += delegate { clickTimer.Stop(); DoTrayAction(cfg.ClickDouble); };

        ContextMenuStrip menu = new ContextMenuStrip();
        ToolStripMenuItem open = new ToolStripMenuItem("Open");
        open.Click += delegate { ShowWindow(0); };
        menu.Items.Add(open);

        ToolStripMenuItem reduce = new ToolStripMenuItem("Reduce CPU now");
        reduce.Click += delegate { ReduceNow(true); };
        menu.Items.Add(reduce);

        ToolStripMenuItem clean = new ToolStripMenuItem("Clean Memory now");
        clean.Click += delegate { CleanMemoryNow(true, "tray menu"); };
        menu.Items.Add(clean);

        foreach (int pct in new int[] { 50, 70, 85, 100 })
        {
            ToolStripMenuItem item = new ToolStripMenuItem("CPU cap " + pct + "%");
            item.Tag = pct;
            item.Click += delegate(object s, EventArgs e)
            {
                int p = (int)((ToolStripMenuItem)s).Tag;
                if (slider != null) slider.Value = p;
                SetCap(p, true, true);
            };
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem sett = new ToolStripMenuItem("Settings");
        sett.Click += delegate { ShowWindow(1); };
        menu.Items.Add(sett);

        menuStartup = new ToolStripMenuItem("Start with Windows");
        menuStartup.CheckOnClick = true;
        menuStartup.Checked = IsStartup();
        menuStartup.Click += delegate
        {
            SetStartup(menuStartup.Checked);
            if (chkStartup != null) chkStartup.Checked = menuStartup.Checked;
        };
        menu.Items.Add(menuStartup);

        ToolStripMenuItem about = new ToolStripMenuItem("About");
        about.Click += delegate { ShowAbout(); };
        menu.Items.Add(about);
        menu.Items.Add(new ToolStripSeparator());

        ToolStripMenuItem exit = new ToolStripMenuItem("Restore 100% and Exit");
        exit.Click += delegate
        {
            exiting = true;
            SetCap(100, false, false);
            Log(cfg, "Exit, cap restored 100%");
            notify.Visible = false;
            Application.Exit();
        };
        menu.Items.Add(exit);
        notify.ContextMenuStrip = menu;
    }

    void DoTrayAction(string action)
    {
        if (action == "Open") ShowWindow(0);
        else if (action == "Settings") ShowWindow(1);
        else if (action == "Reduce") ReduceNow(true);
        else if (action == "Clean") CleanMemoryNow(true, "tray click");
        else if (action == "Toggle")
        {
            int next = cfg.UserCap == 70 ? 100 : 70;
            if (slider != null) slider.Value = next;
            SetCap(next, true, true);
        }
        // None: kichu na
    }

    void ShowWindow(int tab)
    {
        Show();
        ShowInTaskbar = true;
        WindowState = FormWindowState.Normal;
        if (tabs != null && tab >= 0 && tab < tabs.TabPages.Count)
            tabs.SelectedIndex = tab;
        Activate();
        BringToFront();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!exiting && e.CloseReason == CloseReason.UserClosing)
        {
            e.Cancel = true;
            Hide();
            ShowInTaskbar = false;
            Notify("CpuReduct", T("Running in tray. Right-click to exit.",
                                   "Tray-te cholche. Right-click kore Exit korte paro."));
            return;
        }
        try { UnregisterHotKey(Handle, HOTKEY_ID); } catch { }
        try { UnregisterHotKey(Handle, HOTKEY_ID_CLEAN); } catch { }
        if (notify != null) notify.Visible = false;
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && (int)m.WParam == HOTKEY_ID)
            DoTrayAction("Toggle");
        else if (m.Msg == WM_HOTKEY && (int)m.WParam == HOTKEY_ID_CLEAN)
            CleanMemoryNow(true, "hotkey");
        base.WndProc(ref m);
    }

    // Manual reduction (Mem Reduct-er "Clean memory" button-er moto):
    // ek dhap cap komao, confirm option, result notification + log.
    void ReduceNow(bool manual)
    {
        if (manual && cfg.ConfirmReduce)
        {
            DialogResult r = MessageBox.Show(
                T("Reduce CPU cap from ", "CPU cap ") + cfg.Cap + "% " +
                T("to ", "theke ") + StepDownLevel(cfg.Cap) + "%" +
                T("?", "-e namabe?"),
                "CpuReduct", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }
        if (cfg.Cap <= 30)
        {
            Notify("CpuReduct", T("Already at minimum cap 30%.", "Cap already sorbonimno 30%-e ache."));
            Log(cfg, "Reduce requested, already 30%");
            return;
        }
        int before = cfg.Cap;
        int next = StepDownLevel(cfg.Cap);
        SetCap(next, false, false);
        string msg = T("CPU reduced: cap ", "CPU komano holo: cap ") + before + "% -> " + next +
                     "% (usage " + usage + "%)";
        Notify("CpuReduct", msg);
        Log(cfg, msg);
    }

    void Tick()
    {
        usage = Usage();
        ramPct = RamUsagePct();
        history.Add(usage);
        while (history.Count > 60) history.RemoveAt(0);
        historyRam.Add(ramPct);
        while (historyRam.Count > 60) historyRam.RemoveAt(0);
        if (lblMemInfo != null && Visible) lblMemInfo.Text = MemInfoText();
        UpdateLabels();
        if (graph != null) graph.Invalidate();
        UpdateTrayIcon();
        tickCount++;
        if (tickCount % 2 == 0) RefreshProcesses();

        AutoReductionTick();

        if (cfg.IntervalOn && (DateTime.Now - lastInterval).TotalMinutes >= cfg.IntervalMinutes)
        {
            lastInterval = DateTime.Now;
            ReduceNow(false);
            Log(cfg, "Interval reduction tick");
        }

        // Memory auto-clean: threshold (5-minute cooldown) and/or interval.
        if (cfg.MemAutoThresholdOn && ramPct >= cfg.MemAutoThreshold &&
            (DateTime.Now - lastClean).TotalMinutes >= 5)
            CleanMemoryNow(false, "auto threshold " + ramPct + "%");
        if (cfg.MemIntervalOn &&
            (DateTime.Now - lastMemInterval).TotalMinutes >= cfg.MemIntervalMinutes)
        {
            lastMemInterval = DateTime.Now;
            CleanMemoryNow(false, "auto interval");
        }
        if (tickCount % 5 == 0) ApplyProcessLimits();
    }

    void RefreshProcesses()
    {
        if (procList == null || !Visible) return;
        try
        {
            DateTime now = DateTime.Now;
            double elapsed = procCpuPrevTime == DateTime.MinValue
                ? 0 : (now - procCpuPrevTime).TotalSeconds;
            int cores = Math.Max(1, Environment.ProcessorCount);
            // rows: name, cpu%, memory bytes
            List<object[]> rows = new List<object[]>();
            Dictionary<int, double> cur = new Dictionary<int, double>();
            foreach (Process pr in Process.GetProcesses())
            {
                try
                {
                    if (pr.ProcessName == "Idle") continue;
                    double cpuSec = pr.TotalProcessorTime.TotalSeconds;
                    cur[pr.Id] = cpuSec;
                    double pct = 0;
                    double prev;
                    if (elapsed > 0.2 && procCpuPrev.TryGetValue(pr.Id, out prev))
                    {
                        pct = (cpuSec - prev) / (elapsed * cores) * 100.0;
                        if (pct < 0) pct = 0;
                        if (pct > 100) pct = 100;
                    }
                    rows.Add(new object[] { pr.ProcessName, pct, pr.WorkingSet64 });
                }
                catch { }
                finally { pr.Dispose(); }
            }
            procCpuPrev = cur;
            procCpuPrevTime = now;
            rows.Sort(delegate(object[] a, object[] b)
            {
                int c = ((double)b[1]).CompareTo((double)a[1]);
                if (c != 0) return c;
                return ((long)b[2]).CompareTo((long)a[2]);
            });
            procList.BeginUpdate();
            procList.Items.Clear();
            int count = Math.Min(10, rows.Count);
            for (int i = 0; i < count; i++)
            {
                ListViewItem it = new ListViewItem((string)rows[i][0]);
                it.SubItems.Add(((double)rows[i][1]).ToString("0.0"));
                it.SubItems.Add(((long)rows[i][2] / (1024 * 1024)).ToString());
                procList.Items.Add(it);
            }
            procList.EndUpdate();
        }
        catch { }
    }

    void PaintGraph(object sender, PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        int w = graph.ClientSize.Width;
        int h = graph.ClientSize.Height;
        using (Pen grid = new Pen(Color.FromArgb(55, 55, 65)))
            for (int i = 1; i < 4; i++) g.DrawLine(grid, 0, h * i / 4, w, h * i / 4);
        // threshold line
        int ty = h - 2 - (int)(cfg.AutoThreshold / 100.0 * (h - 6));
        using (Pen tp = new Pen(Color.FromArgb(200, 90, 90), 1))
            g.DrawLine(tp, 0, ty, w, ty);
        if (history.Count < 2) return;
        Point[] pts = new Point[history.Count];
        for (int i = 0; i < history.Count; i++)
        {
            int px = (int)((double)i / 59.0 * (w - 4)) + 2;
            int py = h - 2 - (int)(history[i] / 100.0 * (h - 6));
            pts[i] = new Point(px, py);
        }
        using (Pen pen = new Pen(TrayColor(), 2)) g.DrawLines(pen, pts);
        if (historyRam.Count >= 2)
        {
            Point[] rpts = new Point[historyRam.Count];
            for (int i = 0; i < historyRam.Count; i++)
            {
                int px = (int)((double)i / 59.0 * (w - 4)) + 2;
                int py = h - 2 - (int)(historyRam[i] / 100.0 * (h - 6));
                rpts[i] = new Point(px, py);
            }
            using (Pen pen = new Pen(Color.FromArgb(70, 150, 255), 2)) g.DrawLines(pen, rpts);
        }
    }


    // ---------- Memory (Mem Reduct-style) ----------
    static MEMORYSTATUSEX MemStatus()
    {
        MEMORYSTATUSEX m = new MEMORYSTATUSEX();
        try { if (GlobalMemoryStatusEx(m)) return m; } catch { }
        return null;
    }

    static int RamUsagePct()
    {
        MEMORYSTATUSEX m = MemStatus();
        return m == null ? 0 : (int)m.dwMemoryLoad;
    }

    static string Gb(ulong bytes)
    {
        return (bytes / 1073741824.0).ToString("0.0") + " GB";
    }

    string MemInfoText()
    {
        MEMORYSTATUSEX m = MemStatus();
        if (m == null) return "";
        ulong usedPhys = m.ullTotalPhys - m.ullAvailPhys;
        ulong usedPage = m.ullTotalPageFile - m.ullAvailPageFile;
        return "Physical: " + Gb(usedPhys) + " / " + Gb(m.ullTotalPhys) +
               "\nFree: " + Gb(m.ullAvailPhys) +
               "\nVirtual: " + Gb(usedPage) + " / " + Gb(m.ullTotalPageFile);
    }

    static HashSet<string> ParseNames(string text)
    {
        HashSet<string> set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (text == null) return set;
        foreach (string part in text.Split(new char[] { ',', ';' }))
        {
            string n = part.Trim();
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                n = n.Substring(0, n.Length - 4);
            if (n.Length > 0) set.Add(n);
        }
        return set;
    }

    static bool EnablePrivilege(string name)
    {
        IntPtr token;
        if (!OpenProcessToken(GetCurrentProcess(), 0x0020 | 0x0008, out token))
            return false; // TOKEN_ADJUST_PRIVILEGES | TOKEN_QUERY
        try
        {
            long luid;
            if (!LookupPrivilegeValue(null, name, out luid)) return false;
            TOKEN_PRIVILEGES tp;
            tp.Count = 1;
            tp.Luid = luid;
            tp.Attributes = 0x00000002; // SE_PRIVILEGE_ENABLED
            return AdjustTokenPrivileges(token, false, ref tp, 0, IntPtr.Zero, IntPtr.Zero)
                   && Marshal.GetLastWin32Error() == 0;
        }
        catch { return false; }
        finally { CloseHandle(token); }
    }

    void CleanMemoryNow(bool manual, string reason)
    {
        if (cleaning) return;
        if (manual && cfg.ConfirmClean)
        {
            DialogResult r = MessageBox.Show("Clean memory now?", "CpuReduct",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (r != DialogResult.Yes) return;
        }
        cleaning = true;
        lastClean = DateTime.Now;
        Thread t = new Thread(delegate()
        {
            string result;
            try { result = DoClean(reason); }
            catch (Exception ex) { result = "Memory clean failed: " + ex.Message; }
            try
            {
                BeginInvoke(new MethodInvoker(delegate()
                {
                    cleaning = false;
                    ramPct = RamUsagePct();
                    UpdateLabels();
                    UpdateTrayIcon();
                    if (lblMemInfo != null) lblMemInfo.Text = MemInfoText();
                    if (lblStatus != null) lblStatus.Text = result;
                    Notify("CpuReduct", result);
                }));
            }
            catch { cleaning = false; }
        });
        t.IsBackground = true;
        t.Start();
    }

    string DoClean(string reason)
    {
        MEMORYSTATUSEX before = MemStatus();
        ulong availBefore = before == null ? 0 : before.ullAvailPhys;
        List<string> notes = new List<string>();
        HashSet<string> excluded = ParseNames(cfg.ExcludeProcesses);
        int selfId = Process.GetCurrentProcess().Id;

        if (cfg.CleanWorkingSets)
        {
            int trimmed = 0, skipped = 0;
            foreach (Process pr in Process.GetProcesses())
            {
                try
                {
                    if (pr.Id == selfId || pr.Id <= 4 ||
                        pr.ProcessName == "Idle" || pr.ProcessName == "System" ||
                        excluded.Contains(pr.ProcessName))
                    { skipped++; continue; }
                    if (EmptyWorkingSet(pr.Handle)) trimmed++; else skipped++;
                }
                catch { skipped++; }
                finally { pr.Dispose(); }
            }
            notes.Add("working sets trimmed: " + trimmed + " (skipped " + skipped + ")");
        }
        if (cfg.CleanSystemFileCache)
        {
            EnablePrivilege("SeIncreaseQuotaPrivilege");
            bool ok = false;
            try { ok = SetSystemFileCacheSize(new IntPtr(-1), new IntPtr(-1), 0); }
            catch { }
            notes.Add("system file cache: " + (ok ? "cleaned" : "not cleaned (needs administrator)"));
        }
        // NtSetSystemInformation class 80 = SystemMemoryListInformation;
        // command 3 = flush modified list, 4 = purge standby list.
        if (cfg.CleanModifiedList || cfg.CleanStandbyList)
            EnablePrivilege("SeProfileSingleProcessPrivilege");
        if (cfg.CleanModifiedList)
        {
            int cmd = 3;
            int st = -1;
            try { st = NtSetSystemInformation(80, ref cmd, sizeof(int)); } catch { }
            notes.Add("modified page list: " + (st == 0 ? "flushed" : "not flushed (needs administrator)"));
        }
        if (cfg.CleanStandbyList)
        {
            int cmd = 4;
            int st = -1;
            try { st = NtSetSystemInformation(80, ref cmd, sizeof(int)); } catch { }
            notes.Add("standby list: " + (st == 0 ? "purged" : "not purged (needs administrator)"));
        }

        Thread.Sleep(400);
        MEMORYSTATUSEX after = MemStatus();
        ulong availAfter = after == null ? 0 : after.ullAvailPhys;
        long freedMb = ((long)availAfter - (long)availBefore) / (1024 * 1024);
        int pctAfter = after == null ? 0 : (int)after.dwMemoryLoad;
        string msg = "Memory cleaned (" + reason + "): " +
            (freedMb > 0 ? freedMb + " MB freed, " : "no net change, ") +
            "RAM now " + pctAfter + "% (" +
            (after == null ? "?" : Gb(after.ullAvailPhys)) + " free).";
        string detail = msg + " [" + string.Join("; ", notes.ToArray()) + "]";
        if (cfg.LogCleans) LogClean(detail);
        return msg;
    }

    void LogClean(string msg)
    {
        // Clean log is separate from the general Logging switch.
        try
        {
            File.AppendAllText(Settings.LogPath,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n");
        }
        catch { }
    }

    // Per-process limit: listed processes run at Below Normal priority.
    // Excluded and system processes are never touched; turning it off
    // restores Normal priority for processes we limited.
    void ApplyProcessLimits()
    {
        try
        {
            HashSet<string> limit = ParseNames(cfg.LimitProcesses);
            HashSet<string> excluded = ParseNames(cfg.ExcludeProcesses);
            int selfId = Process.GetCurrentProcess().Id;
            foreach (Process pr in Process.GetProcesses())
            {
                try
                {
                    bool want = cfg.LimitProcessesOn && limit.Contains(pr.ProcessName) &&
                                !excluded.Contains(pr.ProcessName) &&
                                pr.Id != selfId && pr.Id > 4;
                    if (want)
                    {
                        if (pr.PriorityClass != ProcessPriorityClass.BelowNormal &&
                            pr.PriorityClass != ProcessPriorityClass.Idle)
                        {
                            pr.PriorityClass = ProcessPriorityClass.BelowNormal;
                            limitedPids.Add(pr.Id);
                        }
                    }
                    else if (limitedPids.Contains(pr.Id))
                    {
                        pr.PriorityClass = ProcessPriorityClass.Normal;
                        limitedPids.Remove(pr.Id);
                    }
                }
                catch { }
                finally { pr.Dispose(); }
            }
        }
        catch { }
    }

    void AutoReductionTick()
    {
        if (!cfg.AutoCap || DateTime.Now < autoPauseUntil)
        {
            aboveCount = 0; belowCount = 0;
            return;
        }
        if (usage > cfg.AutoThreshold)
        {
            aboveCount++; belowCount = 0;
            if (aboveCount >= 3 && cfg.Cap > cfg.UserCap &&
                (DateTime.Now - lastStepDown).TotalSeconds >= 5)
            {
                int next = StepDownLevel(cfg.Cap);
                lastStepDown = DateTime.Now;
                aboveCount = 0;
                SetCap(next, false, false);
                string msg = "CPU " + usage + "% > " + cfg.AutoThreshold +
                    "% - auto cap " + next + "%.";
                Notify("CpuReduct", msg);
                Log(cfg, msg);
            }
        }
        else if (usage < cfg.AutoThreshold - 20)
        {
            belowCount++; aboveCount = 0;
            if (belowCount >= 30 && cfg.Cap < cfg.UserCap)
            {
                int next = StepUpLevel(cfg.Cap, cfg.UserCap);
                belowCount = 0;
                SetCap(next, false, false);
                string msg = "CPU " + usage + "% - cap " + next +
                    "% restored (target " + cfg.UserCap + "%).";
                Notify("CpuReduct", msg);
                Log(cfg, msg);
            }
        }
        else { aboveCount = 0; belowCount = 0; }
    }

    static int StepDownLevel(int current)
    {
        int[] levels = new int[] { 100, 85, 70, 50, 30 };
        for (int i = 0; i < levels.Length; i++)
            if (levels[i] < current) return levels[i];
        return 30;
    }

    static int StepUpLevel(int current, int userCap)
    {
        int[] levels = new int[] { 30, 50, 70, 85, 100 };
        for (int i = 0; i < levels.Length; i++)
            if (levels[i] > current)
                return levels[i] < userCap ? levels[i] : userCap;
        return userCap;
    }

    void SetCap(int pct, bool announce, bool manual)
    {
        if (manual)
        {
            cfg.UserCap = pct;
            autoPauseUntil = DateTime.Now.AddSeconds(60);
            aboveCount = 0; belowCount = 0;
        }
        cfg.Cap = pct;
        ApplyPowerCfg(cfg, pct);
        lastApply = DateTime.Now;
        cfg.Save();
        UpdateLabels();
        UpdateTrayIcon();
        Log(cfg, "Cap set " + pct + "%" + (manual ? " (manual, target)" : ""));
        if (announce) Notify("CpuReduct", "CPU cap " + pct + "% " +
            T("set", "bosano hoyeche") + TargetText() + ".");
    }

    string TargetText()
    {
        if (cfg.ApplyAC && cfg.ApplyDC) return T(" (battery + plugged in)", " (battery + charger)");
        if (cfg.ApplyAC) return T(" (plugged in only)", " (shudhu charger-e)");
        if (cfg.ApplyDC) return T(" (battery only)", " (shudhu battery-te)");
        return T(" (no target selected!)", " (kono target select kora nai!)");
    }

    static int EffectivePct(Settings cfg, int pct)
    {
        // Disable turbo: 100% cap-eo 99% bosao, boost bondho thake onek CPU-te
        if (cfg.DisableTurbo && pct >= 100) return 99;
        return pct;
    }

    static void ApplyPowerCfg(Settings cfg, int pct)
    {
        int eff = EffectivePct(cfg, pct);
        if (cfg.ApplyAC)
            Run("powercfg", "/setacvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX " + eff);
        if (cfg.ApplyDC)
            Run("powercfg", "/setdcvalueindex SCHEME_CURRENT SUB_PROCESSOR PROCTHROTTLEMAX " + eff);
        Run("powercfg", "/setactive SCHEME_CURRENT");
    }

    static void Run(string file, string args)
    {
        try
        {
            ProcessStartInfo psi = new ProcessStartInfo(file, args);
            psi.CreateNoWindow = true;
            psi.UseShellExecute = false;
            Process p = Process.Start(psi);
            if (p != null) { p.WaitForExit(); p.Dispose(); }
        }
        catch { }
    }

    static void Log(Settings cfg, string msg)
    {
        if (!cfg.Logging) return;
        try
        {
            File.AppendAllText(Settings.LogPath,
                DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + "\r\n");
        }
        catch { }
    }

    void Notify(string title, string text)
    {
        if (!cfg.Notifications || notify == null) return;
        try { notify.ShowBalloonTip(2500, title, text, ToolTipIcon.Info); } catch { }
    }

    static Color NamedColor(string name)
    {
        if (name == "Orange") return Color.FromArgb(240, 150, 30);
        if (name == "Red") return Color.FromArgb(220, 50, 50);
        if (name == "Blue") return Color.FromArgb(40, 110, 220);
        if (name == "Purple") return Color.FromArgb(140, 70, 200);
        if (name == "Gray") return Color.FromArgb(120, 120, 120);
        return Color.FromArgb(40, 170, 80); // Green
    }

    Color TrayColor()
    {
        if (usage >= cfg.DangerPct) return NamedColor(cfg.ColorDanger);
        if (usage >= cfg.WarnPct) return NamedColor(cfg.ColorWarn);
        return NamedColor(cfg.ColorNormal);
    }

    void UpdateTrayIcon()
    {
        if (notify == null) return;
        Color baseCol = TrayColor();
        int alpha = (int)(255 * cfg.TrayTransparency / 100.0);
        Color bg = Color.FromArgb(alpha, baseCol.R, baseCol.G, baseCol.B);
        using (Bitmap bmp = new Bitmap(32, 32))
        using (Graphics g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (SolidBrush brush = new SolidBrush(bg))
            {
                if (cfg.TrayRounded) g.FillEllipse(brush, 0, 0, 31, 31);
                else g.FillRectangle(brush, 0, 0, 32, 32);
            }
            if (cfg.TrayBorder)
            {
                using (Pen pen = new Pen(Color.White, 2))
                {
                    if (cfg.TrayRounded) g.DrawEllipse(pen, 1, 1, 29, 29);
                    else g.DrawRectangle(pen, 1, 1, 29, 29);
                }
            }
            using (Font font = new Font("Segoe UI", 11, FontStyle.Bold))
            {
                int shown = cfg.TrayShow == "RAM" ? ramPct
                    : cfg.TrayShow == "Max" ? Math.Max(usage, ramPct) : usage;
                string text = shown.ToString();
                SizeF size = g.MeasureString(text, font);
                g.DrawString(text, font, Brushes.White, (32 - size.Width) / 2, (32 - size.Height) / 2);
            }
            IntPtr h = bmp.GetHicon();
            Icon old = notify.Icon;
            notify.Icon = Icon.FromHandle(h);
            if (old != null) { DestroyIcon(old.Handle); old.Dispose(); }
        }
        string tip = "CpuReduct - CPU " + usage + "% | RAM " + ramPct + "% | Cap " + cfg.Cap + "%";
        if (tip.Length > 63) tip = tip.Substring(0, 63);
        notify.Text = tip;
    }

    // CPU %: "% Processor Time" (busy time), NOT "% Processor Utility" -
    // Utility is frequency-adjusted, so with cap 70% Task Manager showed
    // 100% while Utility read ~30%. Raw sample, no smoothing, 1s tick.
    static PerformanceCounter cpuCounter = null;
    static int lastUsage = 0;

    static int Usage()
    {
        try
        {
            if (cpuCounter == null)
            {
                try { cpuCounter = new PerformanceCounter("Processor Information", "% Processor Time", "_Total"); }
                catch { cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total"); }
                cpuCounter.NextValue();
                return lastUsage;
            }
            double v = cpuCounter.NextValue();
            int r = (int)Math.Round(v);
            if (r < 0) r = 0;
            if (r > 100) r = 100;
            lastUsage = r;
            return r;
        }
        catch { return lastUsage; }
    }

    static string CpuInfo()
    {
        try
        {
            using (ManagementObjectSearcher s = new ManagementObjectSearcher(
                "SELECT Name, NumberOfCores, NumberOfLogicalProcessors FROM Win32_Processor"))
            {
                foreach (ManagementObject o in s.Get())
                {
                    string name = o["Name"] != null ? o["Name"].ToString().Trim() : "CPU";
                    string cores = o["NumberOfCores"] != null ? o["NumberOfCores"].ToString() : "?";
                    string threads = o["NumberOfLogicalProcessors"] != null ? o["NumberOfLogicalProcessors"].ToString() : "?";
                    o.Dispose();
                    return name + "\nCores: " + cores + "  Threads: " + threads;
                }
            }
        }
        catch { }
        return "CPU info not available";
    }

    static bool IsStartup()
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
                return key != null && key.GetValue("CpuReduct") != null;
        }
        catch { return false; }
    }

    static void SetStartup(bool on)
    {
        try
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"))
            {
                if (key == null) return;
                if (on) key.SetValue("CpuReduct", "\"" + Application.ExecutablePath + "\"");
                else key.DeleteValue("CpuReduct", false);
            }
        }
        catch { }
    }
}
