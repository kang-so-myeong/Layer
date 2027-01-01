using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Windows.Devices.Radios;

/// 끌어서 맞추는 막대
class Slide : Grid
{
    readonly Border fill; readonly TextBlock num; readonly Viewbox[] pic = new Viewbox[2]; int v; public Action<int> Moved; public bool Busy; readonly double h;
    public Slide(string name, string icon, double height)
    {
        h = height; AutomationProperties.SetName(this, name); Height = height; Background = Look.Cell; Cursor = Cursors.Hand; fill = new Border { HorizontalAlignment = HorizontalAlignment.Left }; fill.SetResourceReference(Border.BackgroundProperty, "ac"); Children.Add(fill); num = Look.Text("", 13, true); num.HorizontalAlignment = HorizontalAlignment.Right; num.Margin = new Thickness(0, 0, 14, 1); Children.Add(num); num.IsHitTestVisible = false; Picture(icon);
        SizeChanged += (s, e) => { Clip = new RectangleGeometry(new Rect(0, 0, ActualWidth, h), h / 2, h / 2); Draw(); }; MouseLeftButtonDown += (s, e) => { CaptureMouse(); Busy = true; To(e); }; MouseMove += (s, e) => { if (Busy) To(e); }; MouseLeftButtonUp += (s, e) => { Busy = false; ReleaseMouseCapture(); }; LostMouseCapture += (s, e) => Busy = false; MouseWheel += (s, e) => { Push(v + (e.Delta > 0 ? 2 : -2)); e.Handled = true; };
    }
    public void Picture(string icon) { foreach (var p in pic) if (p != null) Children.Remove(p); if (icon == null) return; for (int i = 0; i < 2; i++) { pic[i] = (Viewbox)Look.Icon(icon, 20, i == 0 ? null : "on"); pic[i].HorizontalAlignment = HorizontalAlignment.Left; pic[i].Margin = new Thickness(14, 0, 0, 0); Children.Add(pic[i]); } Draw(); }
    void To(MouseEventArgs e) { Push((int)Math.Round(e.GetPosition(this).X / ActualWidth * 100)); } void Push(int n) { n = Math.Max(0, Math.Min(100, n)); if (n == v) return; Value = n; if (Moved != null) Moved(n); }
    public int Value { get { return v; } set { v = value; Draw(); } }
    void Draw() { num.Text = v < 0 ? "" : v.ToString(); fill.Width = Math.Max(0, ActualWidth * v / 100.0); if (pic[1] != null) pic[1].Clip = new RectangleGeometry(new Rect(0, 0, Math.Max(0, Math.Min(20, fill.Width - 14)), 20)); if (v > 92) num.SetResourceReference(TextBlock.ForegroundProperty, "on"); else num.Foreground = Look.Soft; }
}

/// 빠른 설정
static class Quick
{
    static Surface s; static bool more, off; static Tile wifi, bt, quiet, night, mic; static Slide br, vo; static StackPanel mix; static Btn arrow, power; static DispatcherTimer tick; static int want = -1; static bool setting; public static bool Open { get { return s != null && s.Shown; } } static DateTime closed;

    /// 둥근 단추와 이름. 켜지면 검정, 조심할 것(Hot)은 빨강
    class Tile
    {
        public Btn Round; public FrameworkElement Box; readonly TextBlock sub; readonly string icon; bool on; public Action<bool> Flip; public bool Hot;
        public Tile(string icon, string name, bool big, Action detail)
        {
            this.icon = icon; double d = big ? 38 : 46; Round = new Btn(name, null, d / 2, Look.Off) { Width = d, Height = d }; Round.Click += (o, e) => { On = !on; if (Flip != null) Flip(on); }; Round.Right = e => { if (detail != null) { Hide(); detail(); } }; On = false;
            if (big) { var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(Look.Text(name, 13.5, true)); sub = Look.Text("", 12, false, Look.Soft); t.Children.Add(sub); var b = new Btn(name + " 목록", t, 14, null, Look.Touch) { Margin = new Thickness(56, 0, 8, 0) }; b.Click += (o, e) => { Hide(); detail(); }; Round.HorizontalAlignment = HorizontalAlignment.Left; Round.Margin = new Thickness(11, 0, 0, 0); var g = new Grid(); g.Children.Add(b); g.Children.Add(Round); Box = new Border { Height = 60, CornerRadius = new CornerRadius(22), Background = Look.Cell, Child = g }; }
            else { var p = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center }; p.Children.Add(Round); var t = Look.Text(name, 12); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 6, 0, 0); p.Children.Add(t); Box = p; }
        }
        public bool On { get { return on; } set { on = value; Round.Hue = Hot ? "red" : "ac"; Round.Lit = on; var i = Look.Icon(icon, 20, on && !Hot ? "on" : null, on ? Look.Snow : null); i.HorizontalAlignment = HorizontalAlignment.Center; i.VerticalAlignment = VerticalAlignment.Center; Round.Inside = i; } }
        public string Sub { set { sub.Text = value; } } public bool Dead { set { Round.IsEnabled = !value; Box.Opacity = value ? 0.4 : 1; } }
    }
    static Grid Cols(double gap, params UIElement[] e) { var g = new Grid(); for (int i = 0; i < e.Length; i++) { g.ColumnDefinitions.Add(new ColumnDefinition()); var b = new Border { Child = e[i], Margin = new Thickness(i == 0 ? 0 : gap / 2, 0, i == e.Length - 1 ? 0 : gap / 2, 0) }; Grid.SetColumn(b, i); g.Children.Add(b); } return g; }

    static void Build()
    {
        s = new Surface("Layer 빠른 설정", true) { Dy = 26, Lost = Hide }; s.Win.KeyDown += (o, e) => { if (e.Key == Key.Escape) Hide(); };
        wifi = new Tile("wifi", "Wi-Fi", true, () => N.Open("ms-availablenetworks:")) { Flip = on => Radio(wifi, RadioKind.WiFi, on) }; bt = new Tile("bt", "블루투스", true, () => N.Open("ms-settings:bluetooth")) { Flip = on => Radio(bt, RadioKind.Bluetooth, on) };
        quiet = new Tile("bell", "방해 금지", false, () => N.Open("ms-settings:notifications")) { Flip = on => { if (!Gear.SetQuiet(on)) quiet.On = !on; } }; night = new Tile("moon", "눈 편하게", false, () => N.Open("ms-settings:nightlight")) { Flip = on => { if (!Gear.SetNight(on)) night.On = !on; } };
        mic = new Tile("mic", "마이크 끄기", false, () => N.Open("ms-settings:sound")) { Hot = true, Flip = on => Sound.MicMuted = on }; var shot = new Tile("shot", "화면 캡처", false, null); shot.Flip = on => { shot.On = false; Hide(); Task.Delay(260).ContinueWith(t => N.Open("ms-screenclip:")); };
        br = new Slide("화면 밝기", "sun", 42) { Moved = Dim }; vo = new Slide("소리 크기", "vol", 42) { Moved = v => { Sound.Level = v; if (v > 0 && Sound.Muted) Sound.Muted = false; Face(); SysBar.Status(); } };
        arrow = new Btn("앱마다 소리", Look.Icon("down", 18), 21, Look.Off) { Width = 42, Height = 42, Margin = new Thickness(8, 0, 0, 0) }; arrow.Click += (o, e) => { more = !more; Set.Put("앱 소리 펼침", more ? 1 : 0); Set.Save(); Mix(); Fit(true); }; DockPanel.SetDock(arrow, System.Windows.Controls.Dock.Right); var vr = new DockPanel { Margin = new Thickness(0, 8, 0, 0) }; vr.Children.Add(arrow); vr.Children.Add(vo); mix = new StackPanel(); roll = new ScrollViewer { Content = mix, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false };
        var style = new Btn("꾸미기", Look.Icon("brush", 17), 18, Look.Off) { Width = 36, Height = 36 }; style.Click += (o, e) => { Hide(); Style.Show(); }; var gear = new Btn("윈도우 설정", Look.Icon("gear", 17), 18, Look.Off) { Width = 36, Height = 36 }; gear.Click += (o, e) => { Hide(); N.Open("ms-settings:"); }; power = new Btn("전원", Look.Icon("power", 17), 18, Look.Off) { Width = 36, Height = 36 }; power.Click += (o, e) => { off = !off; Power(); Fit(true); };
        var foot = new DockPanel { Margin = new Thickness(0, 14, 0, 0) }; var r = Look.Row(8, style, gear, power); DockPanel.SetDock(r, System.Windows.Controls.Dock.Right); foot.Children.Add(r); date = Look.Text("", 13, true, Look.Soft); date.Margin = new Thickness(4, 0, 0, 0); foot.Children.Add(date); offs = new StackPanel();
        modes = new Border { Background = Look.Well, CornerRadius = new CornerRadius(20), Padding = new Thickness(5), Margin = new Thickness(0, 0, 0, 12) }; Modes(); var p = new StackPanel { Margin = new Thickness(17, 15, 17, 15) }; p.Children.Add(modes); p.Children.Add(Cols(8, wifi.Box, bt.Box)); var sm = Cols(4, quiet.Box, night.Box, mic.Box, shot.Box); sm.Margin = new Thickness(0, 14, 0, 14); p.Children.Add(sm); p.Children.Add(br); p.Children.Add(vr); p.Children.Add(roll); p.Children.Add(foot); p.Children.Add(offs); s.Face.Child = p; more = Set.Get("앱 소리 펼침", "0") == "1";
        tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(700) }; tick.Tick += (o, e) => { if (!vo.Busy) { int v = Sound.Level; if (v >= 0) vo.Value = v; Face(); } };
    }
    static Border modes;
    static void Modes() { modes.Child = Cols(4, Mode.All.Select(m => { bool on = m[0] == Mode.Now; var i = Look.Icon(m[1], 19); var t = Look.Text(m[0], 12.5, on); t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 3, 0, 0); var q = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; q.Children.Add(i); q.Children.Add(t); var b = new Btn(m[0] + " 모드", q, 15, on ? Look.Cell : null, on ? Look.Cell : null) { Height = 50 }; b.Click += (o, e) => { string to = m[0]; if (to == "공부" || to == "게임") Hide(); Mode.To(to); }; return (UIElement)b; }).ToArray()); }
    /// 모드가 바뀌면 열려 있는 패널도 새로 그린다
    public static void Again() { if (s == null) return; Modes(); if (Open) { Fresh(); Fit(true); } }
    static TextBlock date; static StackPanel offs; static ScrollViewer roll; static bool? quietFace;
    static void Face() { bool m = Sound.Muted || vo.Value == 0; if (quietFace != m) { quietFace = m; vo.Picture(m ? "mute" : "vol"); } }

    public static void Toggle() { if (Open) Hide(); else if ((DateTime.UtcNow - closed).TotalMilliseconds > 250) Show(); }
    public static void Hide() { if (!Open) return; closed = DateTime.UtcNow; tick.Stop(); s.Show(false); }
    public static void Show()
    {
        if (s == null) Build(); Style.Hide(); Preview.Hide(); off = false; Power(); int v = Sound.Level; vo.Value = Math.Max(0, v); Face(); arrow.Visibility = Visibility.Visible; Fresh(); Mix(); Fit(false); s.Show(true); tick.Start();
    }
    static void Fit(bool live)
    {
        var c = (FrameworkElement)s.Face.Child; double w = 372; arrow.RenderTransform = null; arrow.Inside = Look.Icon(more ? "up" : "down", 18); roll.MaxHeight = 3000; double most = Look.H - 84, h = Look.Need(c, w - 2, 3000).Height + 2; if (h > most) { roll.MaxHeight = Math.Max(60, roll.DesiredSize.Height - (h - most)); h = Look.Need(c, w - 2, 3000).Height + 2; } s.Put(Look.W - w - 12, Bar.Sys.Y - h - 10, w, h);
    }
    static async void Fresh()
    {
        bool plug; int b = Gear.Battery(out plug); date.Text = DateTime.Now.ToString("M월 d일 dddd", new System.Globalization.CultureInfo("ko-KR")) + (b < 0 ? "" : "  ·  " + b + "%" + (plug ? " 충전 중" : ""));
        if (b == 100 && plug) date.Text = date.Text.Replace("충전 중", "전원 연결"); try { var q = Gear.Quiet; quiet.Dead = q == null; quiet.On = q == true; var n = Gear.Night; night.Dead = n == null; night.On = n == true; mic.Dead = !Sound.HasMic; mic.On = Sound.MicMuted; } catch (Exception e) { Log.Add(e); }
        Task.Run(() => Gear.Bright()).ContinueWith(t => s.Win.Dispatcher.BeginInvoke(new Action(() => { br.Visibility = t.Result < 0 ? Visibility.Collapsed : Visibility.Visible; if (!br.Busy && t.Result >= 0) br.Value = t.Result; if (t.Result < 0) Fit(true); })));
        var w = await Gear.Radio_(RadioKind.WiFi); var line = await Task.Run(() => Gear.Line()); wifi.Dead = w == null; wifi.On = w == true; wifi.Sub = w == null ? "없음" : w == false ? "꺼짐" : line.Wifi ? line.Name : line.Name != null ? "유선 사용 중" : "연결 안 됨";
        var k = await Gear.Radio_(RadioKind.Bluetooth); bt.Dead = k == null; bt.On = k == true; bt.Sub = k == null ? "없음" : k == false ? "꺼짐" : "켜짐"; if (k == true) { var l = await Gear.Paired(); bt.Sub = l.Count == 0 ? "연결된 기기 없음" : l.Count == 1 ? l[0] : l[0] + " 외 " + (l.Count - 1); }
    }
    static async void Radio(Tile t, RadioKind k, bool on) { t.Sub = on ? "켜는 중" : "끄는 중"; bool ok = await Gear.Radio_(k, on); if (!ok) { t.On = !on; Toast.Say("윈도우가 바꾸지 못하게 막았습니다"); } for (int i = 0; i < (on ? 3 : 1); i++) { await Task.Delay(on ? 1500 : 400); if (Open) Fresh(); SysBar.Status(); } }
    /// 밝기는 느린 명령이라, 마지막 값만 뒤에서 보낸다
    public static void Dim(int v) { want = Math.Max(1, v); if (setting) return; setting = true; Task.Run(() => { int last = -1; while (want != last) { last = want; Gear.Bright(last); } setting = false; }); }

    static int turn;
    static void Mix()
    {
        if (!more) { mix.Children.Clear(); return; } int my = ++turn;
        Task.Run(() => { List<Sound.Player> p = null; List<Sound.Device> d = null; try { p = Sound.Players(); d = Sound.Outputs(); } catch (Exception e) { Log.Add(e); } s.Win.Dispatcher.BeginInvoke(new Action(() => { if (p != null && d != null && my == turn && more) { Rows(p, d); Fit(true); } })); });
    }
    static void Rows(List<Sound.Player> ps, List<Sound.Device> ds)
    {
        mix.Children.Clear(); foreach (var p in ps.Take(7))
        {
            var x = p; var a = p.System ? null : Wins.All.Where(w => string.Equals(w.Path, p.Path, StringComparison.OrdinalIgnoreCase)).Select(w => w.App).FirstOrDefault(y => y != null) ?? Wins.Match(new Win { Path = p.Path, Title = p.Name }); string name = a != null ? a.Name : p.Name;
            FrameworkElement face = Look.Icon("bell", 18); if (a != null) { var i = Look.Pic(a, 24); face = i; if (a.Icon == null) Icons.Load(new[] { a }, 120, System.IO.Path.Combine(Log.Here, "아이콘.dat"), (q, im) => s.Win.Dispatcher.BeginInvoke(new Action(() => { q.Icon = im; i.Source = Look.Seen(q); })), null); }
            var sl = new Slide(name + " 소리", null, 32) { Value = p.Level, Moved = v => { x.Level = v; if (v > 0 && x.Muted) x.Muted = false; } }; var b = new Btn(name + " 소리 끄기", face, 10) { Width = 32, Height = 32, Margin = new Thickness(0, 0, 8, 0) }; Action dim = () => { bool m = x.Muted; b.Opacity = m ? 0.35 : 1; sl.Opacity = m ? 0.45 : 1; }; dim(); b.Click += (o, e) => { x.Muted = !x.Muted; dim(); }; b.ToolTip = null;
            var t = Look.Text(name, 12.5, false, Look.Ink); t.MaxWidth = 190; t.HorizontalAlignment = HorizontalAlignment.Left; t.Margin = new Thickness(13, 0, 0, 1); t.IsHitTestVisible = false; Action tone = () => { if (sl.Value > 62) t.SetResourceReference(TextBlock.ForegroundProperty, "on"); else t.Foreground = Look.Ink; }; tone(); sl.Moved += v => tone(); sl.Children.Add(t);
            DockPanel.SetDock(b, System.Windows.Controls.Dock.Left); var r = new DockPanel { Margin = new Thickness(0, 7, 0, 0) }; r.Children.Add(b); r.Children.Add(sl); mix.Children.Add(r);
        }
        if (ds.Count < 2) return; var g = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) }; foreach (var d in ds.Take(6)) { var x = d; var t = Look.Text(d.Name, 12.5, d.Now); t.MaxWidth = 140; if (d.Now) t.SetResourceReference(TextBlock.ForegroundProperty, "on"); var b = new Btn(d.Name + "로 듣기", t, 15, Look.Cell) { Height = 32, Pad = new Thickness(13, 0, 13, 0), Margin = new Thickness(0, 0, 6, 6), Lit = d.Now }; b.Click += (o, e) => { Sound.Use(x.Id); vo.Value = Math.Max(0, Sound.Level); Mix(); }; g.Children.Add(b); } mix.Children.Add(g);
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool LockWorkStation();
    static void Power()
    {
        offs.Children.Clear(); if (!off) return; Func<string, string, Action, Btn> mk = (icon, name, act) => { var t = Look.Text(name, 12.5); t.HorizontalAlignment = HorizontalAlignment.Center; var q = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; var i = Look.Icon(icon, 19); i.Margin = new Thickness(0, 0, 0, 5); q.Children.Add(i); q.Children.Add(t); var b = new Btn(name, q, 18, Look.Cell) { Height = 62 }; bool sure = icon == "lock" || icon == "moon"; b.Click += (o, e) => { if (!sure) { sure = true; t.Text = "한 번 더"; b.Hue = "red"; b.Lit = true; t.Foreground = Look.Snow; ((Panel)q).Children.RemoveAt(0); var w = Look.Icon(icon, 19, null, Look.Snow); w.Margin = new Thickness(0, 0, 0, 5); q.Children.Insert(0, w); return; } Hide(); act(); }; return b; };
        var g = Cols(6, mk("lock", "잠금", () => LockWorkStation()), mk("moon", "절전", () => System.Windows.Forms.Application.SetSuspendState(System.Windows.Forms.PowerState.Suspend, false, false)), mk("again", "다시 시작", () => Process.Start(new ProcessStartInfo("shutdown", "/r /t 0") { CreateNoWindow = true, UseShellExecute = false })), mk("power", "종료", () => Process.Start(new ProcessStartInfo("shutdown", "/s /t 0") { CreateNoWindow = true, UseShellExecute = false }))); g.Margin = new Thickness(0, 12, 0, 0); offs.Children.Add(g);
    }
}
