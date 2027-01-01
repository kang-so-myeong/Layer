using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using IOPath = System.IO.Path;

/// 도크, 왼쪽의 음악, 오른쪽의 시계와 상태. 숨고 나오는 것도 여기서 정한다
static class Bar
{
    public class Item { public App A, B; public bool Pin; public Btn Btn; public Border Dot; public List<Win> W = new List<Win>(); }
    public static Surface Dock, Sys, Now; static readonly Dictionary<string, List<Item>> kept = new Dictionary<string, List<Item>>(); static List<Item> pins { get { return Kept(Mode.Now); } } static List<Item> items = new List<Item>(); static readonly string file = IOPath.Combine(Log.Here, "도크.txt"), more = IOPath.Combine(Log.Here, "모드 앱.txt"); static readonly string drawer = IOPath.GetFullPath(IOPath.Combine(Log.Here, @"..\앱스\앱스.exe"));
    static DispatcherTimer watch; public static bool Resting; static bool full, near; static int away, slow; static string shape = ""; static double cell;
    public static bool Side { get { return Set.Pos != "아래"; } }

    public static void Start()
    {
        Dock = new Surface("Layer 도크"); Sys = new Surface("Layer 상태") { Round = 26, Dy = 90 }; Now = new Surface("Layer 음악") { Round = 26, Dy = 90 }; Load(); SysBar.Build(Sys); NowBar.Build(Now);
        Wins.Changed += Refresh; Look.Changed += () => { shape = ""; Refresh(); }; Sys.Win.PreviewMouseWheel += (s, e) => SysBar.Wheel(e.Delta); Dock.Face.MouseRightButtonUp += (s, e) => { if (!e.Handled) Menu.Show(DockMenu(), null); };
        watch = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(60) }; watch.Tick += (s, e) => Watch(); watch.Start();
    }

    // 고정한 앱
    public static App Find(string id, string name) { if (id.StartsWith("path:")) return Wins.Loose(id.Substring(5), name); var a = Wins.Apps.FirstOrDefault(x => x.Id == id); if (a == null) Wins.Apps.Add(a = new App { Id = id, Name = name }); return a; }
    static void Load()
    {
        Action<string, string[]> take = (m, f) => { if (f.Length == 2) Kept(m).Add(new Item { Pin = true, A = Find(f[0], f[1]) }); else if (f.Length == 4) Kept(m).Add(new Item { Pin = true, A = Find(f[0], f[1]), B = Find(f[2], f[3]) }); };
        try { foreach (var l in File.ReadAllLines(file)) take("기본", l.Split('\t')); } catch (Exception) { } try { foreach (var l in File.ReadAllLines(more)) take(l.Split('\t')[0], l.Split('\t').Skip(1).ToArray()); } catch (Exception) { }
    }
    /// 처음 켤 때 작업 표시줄에 고정돼 있던 앱을 옮겨 온다
    static void FirstPins()
    {
        if (!Wins.Loaded) return; if (!File.Exists(more))
        {
            var d = new Dictionary<string, string[]> { { "공부", new[] { "네이버 웨일", "Notion", "코디네이터", "한글 2024", "계산기" } }, { "게임", new[] { "Steam", "명조 워더링 웨이브", "실버 팰리스", "원신", "HoYoPlay", "Discord" } }, { "밤", new[] { "Spotify", "네이버 웨일", "카카오톡" } }, { "엣지", new[] { "카카오톡", "계산기", "메모장", "캡처 도구", "Claude" } } };
            foreach (var m in d) foreach (var n in m.Value) { var a = Wins.Apps.FirstOrDefault(x => x.Name == n); if (a != null && Kept(m.Key).All(i => i.A != a)) Kept(m.Key).Add(new Item { Pin = true, A = a }); } Save();
        }
        if (File.Exists(file)) return; var pins = Kept("기본"); foreach (var n in Habit.Pinned()) { string m = n == "File Explorer" ? "파일 탐색기" : n; var a = Wins.Apps.FirstOrDefault(x => x.Name == m || x.Name == n || n == "File Explorer" && x.Id == "Microsoft.Windows.Explorer"); if (a != null && pins.All(p => p.A != a)) pins.Add(new Item { Pin = true, A = a }); }
        Save();
    }
    static string Row(Item p) { return p.A.Id + "\t" + p.A.Name + (p.B == null ? "" : "\t" + p.B.Id + "\t" + p.B.Name); }
    public static void Save() { try { if (Kept("기본").Count > 0 || File.Exists(file)) File.WriteAllLines(file, Kept("기본").Select(Row)); if (Wins.Loaded) File.WriteAllLines(more, kept.Where(k => k.Key != "기본").SelectMany(k => k.Value.Select(p => k.Key + "\t" + Row(p)))); } catch (Exception e) { Log.Add(e); } }
    /// 모드마다, 그리고 엣지 패널에 넣어 둔 앱
    public static List<Item> Kept(string m) { List<Item> l; if (!kept.TryGetValue(m, out l)) kept[m] = l = new List<Item>(); return l; }
    static bool In(string m, App a) { return Kept(m).Any(i => i.B == null && i.A == a); }
    public static void Keep(string m, App a, bool on) { var l = Kept(m); if (on && !In(m, a)) l.Add(new Item { Pin = true, A = a }); if (!on) l.RemoveAll(i => i.B == null && i.A == a); Save(); shape = ""; Refresh(); }
    /// 넣을 만한 앱: 열려 있는 것, 도크에 있는 것 순서로
    public static IEnumerable<App> Choices(string m) { return Wins.All.Select(w => w.App).Concat(kept.Values.SelectMany(l => l).Select(i => i.A)).Where(a => a != null && !a.Id.StartsWith("path:?")).Distinct().Where(a => !In(m, a)); }
    static List<Menu.Line> Places(App a) { return new[] { "기본", "공부", "게임", "밤", "엣지" }.Select(m => { bool on = In(m, a); return new Menu.Line((on ? "✓  " : "") + (m == "기본" ? "기본 도크" : m == "엣지" ? "엣지 패널" : m + " 모드"), () => Keep(m, a, !on)); }).ToList(); }
    public static void Icon(App a, Action done) { var ui = Dock.Win.Dispatcher; Icons.Load(new[] { a }, 120, IOPath.Combine(Log.Here, "아이콘.dat"), (x, s) => ui.BeginInvoke(new Action(() => { x.Icon = s; done(); })), null); }

    static void Refresh()
    {
        FirstPins(); var list = pins.ToList(); foreach (var i in items) i.W.Clear(); foreach (var i in pins) i.W.Clear();
        foreach (var w in Wins.All) { if (w.App == null) continue; var i = list.FirstOrDefault(x => x.B == null && x.A == w.App); if (i == null) { if (Mode.Only) continue; i = items.FirstOrDefault(x => !x.Pin && x.A == w.App) ?? new Item { A = w.App }; i.W.Clear(); list.Add(i); } i.W.Add(w); }
        items = list; string now = Set.Pos + Set.Size + Set.Shape + Look.W + "x" + Look.H + "|" + string.Join("|", list.Select(i => i.Pin + i.A.Id + (i.B == null ? "" : i.B.Id))); if (now != shape) { shape = now; Build(); } foreach (var i in items) Dots(i); Icons_();
    }
    static bool early; static void Icons_() { var all = items.ToList(); if (!early && Wins.Loaded) { early = true; all.AddRange(kept.Values.SelectMany(l => l)); } var want = all.SelectMany(i => new[] { i.A, i.B }).Where(a => a != null && a.Icon == null && !a.Id.StartsWith("path:?")).Distinct().ToList(); if (want.Count == 0) return; var ui = Dock.Win.Dispatcher; Icons.Load(want, 120, IOPath.Combine(Log.Here, "아이콘.dat"), (a, s) => ui.BeginInvoke(new Action(() => { a.Icon = s; foreach (var i in items) if (i.A == a || i.B == a) Face(i); })), null); }

    static void Build()
    {
        Preview.Hide(); bool side = Side; double room = side ? Look.H - 20 - 76 : Look.W - 2 * (Math.Max(Sys.Width, 230) + 30); int n = items.Count + 1; double gap = 6; cell = Math.Max(24, Math.Min(Set.Size, (room - 40) / n - gap));
        var p = new StackPanel { Orientation = side ? Orientation.Vertical : Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; double len = 16;
        Action<FrameworkElement, double> add = (e, size) => { double g = p.Children.Count > 0 ? gap : 0; e.Margin = side ? new Thickness(0, g, 0, 0) : new Thickness(g, 0, 0, 0); p.Children.Add(e); len += size + g; };
        Action line = () => add(new Border { Background = Look.Rule, Width = side ? cell * 0.6 : 1, Height = side ? 1 : cell * 0.6 }, 1);
        var dots = new UniformGridLite(cell); var all = new Btn("앱스", dots, cell * 0.31) { Width = cell, Height = cell, Grow = 1.1 }; all.Click += (s, e) => { Preview.Hide(); if (File.Exists(drawer)) { N.AllowSetForegroundWindow(-1); N.Open(drawer); } else N.Combo(0x5B); }; all.Right = e => N.Combo(0x5B, 0x58); Tip(all, () => "앱스"); add(all, cell); line();
        bool split = false; foreach (var i in items) { if (!i.Pin && !split) { split = true; if (pins.Count > 0) line(); } Make(i); add(i.Btn, cell); }
        Dock.Face.Child = p; double thick = cell + 16; len += 4;
        if (side) { bool l = Set.Pos == "왼쪽"; Dock.Dx = l ? -90 : 90; Dock.Dy = 0; Dock.Put(l ? 8 : Look.W - thick - 8, Math.Max(8, (Look.H - 70 - len) / 2), thick, len); } else { Dock.Dx = 0; Dock.Dy = 90; Dock.Put((Look.W - len) / 2, Look.H - thick - 8, len, thick); }
        Arrange();
    }
    public static void Arrange()
    {
        Edge.Spot(); Grip(); double h = 48, mid = Side ? 8 : 8 + Math.Max(0, (Dock.Height - h) / 2); Sys.Put(Look.W - Sys.Width - 12, Look.H - h - mid, Sys.Width, h); Now.Put(12, Look.H - h - mid, Now.Width, h);
        Taskbar.Hold(Dock.Handle, Set.Pos, Set.Always && !Resting && Taskbar.Hidden ? (int)((Side ? Dock.Width : Dock.Height) * Look.S + 14 * Look.S) : 0);
    }
    public static FrameworkElement Plate(App a, double c)
    {
        string s = Set.Shape; if (s == "원래대로") return Look.Pic(a, c * 0.86); double b = c * 0.9; return new Border { Width = b, Height = b, CornerRadius = new CornerRadius(s == "동그라미" ? b / 2 : b * 0.31), Background = Look.Pale(a) ? Look.B(255, 38, 40, 42) : Look.Snow, Child = Look.Pic(a, b * (s == "동그라미" ? 0.66 : 0.74), true) };
    }
    static void Face(Item i)
    {
        if (i.Btn == null) return; var g = new Grid { Width = cell, Height = cell };
        if (i.B == null) { if (i.A.Icon == null) g.Children.Add(new Border { Width = cell * 0.8, Height = cell * 0.8, CornerRadius = new CornerRadius(cell * 0.25), Background = Look.Hover, Child = new TextBlock { Text = i.A.Name.Substring(0, 1), FontFamily = Look.Font, FontSize = cell * 0.4, Foreground = Look.Ink, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center } }); else g.Children.Add(Plate(i.A, cell)); }
        else { var r = Look.Row(2, Look.Pic(i.A, cell * 0.38), Look.Pic(i.B, cell * 0.38)); r.HorizontalAlignment = HorizontalAlignment.Center; r.VerticalAlignment = VerticalAlignment.Center; g.Children.Add(new Border { Width = cell * 0.9, Height = cell * 0.9, CornerRadius = new CornerRadius(cell * 0.28), Background = Look.Hover, Child = r }); }
        i.Dot = new Border { Height = 3, CornerRadius = new CornerRadius(1.5), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, -5) }; g.Children.Add(i.Dot); i.Btn.Inside = g; Dots(i);
    }
    static void Dots(Item i) { if (i.Dot == null) return; bool on = i.W.Any(w => w.H == Wins.Front), fl = i.W.Any(w => w.Flash); i.Dot.Width = i.W.Count == 0 ? 0 : on ? 16 : i.W.Count > 1 ? 9 : 5; if (fl) i.Dot.Background = Look.B(255, 240, 160, 0); else if (on) i.Dot.SetResourceReference(Border.BackgroundProperty, "red"); else i.Dot.Background = Look.Dim; if (fl) { i.Dot.Width = 16; } }

    static void Make(Item i)
    {
        string name = i.B == null ? i.A.Name : i.A.Name + " + " + i.B.Name; var b = i.Btn = new Btn(name, null, cell * 0.31, null, Look.Touch) { Width = cell, Height = cell, Grow = 1.12 }; Face(i); Drag(i);
        b.Click += (s, e) => { if (dragged) { dragged = false; return; } Hit(i); }; b.Right = e => { Preview.Hide(); Menu.Show(ItemMenu(i), b); }; b.PreviewMouseDown += (s, e) => { if (e.ChangedButton == MouseButton.Middle && i.B == null) Wins.Open(i.A); };
        b.MouseEnter += (s, e) => { if (drag == null) Preview.Over(b, name, i.B == null ? i.W : null); }; b.MouseLeave += (s, e) => Preview.Leave();
    }
    public static void Tip(Btn b, Func<string> t) { b.MouseEnter += (s, e) => Preview.Over(b, t(), null); b.MouseLeave += (s, e) => Preview.Leave(); }
    static void Hit(Item i)
    {
        if (i.B != null) { Preview.Hide(); Wins.Pair(i.A, i.B); return; } if (i.W.Count == 0) { Preview.Hide(); Wins.Open(i.A); Bounce(i.Btn); return; }
        int at = i.W.FindIndex(w => w.H == Wins.Front); if (i.W.Count == 1) { Preview.Hide(); if (at == 0 && !N.IsIconic(i.W[0].H)) N.ShowWindowAsync(i.W[0].H, 6); else Wins.Go(i.W[0]); } else Wins.Go(i.W[(at + 1) % i.W.Count]);
    }
    static void Bounce(Btn b) { var t = new TranslateTransform(); ((FrameworkElement)b.Inside).RenderTransform = t; var k = new System.Windows.Media.Animation.DoubleAnimationUsingKeyFrames(); foreach (var p in new[] { new[] { 0.0, 0 }, new[] { -8.0, 160 }, new[] { 0.0, 340 }, new[] { -4.0, 460 }, new[] { 0.0, 580 } }) k.KeyFrames.Add(new System.Windows.Media.Animation.EasingDoubleKeyFrame(p[0], TimeSpan.FromMilliseconds(p[1]))); t.BeginAnimation(Side ? TranslateTransform.XProperty : TranslateTransform.YProperty, k); }

    // 끌어서 순서 바꾸기
    static Item drag, loosed; static bool dragged; static Point from;
    static void Drag(Item i)
    {
        var b = i.Btn; b.PreviewMouseLeftButtonDown += (s, e) => { from = e.GetPosition(Dock.Face); drag = i.Pin ? i : null; loosed = i.Pin ? null : i; dragged = false; };
        b.PreviewMouseMove += (s, e) =>
        {
            if (drag != i && !(i.Pin == false && loosed == i) || e.LeftButton != MouseButtonState.Pressed) return; var p = e.GetPosition(Dock.Face); double off = Side ? Math.Abs(p.X - from.X) : from.Y - p.Y; if (off > 56 && i.B == null) { dragged = false; drag = loosed = null; if (b.IsMouseCaptured) b.ReleaseMouseCapture(); b.Opacity = 1; ((FrameworkElement)b.Inside).RenderTransform = null; Save(); shape = ""; Split.Begin(i.A); Dock.Win.Dispatcher.BeginInvoke(new Action(Refresh)); return; } if (!i.Pin) return; double d = Side ? p.Y - from.Y : p.X - from.X; if (!dragged && Math.Abs(d) < 8) return; if (!dragged) { dragged = true; Preview.Hide(); b.Opacity = 0.75; Panel.SetZIndex(b, 9); }
            double step = cell + 6; int at = pins.IndexOf(i), to = Math.Max(0, Math.Min(pins.Count - 1, at + (int)Math.Round(d / step))); var t = b.Inside as FrameworkElement;
            if (to != at) { pins.RemoveAt(at); pins.Insert(to, i); var panel = (Panel)Dock.Face.Child; int first = panel.Children.IndexOf(b) - at; panel.Children.Remove(b); panel.Children.Insert(first + to, b); from = Side ? new Point(from.X, from.Y + (to - at) * step) : new Point(from.X + (to - at) * step, from.Y); d -= (to - at) * step; b.CaptureMouse(); }
            t.RenderTransform = Side ? new TranslateTransform(0, d) : new TranslateTransform(d, 0);
        };
        b.PreviewMouseLeftButtonUp += (s, e) => { if (drag == i && dragged) { b.Opacity = 1; ((FrameworkElement)b.Inside).RenderTransform = null; b.ReleaseMouseCapture(); Save(); e.Handled = true; drag = null; dragged = false; shape = ""; Dock.Win.Dispatcher.BeginInvoke(new Action(Refresh)); } drag = null; };
    }

    static List<Menu.Line> ItemMenu(Item i)
    {
        var l = new List<Menu.Line>(); if (i.B != null) { l.Add(new Menu.Line("짝 지우기", () => { pins.Remove(i); Save(); Refresh(); })); return l; }
        foreach (var w in i.W.Take(6)) { var x = w; l.Add(new Menu.Line(x.Title, () => Wins.Go(x))); } if (i.W.Count > 0) l.Add(null);
        if (!i.A.Id.StartsWith("path:?")) { l.Add(new Menu.Line(i.W.Count > 0 ? "새로 열기" : "열기", () => Wins.Open(i.A))); l.Add(new Menu.Line("관리자로 열기", () => Wins.Open(i.A, true))); }
        var f = Wins.All.FirstOrDefault(w => w.H == Wins.Front); if (f != null && f.App != null && f.App != i.A) { string n = f.App.Name; l.Add(new Menu.Line("나란히 놓기: " + n, () => Wins.Pair(f.App, i.A))); if (pins.All(p => !(p.A == f.App && p.B == i.A))) l.Add(new Menu.Line("짝으로 묶기: " + n, () => { pins.Add(new Item { Pin = true, A = f.App, B = i.A }); Save(); Refresh(); })); }
        if (!i.A.Id.StartsWith("path:?")) { l.Add(new Menu.Line("모드와 엣지 패널에 넣기", () => Menu.Show(Places(i.A), i.Btn))); l.Add(i.Pin ? new Menu.Line("도크에서 빼기", () => { pins.Remove(i); Save(); shape = ""; Refresh(); }) : new Menu.Line("도크에 고정", () => { pins.Add(new Item { Pin = true, A = i.A }); Save(); Refresh(); })); }
        if (i.W.Count > 0) { l.Add(null); l.Add(new Menu.Line(i.W.Count > 1 ? "창 " + i.W.Count + "개 닫기" : "닫기", () => { foreach (var w in i.W.ToList()) Wins.Shut(w); })); } return l;
    }
    public static List<Menu.Line> DockMenu()
    {
        return new List<Menu.Line> { new Menu.Line((parts.Any(Set.Pin) ? "모두 고정 풀기" : "모두 고정") + "  (Ctrl+Alt+D)", Toggle), new Menu.Line("꾸미기", Style.Show), new Menu.Line("워프 효과 보기", () => Program.Later(250, () => Intro.Play(true))), new Menu.Line("작업 관리자", () => N.Open("taskmgr.exe")), new Menu.Line("바탕 화면 보기", () => N.Combo(0x5B, 0x44)), null, new Menu.Line("원래 작업 표시줄로  (" + Hotkey.Keys + ")", () => Program.Rest(true)), new Menu.Line("Layer 끝내기", Program.Quit) };
    }

    // 숨고 나오기
    static System.Drawing.Rectangle Zone(Surface s) { double k = Look.S; return new System.Drawing.Rectangle((int)(s.X * k), (int)(s.Y * k), (int)(s.Width * k), (int)(s.Height * k)); }
    static bool AtEdge(POINT p) { var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; if (p.X < b.Left || p.X >= b.Right || p.Y < b.Top || p.Y >= b.Bottom) return false; if (p.Y >= b.Bottom - 2) return true; return Set.Pos == "왼쪽" ? p.X <= b.Left + 1 : Set.Pos == "오른쪽" && p.X >= b.Right - 2; }
    static int edge;

    // 화면 맨 아래 끝. 보이지 않지만 누른 자리 위의 구역(음악, 도크, 상태)만 고정되고 풀린다
    static Surface grip;
    static void Grip()
    {
        if (grip == null) grip = Rim.Make("Layer 아래 끝", Press);
        grip.Put(0, Look.H - 3, Look.W, 3);
    }
    static readonly string[] parts = { "음악", "도크", "상태" };
    /// 누른 자리 위에 있는 구역. 구역 사이는 가까운 쪽으로 친다
    static string Part(double x)
    {
        double a = !NowBar.Any ? 0 : Side ? Now.X + Now.Width + 12 : (Now.X + Now.Width + Dock.X) / 2, b = Side ? Sys.X - 12 : (Dock.X + Dock.Width + Sys.X) / 2; return x < a ? "음악" : x > b ? "상태" : "도크";
    }
    static Surface Of(string part) { return part == "음악" ? Now : part == "상태" ? Sys : Dock; }
    // 구역마다: 아래 끝에 마우스를 대면 올라오고, 떼면 내려간다. 누르면 고정되어 계속 떠 있다
    static readonly bool[] over = new bool[3]; static readonly int[] gone = new int[3]; static int at; static bool let;
    static void Pin(string part, bool on) { Set.Put(part + " 고정", on ? 1 : 0); if (on) return; int i = Array.IndexOf(parts, part); over[i] = false; gone[i] = 0; let = true; if (part == "상태") Quick.Hide(); if (part == "도크") Style.Hide(); Menu.Hide(); Preview.Hide(); }
    static bool Ready() { if (Intro.Busy || Resting || full || Taskbar.Peeking) return false; if (!Set.Own) Set.Put("도크", "직접"); return true; }
    static void Done() { Set.Save(); near = false; Arrange(); Own(); }
    /// 셋을 한꺼번에: 하나라도 고정되어 있으면 모두 풀고, 아니면 모두 고정한다
    public static void Toggle() { if (!Ready()) return; bool on = !parts.Any(Set.Pin); foreach (var p in parts) Pin(p, on); Done(); }
    static void Press(POINT m) { if (!Ready()) return; string p = Part(m.X / Look.S); Pin(p, !Set.Pin(p)); Done(); }
    /// 잠깐 모두 보여 준다 (켜졌을 때)
    public static void Greet() { for (int i = 0; i < 3; i++) { over[i] = true; gone[i] = -30; } }
    static bool Under(Surface s, POINT p) { return Around(s, p) || s.Shown && !(Side && s == Dock) && p.X / Look.S >= s.X - 10 && p.X / Look.S <= s.X + s.Width + 10 && p.Y / Look.S >= s.Y - 10; }
    static void Hover(POINT p, bool held)
    {
        bool rim = AtEdge(p) && System.Windows.Forms.Control.MouseButtons == System.Windows.Forms.MouseButtons.None; if (rim) at++; else { at = 0; if (!AtEdge(p)) let = false; }
        string hit = at < 2 || let ? null : Side && p.Y < (Look.H - 2) * Look.S ? "도크" : Part(p.X / Look.S); for (int i = 0; i < 3; i++) { var s = Of(parts[i]); if (parts[i] == hit || over[i] && s.Shown && (held || Under(s, p))) { over[i] = true; gone[i] = Math.Min(gone[i], 0); } else if (over[i] && ++gone[i] > 5) { over[i] = false; gone[i] = 0; } } Own();
    }
    static void Own() { Up(0, NowBar.Any); Up(1, items.Count + pins.Count > 0); Up(2, true); }
    static readonly bool?[] edged = new bool?[3];
    static void Up(int i, bool any) { var s = Of(parts[i]); bool pin = Set.Pin(parts[i]); if (edged[i] != pin) { edged[i] = pin; s.Face.BorderBrush = pin ? Look.Soft : Look.Line; } s.Show(any && (Style.Open || pin || over[i])); }

    /// 도크와 화면 끝 사이의 틈도 도크 위로 친다
    static bool Around(Surface s, POINT p) { if (!s.Shown) return false; var z = Zone(s); z.Inflate((int)(10 * Look.S), (int)(10 * Look.S)); return z.Contains(p.X, p.Y); }
    static void Watch()
    {
        if (Intro.Busy) return; if (grip != null) grip.Show(Set.Own && !full && !Resting && !Taskbar.Peeking); if (Resting) return; if (Split.Active) { near = false; } if (++slow % 8 == 0 || !full) { bool f = Wins.Full(); if (f != full) { full = f; watch.Interval = TimeSpan.FromMilliseconds(f ? 250 : 60); } } if (slow % 16 == 0) Taskbar.Keep();
        if (Taskbar.Peeking) { PeekEnd(); return; } POINT p; N.GetCursorPos(out p); Edge.Watch(p, full); bool held = Quick.Open || Style.Open || Menu.Open || Preview.Open || drag != null; if (full && !held) { near = false; Visible(false); return; }
        edge = AtEdge(p) && (System.Windows.Forms.Control.MouseButtons == System.Windows.Forms.MouseButtons.None || near) ? edge + 1 : 0; bool inside = Around(Dock, p) || Around(Sys, p) || Around(Now, p); if (edge >= 2) near = true; if (near && !inside && edge == 0 && !held) { if (++away > 7) { near = false; away = 0; } } else away = 0;
        if (Set.Own) { near = false; Hover(p, Quick.Open || Menu.Open || Preview.Has(p) || drag != null); return; }
        if (near || held || Set.Always && !Side) { Visible(true); return; } if (slow % 3 != 0) return; bool hide = Wins.Covers(Zone(Set.Always ? Sys : Dock)); if (inside && Sys.Shown) hide = false; Visible(!hide); if (Set.Always) Dock.Show(true);
    }
    static void Visible(bool on) { if (on || !Set.Always || !Side || full || Resting || Taskbar.Peeking) Dock.Show(on && items.Count + pins.Count > 0); Sys.Show(on); Now.Show(on && NowBar.Any); }
    public static void Again() { if (Intro.Busy || Resting || full || Taskbar.Peeking) return; if (Set.Own) Own(); else if (Sys.Shown) Now.Show(NowBar.Any); }
    public static void Rest(bool on) { Resting = on; if (on) { Visible(false); Quick.Hide(); Style.Hide(); Menu.Hide(); Preview.Hide(); Edge.Hide(); Edge.Watch(new POINT(), true); if (grip != null) grip.Show(false); } Arrange(); }
    public static void Screen() { shape = ""; Refresh(); }

    static DateTime peek; static int off;
    public static void Peek() { Visible(false); Taskbar.Peek(true); peek = DateTime.UtcNow; off = 0; }
    static void PeekEnd()
    {
        if ((DateTime.UtcNow - peek).TotalSeconds < 2.5) return; var f = N.GetForegroundWindow(); string c = N.Class(f); POINT p; N.GetCursorPos(out p); bool low = p.Y > (Look.H - 60) * Look.S; if (low || c == "Shell_TrayWnd" || c.Contains("Xaml") || c == "#32768" || c == "NotifyIconOverflowWindow") off = 0; else if (++off > 12) Taskbar.Peek(false);
        if (c == "Shell_TrayWnd" && !low && (DateTime.UtcNow - peek).TotalSeconds > 6) Taskbar.Peek(false);
    }
}

/// 점 아홉 개
class UniformGridLite : Canvas
{
    public UniformGridLite(double size) { Width = Height = size; double d = Math.Max(3.5, size * 0.125), g = size * 0.09, o = (size - d * 3 - g * 2) / 2; for (int i = 0; i < 9; i++) { var e = new Ellipse { Width = d, Height = d, Fill = Look.Ink }; SetLeft(e, o + i % 3 * (d + g)); SetTop(e, o + i / 3 * (d + g)); Children.Add(e); } IsHitTestVisible = false; }
}
