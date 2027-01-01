using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Threading;

class Win { public IntPtr H; public uint Pid; public string Path, Id, Title; public App App; public DateTime Born = DateTime.UtcNow; public bool Flash; }

/// 열린 창 목록과, 창이 어느 앱 것인지
static class Wins
{
    public static List<Win> All = new List<Win>(); public static List<App> Apps = new List<App>(); public static event Action Changed; public static IntPtr Front; public static bool Loaded; static Dispatcher ui; static DispatcherTimer soon; static readonly List<IntPtr> hooks = new List<IntPtr>(); static N.EventProc keep; static readonly uint me = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
    static readonly Dictionary<string, App> loose = new Dictionary<string, App>(StringComparer.OrdinalIgnoreCase); static int listing; static DateTime listed;

    public static void Start(Dispatcher d)
    {
        ui = d; soon = new DispatcherTimer(DispatcherPriority.Background, d) { Interval = TimeSpan.FromMilliseconds(70) }; soon.Tick += (s, e) => { soon.Stop(); Scan(); };
        keep = (k, ev, h, obj, child, th, tm) => { if (obj == 0 && child == 0 && h != IntPtr.Zero) { if (ev == 0x8002 && Taskbar.Hidden) Taskbar.Keep(); Later(); } };
        foreach (var r in new[] { new uint[] { 3, 3 }, new uint[] { 0x16, 0x17 }, new uint[] { 0x8001, 0x8003 }, new uint[] { 0x800C, 0x800C }, new uint[] { 0x8017, 0x8018 } }) hooks.Add(N.SetWinEventHook(r[0], r[1], IntPtr.Zero, keep, 0, 0, 2)); Scan(); Reload();
    }
    public static void Stop() { foreach (var h in hooks) N.UnhookWinEvent(h); hooks.Clear(); }
    public static void Later() { if (!soon.IsEnabled) soon.Start(); }

    /// 시작 메뉴의 앱 목록을 읽는다 (뒤에서)
    public static void Reload()
    {
        if (Interlocked.Exchange(ref listing, 1) == 1) return; listed = DateTime.UtcNow;
        var t = new Thread(() => { List<App> l = null; try { l = Shell.List(); } catch (Exception e) { Log.Add(e); } ui.BeginInvoke(new Action(() => { listing = 0; if (l == null) return; Loaded = true; foreach (var a in l) { var o = Apps.FirstOrDefault(x => x.Id == a.Id); if (o != null) { o.Pidl = a.Pidl; o.Target = a.Target; o.Name = a.Name; } } Apps = l.Select(a => Apps.FirstOrDefault(x => x.Id == a.Id) ?? a).Concat(Apps.Where(x => l.All(a => a.Id != x.Id))).ToList(); foreach (var w in All) w.App = null; Scan(true); })); }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start();
    }

    static bool Counts(IntPtr h)
    {
        if (!N.IsWindowVisible(h)) return false; long ex = N.GetLong(h, -20).ToInt64(); if ((ex & 0x80) != 0 && (ex & 0x40000) == 0) return false; if ((ex & 0x08000000) != 0 && (ex & 0x40000) == 0) return false;
        if (N.GetWindow(h, 4) != IntPtr.Zero && (ex & 0x40000) == 0) return false; if (N.Cloaked(h)) return false; string c = N.Class(h); return c != "Progman" && c != "WorkerW" && c != "Windows.UI.Core.CoreWindow" && c != "Shell_TrayWnd";
    }
    static void Scan() { Scan(false); }
    static void Scan(bool force)
    {
        var old = All.ToDictionary(w => w.H); var now = new List<Win>(); bool diff = force;
        N.EnumWindows((h, l) =>
        {
            if (!Counts(h)) return true; uint pid; N.GetWindowThreadProcessId(h, out pid); if (pid == me) return true; string title = N.Title(h); if (title == "") return true; Win w;
            if (!old.TryGetValue(h, out w) || w.Pid != pid) { w = new Win { H = h, Pid = pid, Path = N.PathOf(pid) ?? "" }; diff = true; }
            if (w.Title != title) { w.Title = title; diff = true; }
            if (w.App == null || (DateTime.UtcNow - w.Born).TotalSeconds < 6) { string id = Prop.IdOf(h) ?? N.PackOf(pid); if (w.App == null || id != w.Id) { w.Id = id; w.App = Match(w); diff = true; } }
            now.Add(w); return true;
        }, IntPtr.Zero);
        if (now.Count != All.Count) diff = true; All = All.Where(now.Contains).Concat(now.Where(w => !All.Contains(w))).ToList();   // 연 순서를 지킨다
        var f = N.GetAncestor(N.GetForegroundWindow(), 3); if (f != Front) { Front = f; diff = true; } var a = All.FirstOrDefault(w => w.H == f); if (a != null && a.Flash) { a.Flash = false; diff = true; }
        if (diff && Changed != null) Changed();
    }
    public static void Flash(IntPtr h) { var w = All.FirstOrDefault(x => x.H == h); if (w == null || w.Flash || h == Front) return; w.Flash = true; if (Changed != null) Changed(); }

    static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }
    public static App Match(Win w)
    {
        App a = null; if (!string.IsNullOrEmpty(w.Id)) { a = Apps.FirstOrDefault(x => Same(x.Id, w.Id)); if (a == null && w.Id.Contains(".UserData.")) a = Apps.FirstOrDefault(x => Same(x.Id, w.Id.Substring(0, w.Id.IndexOf(".UserData.")))); }
        if (a != null) return a; string file = Path.GetFileName(w.Path);
        if (Same(file, "explorer.exe")) a = Apps.FirstOrDefault(x => x.Id == "Microsoft.Windows.Explorer"); if (a != null) return a;
        a = Apps.Where(x => Same(x.Target, w.Path)).OrderBy(x => x.Id.Length).FirstOrDefault(); if (a != null) return a;
        // 실행 파일이 앱 폴더 안쪽에 있으면 그 앱으로 본다 (스팀, 게임 본체)
        a = Apps.Where(x => x.Target != null && x.Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)).Select(x => new { x, d = Path.GetDirectoryName(x.Target) + "\\" }).Where(x => x.d.Count(c => c == '\\') >= 3 && !x.d.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase) && w.Path.StartsWith(x.d, StringComparison.OrdinalIgnoreCase) && !x.x.Name.StartsWith("Uninstall") && !x.x.Name.Contains("삭제")).OrderByDescending(x => x.d.Length).ThenBy(x => x.x.Name.Length).Select(x => x.x).FirstOrDefault(); if (a != null) return a;
        if (w.Path == "") return Loose("?" + w.Pid, w.Title); if (Apps.Count > 0 && (DateTime.UtcNow - listed).TotalMinutes > 2) Reload(); return Loose(w.Path, N.NameOf(w.Path));
    }
    public static App Loose(string path, string name) { App a; if (!loose.TryGetValue(path, out a)) loose[path] = a = new App { Id = "path:" + path, Name = name, Target = path }; return a; }

    public static void Go(Win w)
    {
        w.Flash = false; if (N.IsIconic(w.H)) N.ShowWindowAsync(w.H, 9); var p = N.GetLastActivePopup(w.H); if (!N.SetForegroundWindow(p != IntPtr.Zero && N.IsWindowVisible(p) ? p : w.H)) N.SwitchToThisWindow(w.H, true); Later();
    }
    public static void Shut(Win w) { N.PostMessageW(w.H, 0x112, new IntPtr(0xF060), IntPtr.Zero); }
    public static void Open(App a, bool admin = false) { N.AllowSetForegroundWindow(-1); var t = new Thread(() => { try { if (!Shell.Open(a, admin)) Log.Add("열지 못함: " + a.Id); } catch (Exception e) { Log.Add(e); } }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); }

    /// 창을 화면 반쪽에 붙인다. 보이지 않는 테두리만큼 넓혀서 딱 맞춘다
    public static void Half(Win w, bool left)
    {
        if (N.IsIconic(w.H) || ((N.GetLong(w.H, -16).ToInt64() & 0x01000000) != 0)) N.ShowWindow(w.H, 9); var a = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; int gap = (int)(6 * Look.S), x = left ? a.Left + gap : a.Left + a.Width / 2 + gap / 2, y = a.Top + gap, ww = a.Width / 2 - gap - gap / 2, hh = a.Height - gap * 2;
        RECT o, v; N.GetWindowRect(w.H, out o); if (DwmFrame(w.H, out v)) { x -= v.L - o.L; y -= v.T - o.T; ww += o.W - v.W; hh += o.H - v.H; } N.SetWindowPos(w.H, IntPtr.Zero, x, y, ww, hh, 0x4014); Go(w);
    }
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr h, int a, out RECT r, int n);
    static bool DwmFrame(IntPtr h, out RECT r) { return DwmGetWindowAttribute(h, 9, out r, 16) == 0 && r.W > 0; }
    /// 위에 있는 창부터 차례로
    public static List<Win> Stack() { var l = new List<Win>(); N.EnumWindows((h, x) => { var w = All.FirstOrDefault(y => y.H == h); if (w != null) l.Add(w); return true; }, IntPtr.Zero); return l; }
    /// 앱을 반쪽에 놓고, 보고 있던 창은 나머지 반쪽으로 옮긴다
    public static void Beside(App a, bool left)
    {
        var other = Stack().FirstOrDefault(w => w.App != a && !N.IsIconic(w.H)); int n = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; if (Of(a) == null) Open(a);
        Func<bool> f = () => { var x = Of(a); if (x == null) return ++n > 60; if (other != null && N.IsWindow(other.H)) Half(other, !left); Half(x, left); return true; }; if (Of(a) != null) { f(); return; } t.Tick += (s, e) => { if (f()) t.Stop(); }; t.Start();
    }
    public static void Pair(App a, App b)
    {
        int n = 0; var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(250) }; if (Of(a) == null) Open(a); if (Of(b) == null) Open(b);
        EventHandler f = (s, e) => { var x = Of(a); var y = Of(b); if (x != null && y != null) { t.Stop(); Half(y, false); Half(x, true); } else if (++n > 60) t.Stop(); }; t.Tick += f; if (Of(a) != null && Of(b) != null) f(null, null); else t.Start();
    }
    public static Win Of(App a) { return All.Where(w => w.App == a).OrderByDescending(w => w.H == Front).FirstOrDefault(); }

    /// 게임이나 영상이 화면을 꽉 채우고 있는가
    public static bool Full()
    {
        var h = N.GetForegroundWindow(); if (h == IntPtr.Zero || h == N.GetShellWindow() || h == N.GetDesktopWindow()) return false; string c = N.Class(h); if (c == "WorkerW" || c == "Progman" || c == "Shell_TrayWnd" || c.StartsWith("Xaml") || c == "Windows.UI.Core.CoreWindow") return false; uint pid; N.GetWindowThreadProcessId(h, out pid); if (pid == me) return false;
        RECT r; N.GetWindowRect(h, out r); var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; if (r.L > s.Left || r.T > s.Top || r.R < s.Right || r.B < s.Bottom) return false; long st = N.GetLong(h, -16).ToInt64(); return (st & 0x01000000) == 0 || (st & 0x00C40000) == 0;
    }
    /// 이 자리를 가리는 창이 있는가
    public static bool Covers(System.Drawing.Rectangle z) { foreach (var w in All) { if (N.IsIconic(w.H)) continue; RECT r; if (!DwmFrame(w.H, out r)) N.GetWindowRect(w.H, out r); if (r.L < z.Right && r.R > z.Left && r.T < z.Bottom && r.B > z.Top) return true; } return false; }
}
