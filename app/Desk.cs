using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

/// 바탕화면의 빈 곳을 연달아 세 번 누르면 정해 둔 앱을 띄운다.
/// 마우스 신호를 옆에서 듣기만 하므로(Raw Input) 다른 프로그램의 클릭을 막거나 늦추지 않는다.
static class Desk
{
    const string Key = "세 번 클릭";
    /// 고른 앱. 끄면 null, 고른 적이 없으면 Claude
    public static App App
    {
        get
        {
            string id = Set.Get(Key, ""); if (id == "끔") return null; if (id != "") return Bar.Find(id, Set.Get(Key + " 이름", "앱"));
            return Wins.Apps.Where(a => a.Name == "Claude").OrderByDescending(a => a.Id.StartsWith("Claude_")).FirstOrDefault();
        }
        set { Set.Put(Key, value == null ? "끔" : value.Id); if (value != null) Set.Put(Key + " 이름", value.Name); Set.Save(); }
    }
    /// 고를 수 있는 앱: 열려 있거나 도크, 모드, 엣지 패널에 넣어 둔 것이 먼저고, 더 보기를 누르면 설치된 앱이 이름 순서로 이어진다
    public static List<Menu.Line> Lines(Action done, int page = 0)
    {
        const int many = 14; var now = App; var l = new List<Menu.Line>(); if (page == 0) { l.Add(new Menu.Line((now == null ? "✓  " : "") + "끄기", () => { App = null; done(); })); l.Add(null); }
        var all = new[] { now }.Concat(Bar.Choices("")).Concat(Wins.Apps.OrderBy(a => a.Name, StringComparer.CurrentCulture)).Where(a => a != null).Distinct().ToList();
        foreach (var a in all.Skip(page * many).Take(many)) { var x = a; l.Add(new Menu.Line((x == now ? "✓  " : "") + x.Name, () => { App = x; done(); })); }
        if (all.Count > (page + 1) * many) { l.Add(null); l.Add(new Menu.Line("더 보기", () => Menu.Show(Lines(done, page + 1), null))); } return l;
    }
    static void Go()
    {
        if (Bar.Resting || Intro.Busy) return; var a = App; if (a == null) return; var w = Wins.Stack().FirstOrDefault(x => x.App == a); if (w != null) { Big(w); return; }
        Wins.Open(a); int n = 0; var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(60) }; t.Tick += (o, e) => { var x = Wins.Of(a); if (x != null) { t.Stop(); Big(x); } else if (++n > 250) t.Stop(); }; t.Start();
    }
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, int data, IntPtr extra);
    /// 화면 가득 키워서 앞으로. 크기를 못 바꾸는 창은 앞으로만 꺼낸다.
    /// 다 커진 다음에 앞으로 꺼내야 한다. 작아진 창을 SwitchToThisWindow 로 꺼내면 원래 크기로 되돌아간다
    static void Big(Win w)
    {
        bool can = (N.GetLong(w.H, -16).ToInt64() & 0x10000) != 0; w.Flash = false; int how = can ? 3 : N.IsIconic(w.H) ? 9 : 5; if (N.IsHungAppWindow(w.H)) N.ShowWindowAsync(w.H, how); else N.ShowWindow(w.H, how); Raise(w);
    }
    /// 크기는 그대로 두고 맨 앞으로 꺼낸다
    static int turn;
    public static void Raise(Win w)
    {
        int n = 0, my = ++turn; w.Flash = false; Func<bool> front = () => { if (my != turn || N.GetAncestor(N.GetForegroundWindow(), 3) == w.H || ++n > 8) return true; mouse_event(1, 0, 0, 0, IntPtr.Zero); var p = N.GetLastActivePopup(w.H); N.SetForegroundWindow(p != IntPtr.Zero && N.IsWindowVisible(p) ? p : w.H); return false; };   // 입력을 하나 보낸 프로그램만 창을 앞으로 꺼낼 수 있다
        front(); var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) }; t.Tick += (o, e) => { if (front()) t.Stop(); }; t.Start(); Wins.Later();
    }

    public static void Start() { var t = new Thread(() => { try { var e = new Ear(); System.Windows.Forms.Application.Run(); GC.KeepAlive(e); } catch (Exception x) { Log.Add(x); } }) { IsBackground = true, Name = "바탕화면 클릭" }; t.SetApartmentState(ApartmentState.STA); t.Start(); }

    [StructLayout(LayoutKind.Sequential)] struct DEVICE { public ushort Page, Usage; public uint Flags; public IntPtr Target; }
    [DllImport("user32.dll")] static extern bool RegisterRawInputDevices(DEVICE[] d, int n, int size);
    [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, uint what, byte[] data, ref int size, int head);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
    [DllImport("user32.dll")] static extern int GetSystemMetrics(int i);
    [DllImport("user32.dll")] static extern int GetDoubleClickTime();

    class Ear : NativeWindow
    {
        readonly byte[] buf = new byte[256]; int count, last; POINT at;
        public Ear() { CreateHandle(new CreateParams { Caption = "Layer 바탕화면 듣기", Parent = new IntPtr(-3) }); if (!RegisterRawInputDevices(new[] { new DEVICE { Page = 1, Usage = 2, Flags = 0x100, Target = Handle } }, 1, Marshal.SizeOf(typeof(DEVICE)))) Log.Add("바탕화면 클릭을 들을 수 없음"); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0xFF) { int n = buf.Length; if (GetRawInputData(m.LParam, 0x10000003, buf, ref n, 8 + 2 * IntPtr.Size) > 0 && BitConverter.ToInt32(buf, 0) == 0) { int b = BitConverter.ToUInt16(buf, 8 + 2 * IntPtr.Size + 4); if (b != 0) Button(b); } }
            base.WndProc(ref m);
        }
        void Button(int b)
        {
            bool swap = GetSystemMetrics(23) != 0; int down = swap ? 4 : 1, up = swap ? 8 : 2; if ((b & ~(down | up)) != 0) { count = 0; return; } POINT p; N.GetCursorPos(out p); bool near = Math.Abs(p.X - at.X) + Math.Abs(p.Y - at.Y) <= 8 * Look.S;
            if ((b & down) != 0) { int t = Environment.TickCount; count = near && count > 0 && count < 3 && t - last <= GetDoubleClickTime() ? count + 1 : 1; last = t; at = p; if (!Empty(p)) count = 0; }
            if ((b & up) != 0 && count == 3) { count = 0; if (near) Program.Ui(Go); }
        }
        /// 바탕화면이고, 아이콘을 누른 것이 아닌가
        static bool Empty(POINT p)
        {
            var h = N.GetAncestor(WindowFromPoint(p), 2); string c = N.Class(h); if (c != "Progman" && c != "WorkerW") return false; var v = N.FindWindowExW(h, IntPtr.Zero, "SHELLDLL_DefView", null); if (v == IntPtr.Zero) return false;
            var l = N.FindWindowExW(v, IntPtr.Zero, "SysListView32", null); IntPtr n; return l == IntPtr.Zero || !N.IsWindowVisible(l) || N.SendMessageTimeoutW(l, 0x1032, IntPtr.Zero, IntPtr.Zero, 2, 200, out n) == IntPtr.Zero || n == IntPtr.Zero;   // 고른 아이콘이 없어야 빈 곳이다
        }
    }
}
