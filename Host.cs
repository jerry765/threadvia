using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;
[assembly: AssemblyTitle("Threadvia")]
[assembly: AssemblyProduct("Threadvia")]
[assembly: AssemblyVersion("1.2.1.0")]

static class UiLanguage
{
    // Windows display language can differ from the user's regional format.
    internal static readonly string SystemLanguage =
        CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "zh" ? "zh" : "en";
    internal static string Mode { get; private set; }
    static string setting;

    internal static string Text(string zh, string en)
    {
        return (Mode == "zh" || (Mode != "en" && SystemLanguage == "zh")) ? zh : en;
    }

    internal static void Load(string root)
    {
        Mode = "auto";
        setting = Path.Combine(root, "language.txt");
        if (!File.Exists(setting)) return;
        string saved = File.ReadAllText(setting).Trim();
        if (saved == "zh" || saved == "en") Mode = saved;
    }

    internal static void Save(string mode)
    {
        Mode = mode == "zh" || mode == "en" ? mode : "auto";
        File.WriteAllText(setting, Mode);
    }
}

static class ThreadviaHost
{
    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);

    internal static byte[] Resource(string name)
    {
        using (Stream data = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        using (var buffer = new MemoryStream())
        {
            data.CopyTo(buffer);
            return buffer.ToArray();
        }
    }

    static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        if (name == "Microsoft.Web.WebView2.Core" || name == "Microsoft.Web.WebView2.WinForms")
            return Assembly.Load(Resource(name + ".dll"));
        return null;
    }

    [STAThread]
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        bool hidden = Array.IndexOf(args, "--test") >= 0;
        bool debug = hidden || Array.IndexOf(args, "--debug") >= 0;
        SetProcessDpiAwarenessContext(new IntPtr(-4));
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        bool first;
        using (var wake = new EventWaitHandle(false, EventResetMode.AutoReset,
            @"Local\Threadvia.Instance" + (debug ? ".test" : ""), out first))
        {
            if (!first)
            {
                AllowSetForegroundWindow(-1);
                wake.Set();
                return;
            }
            try { Run(wake, debug, hidden); }
            catch (Exception ex) { Fail(ex, hidden); }
        }
    }

    // Keep WebView2 references outside Main, so the embedded DLL resolver runs before JIT binding.
    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    static void Run(EventWaitHandle wake, bool debug, bool hidden)
    {
        string root = debug ? Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-profile")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Threadvia");
        // Keep existing pins and custom titles on upgrade. WebView storage is bound to the origin.
        if (!debug && !Directory.Exists(root))
        {
            string previous = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MokeOrbit");
            if (Directory.Exists(Path.Combine(previous, "WebView"))) root = previous;
        }
        UiLanguage.Load(root);
        string native = Path.Combine(root, "runtime", "1.0.4258.31");
        Directory.CreateDirectory(native);
        foreach (string file in new[]{"WebView2Loader.dll", "LICENSE.txt", "NOTICE.txt"})
        {
            string dest = Path.Combine(native, file);
            if (!File.Exists(dest)) File.WriteAllBytes(dest, Resource(file));
        }
        CoreWebView2Environment.SetLoaderDllFolderPath(native);
        using (var form = new ThreadviaWindow(root, debug, hidden, wake))
            Application.Run(form);
    }

    internal static void Fail(Exception e, bool hidden)
    {
        if (hidden)
            File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "test-error.txt"), e.ToString());
        else
            MessageBox.Show(UiLanguage.Text("启动失败。请检查 Microsoft Edge WebView2 运行环境。",
                "Threadvia couldn't start. Check that the Microsoft Edge WebView2 Runtime is installed.") +
                "\r\n\r\n" + e.GetBaseException().Message,
                "Threadvia", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}

sealed class ThreadviaWindow : Form
{
    const string Home = "https://orbit.local/index.html";
    const int WakeKey = 0x4141;
    const int WM_HOTKEY = 0x312, WM_NCCALCSIZE = 0x83, WM_NCHITTEST = 0x84,
              WM_NCLBUTTONDOWN = 0xA1, WM_GETMINMAXINFO = 0x24;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mod, uint key);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] static extern bool PostMessage(IntPtr hWnd, int msg, IntPtr wp, IntPtr lp);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hWnd, int attr, ref int value, int size);
    [StructLayout(LayoutKind.Sequential)]
    struct MinMax { public Point reserved, maxSize, maxPosition, minTrack, maxTrack; }

    readonly bool debug, hidden;
    readonly string root;
    readonly WebView2 web;
    readonly EventWaitHandle wake;
    readonly SemaphoreSlim queue = new SemaphoreSlim(1);
    readonly JavaScriptSerializer codec = new JavaScriptSerializer { MaxJsonLength = int.MaxValue };
    NotifyIcon tray;
    string languageScript;
    RegisteredWaitHandle signal;
    bool exiting, registered;
    int grip;
    FormWindowState lastState = FormWindowState.Normal;

    internal ThreadviaWindow(string root, bool debug, bool hidden, EventWaitHandle wake)
    {
        this.root = root;
        this.debug = debug;
        this.hidden = hidden;
        this.wake = wake;
        Text = "Threadvia";
        FormBorderStyle = FormBorderStyle.None;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Color.FromArgb(14, 18, 29);
        StartPosition = FormStartPosition.Manual;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        var work = Screen.PrimaryScreen.WorkingArea;
        float scale;
        using (var g = Graphics.FromHwnd(IntPtr.Zero)) scale = g.DpiX / 96f;
        grip = (int)Math.Ceiling(scale * 4);
        Padding = new Padding(grip);
        MinimumSize = new Size(Math.Min(work.Width, (int)(850 * scale)), Math.Min(work.Height, (int)(540 * scale)));
        int w = Math.Min((int)(1320 * scale), (int)(work.Width * .955));
        int h = Math.Min((int)(850 * scale), (int)(work.Height * .94));
        Bounds = new Rectangle(hidden ? -20000 : work.Left + (work.Width-w)/2,
            hidden ? -20000 : work.Top + (work.Height-h)/2, w, h);
        ShowInTaskbar = !hidden;
        web = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = BackColor };
        Controls.Add(web);
    }

    protected override bool ShowWithoutActivation { get { return hidden; } }
    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // Resizable native frame with standard window actions, content extends into the caption.
            cp.Style |= 0x000F0000;
            return cp;
        }
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == WakeKey) { BringBack(); return; }
        if (m.Msg == WM_NCCALCSIZE) { m.Result = IntPtr.Zero; return; }
        if (m.Msg == WM_NCHITTEST && WindowState == FormWindowState.Normal)
        {
            long bits = m.LParam.ToInt64();
            var p = PointToClient(new Point((short)bits, (short)(bits>>16)));
            bool l = p.X < grip, r = p.X >= ClientSize.Width - grip;
            bool t = p.Y < grip, b = p.Y >= ClientSize.Height - grip;
            int hit = t ? (l ? 13 : r ? 14 : 12) : b ? (l ? 16 : r ? 17 : 15) : l ? 10 : r ? 11 : 1;
            m.Result = new IntPtr(hit);
            return;
        }
        base.WndProc(ref m);
        if (m.Msg == WM_GETMINMAXINFO)
        {
            var mi = (MinMax)Marshal.PtrToStructure(m.LParam, typeof(MinMax));
            var sc = Screen.FromHandle(m.HWnd);
            var area = sc.WorkingArea;
            mi.maxPosition = new Point(area.Left-sc.Bounds.Left, area.Top-sc.Bounds.Top);
            mi.maxSize = new Point(area.Width, area.Height);
            Marshal.StructureToPtr(mi, m.LParam, false);
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState != FormWindowState.Minimized)
        {
            lastState = WindowState;
            Padding = new Padding(WindowState == FormWindowState.Maximized ? 0 : grip);
        }
    }

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            int dark = 1, rounded = 2;
            DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            DwmSetWindowAttribute(Handle, 33, ref rounded, 4);
            if (!debug)
            {
                registered = RegisterHotKey(Handle, WakeKey, 0x4003, (uint)Keys.J);
                var menu = new ContextMenuStrip();
                menu.Items.Add("", null, delegate { BringBack(); });
                menu.Items.Add("", null, delegate { ExitApp(); });
                tray = new NotifyIcon { Icon = Icon, Visible = true, ContextMenuStrip = menu,
                    Text = registered ? "Threadvia · Ctrl + Alt + J" : "Threadvia" };
                UpdateTrayLabels();
                tray.MouseClick += delegate(object s, MouseEventArgs args) { if (args.Button == MouseButtons.Left) BringBack(); };
            }
            signal = ThreadPool.RegisterWaitForSingleObject(wake, delegate {
                if (IsHandleCreated && !exiting) BeginInvoke(new Action(BringBack));
            }, null, -1, false);
            var opts = new CoreWebView2EnvironmentOptions(debug ?
                "--remote-debugging-address=127.0.0.1 --remote-debugging-port=19347" : "");
            var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(root,"WebView"), opts);
            if (exiting) return;
            await web.EnsureCoreWebView2Async(env);
            if (exiting) return;
            var core = web.CoreWebView2;
            core.Settings.AreDevToolsEnabled = debug;
            core.Settings.AreDefaultContextMenusEnabled = debug;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsSwipeNavigationEnabled = false;
            core.Settings.IsNonClientRegionSupportEnabled = true;
            core.Settings.IsBuiltInErrorPageEnabled = false;
            core.NewWindowRequested += delegate(object s, CoreWebView2NewWindowRequestedEventArgs a) { a.Handled = true; };
            core.NavigationStarting += delegate(object s, CoreWebView2NavigationStartingEventArgs a) {
                if (a.Uri.Split('#')[0] != Home) a.Cancel = true;
            };
            core.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All);
            core.WebResourceRequested += delegate(object s, CoreWebView2WebResourceRequestedEventArgs a) {
                if (a.Request.Uri == Home)
                    a.Response = env.CreateWebResourceResponse(new MemoryStream(ThreadviaHost.Resource("index.html")),
                        200, "OK", "Content-Type: text/html; charset=utf-8\r\nCache-Control: no-store");
                else a.Response = env.CreateWebResourceResponse(null,404,"Not Found","");
            };
            core.WebMessageReceived += Receive;
            string license = System.Text.Encoding.UTF8.GetString(ThreadviaHost.Resource("Threadvia.LICENSE"));
            await core.AddScriptToExecuteOnDocumentCreatedAsync("window.threadviaLicense = " + codec.Serialize(license) + ";");
            await SetDocumentLanguage(core);
            if (!exiting) core.Navigate(Home);
        }
        catch (Exception ex) { if (!exiting) { ThreadviaHost.Fail(ex, hidden); ExitApp(); } }
    }

    void UpdateTrayLabels()
    {
        if (tray == null) return;
        var items = tray.ContextMenuStrip.Items;
        items[0].Text = UiLanguage.Text("显示 Threadvia", "Show Threadvia");
        items[1].Text = UiLanguage.Text("退出", "Quit");
    }

    async Task SetDocumentLanguage(CoreWebView2 core)
    {
        var config = new { mode = UiLanguage.Mode, system = UiLanguage.SystemLanguage };
        string script = await core.AddScriptToExecuteOnDocumentCreatedAsync(
            "window.threadviaLanguage = " + codec.Serialize(config) + ";");
        if (languageScript != null) core.RemoveScriptToExecuteOnDocumentCreated(languageScript);
        languageScript = script;
    }

    void Send(string json)
    {
        if (!exiting && web.CoreWebView2 != null && !String.IsNullOrEmpty(json)) web.CoreWebView2.PostWebMessageAsJson(json);
    }
    async void Receive(object sender, CoreWebView2WebMessageReceivedEventArgs a)
    {
        string op = "";
        try
        {
            string raw = a.WebMessageAsJson;
            var msg = codec.Deserialize<Dictionary<string, object>>(raw);
            op = (string)msg["op"];
            if (op == "language")
            {
                try { UiLanguage.Save((string)msg["mode"]); }
                finally { UpdateTrayLabels(); }
                await SetDocumentLanguage(web.CoreWebView2);
                return;
            }
            if (op == "window")
            {
                switch ((string)msg["action"])
                {
                    case "min": WindowState = FormWindowState.Minimized; break;
                    case "max":
                        WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized;
                        break;
                    case "hide": Hide(); break;
                    case "exit": BeginInvoke(new Action(ExitApp)); break;
                    case "drag":
                        if ((Control.MouseButtons & MouseButtons.Left) != 0)
                        {
                            Point pos = Cursor.Position;
                            ReleaseCapture();
                            PostMessage(Handle, WM_NCLBUTTONDOWN, new IntPtr(2), new IntPtr((pos.Y << 16) | (pos.X & 65535)));
                        }
                        break;
                }
                return;
            }
            if (op == "copy")
            {
                Clipboard.SetDataObject((string)msg["text"], true, 5, 40);
                Send("{\"event\":\"copied\",\"ok\":true}");
                return;
            }
            if (op == "bundle")
            {
                using (var picker = new SaveFileDialog {
                    Title = UiLanguage.Text("收集箱 · 另存为新压缩包", "Save as a new ZIP file"),
                    Filter = UiLanguage.Text("ZIP 压缩包|*.zip", "ZIP archive|*.zip"),
                    DefaultExt = "zip", FileName = "Threadvia-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".zip",
                    OverwritePrompt = false })
                {
                    if (picker.ShowDialog(this) != DialogResult.OK) { Send("{\"event\":\"cancel\"}"); return; }
                    msg["output"] = picker.FileName;
                    raw = codec.Serialize(msg);
                }
            }
            if (op == "ready") Send(codec.Serialize(new { @event = "hotkey", ok = registered }));
            await queue.WaitAsync();
            try { Send(await Task.Run(() => ThreadviaData.Handle(raw))); }
            finally { queue.Release(); }
        }
        catch (Exception ex)
        {
            string note = op == "language" ? UiLanguage.Text("无法保存语言设置。", "Couldn't save the language setting.")
                : op == "copy" ? UiLanguage.Text("复制失败，请重试。", "Couldn't copy to the clipboard. Try again.")
                : ex.GetBaseException().Message;
            Send(codec.Serialize(new { @event = "error", op = op, note = note }));
        }
    }

    void BringBack()
    {
        if (exiting) return;
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = lastState;
        if (!hidden) { SetForegroundWindow(Handle); Activate(); web.Focus(); }
        Send("{\"event\":\"wake\"}");
    }
    void ExitApp() { exiting = true; Close(); }
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!debug && !exiting && e.CloseReason == CloseReason.UserClosing)
        { e.Cancel = true; Hide(); return; }
        exiting = true;
        if (signal != null) signal.Unregister(null);
        if (registered) UnregisterHotKey(Handle,WakeKey);
        if (tray != null) { tray.Visible = false; tray.Dispose(); }
        base.OnFormClosing(e);
    }
}
