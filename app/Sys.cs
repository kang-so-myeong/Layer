using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Windows.Media.Control;

/// 오른쪽 아래: 숨은 아이콘, 한/영, 시계, 상태
static class SysBar
{
    static TextBlock time, han; static Btn quick, clock; static Surface s; static string look = ""; public static int Volume = -1; public static bool Muted; static int beat;
    public static void Build(Surface x)
    {
        s = x; time = Look.Text("", 14, true); han = Look.Text("가", 14, true); var up = new Btn("숨은 아이콘 보기", Mid(Look.Icon("up", 16)), 19) { Width = 32, Height = 38 }; up.Click += (o, e) => Bar.Peek(); Bar.Tip(up, () => "숨은 아이콘 (원래 작업 표시줄 잠깐 보기)");
        var ime = new Btn("한영 전환", Mid(han), 19) { Width = 34, Height = 38 }; ime.Click += (o, e) => N.Combo(0x15); Bar.Tip(ime, () => "한/영");
        clock = new Btn("시계와 알림", Mid(time), 19) { Height = 38, Pad = new Thickness(11, 0, 11, 0) }; clock.Click += (o, e) => { Quick.Hide(); N.Combo(0x5B, 0x4E); }; clock.Right = e => Menu.Show(new System.Collections.Generic.List<Menu.Line> { new Menu.Line("알림과 달력", () => N.Combo(0x5B, 0x4E)), new Menu.Line("알림 설정", () => N.Open("ms-settings:notifications")), new Menu.Line("시간 설정", () => N.Open("ms-settings:dateandtime")) }, clock); Bar.Tip(clock, () => DateTime.Now.ToString("M월 d일 dddd", new System.Globalization.CultureInfo("ko-KR")));
        quick = new Btn("빠른 설정", null, 19) { Height = 38, Pad = new Thickness(12, 0, 12, 0) }; quick.Click += (o, e) => Quick.Toggle(); quick.Right = e => Menu.Show(Bar.DockMenu(), quick); var row = Look.Row(2, up, ime, clock, quick); row.Margin = new Thickness(4, 0, 4, 0); row.VerticalAlignment = VerticalAlignment.Center; s.Face.Child = row;
        Tick(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) }; t.Tick += (o, e) => Tick(); t.Start(); new Thread(Ime) { IsBackground = true, Name = "ime" }.Start();
    }
    static FrameworkElement Mid(FrameworkElement e) { e.HorizontalAlignment = HorizontalAlignment.Center; e.VerticalAlignment = VerticalAlignment.Center; return e; }
    static void Tick()
    {
        string now = DateTime.Now.ToString("H:mm"); bool wide = time.Text.Length != now.Length; if (time.Text != now) time.Text = now; if (!Bar.Resting && beat++ % 4 == 0) Status(); if (wide) Fit();
    }
    public static void Status()
    {
        Task.Run(() => { var n = Gear.Line(); bool plug; int b = Gear.Battery(out plug), v = -1; bool m = false; try { v = Sound.Level; m = Sound.Muted; } catch (Exception) { } s.Win.Dispatcher.BeginInvoke(new Action(() => { Volume = v; Muted = m; Paint(n, b, plug); })); });
    }
    static void Paint(Gear.Net n, int bat, bool plug)
    {
        string key = (n.Name == null ? "0" : n.Wifi ? "w" : "e") + (Muted || Volume == 0) + bat + plug; if (key == look) return; look = key; var row = Look.Row(9, Look.Icon(n.Name == null ? "nonet" : n.Wifi ? "wifi" : "wire", 18), Look.Icon(Muted || Volume == 0 ? "mute" : "vol", 18)); if (bat >= 0) { var x = Battery(bat, plug); x.Margin = new Thickness(9, 0, 0, 0); row.Children.Add(x); } row.VerticalAlignment = VerticalAlignment.Center; quick.Inside = row; Fit();
    }
    /// 배터리는 남은 만큼 채워 그린다
    public static FrameworkElement Battery(int v, bool plug)
    {
        var c = new Canvas { Width = 31, Height = 15 }; var body = new Border { Width = 28, Height = 15, CornerRadius = new CornerRadius(5), Background = Look.Dim }; var fill = new Rectangle { Width = 28 * Math.Max(0.08, v / 100.0), Height = 15, Clip = null }; bool low = v <= 20 && !plug, charge = plug && v < 100; if (charge) fill.Fill = Look.B(255, 46, 139, 79); else fill.SetResourceReference(Shape.FillProperty, low ? "red" : "ac"); var g = new Grid { Width = 28, Height = 15, Clip = new RectangleGeometry(new Rect(0, 0, 28, 15), 5, 5) }; fill.HorizontalAlignment = HorizontalAlignment.Left; g.Children.Add(body); g.Children.Add(fill);
        var t = Look.Text(v.ToString(), 10.5, true, charge ? Look.Snow : Look.Ink); if (v >= 45 && !charge) t.SetResourceReference(TextBlock.ForegroundProperty, "on"); t.FontWeight = FontWeights.Bold; t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, -1, 0, 0); g.Children.Add(t); c.Children.Add(g); var tip = new Border { Width = 2, Height = 6, CornerRadius = new CornerRadius(1), Background = Look.Dim }; Canvas.SetLeft(tip, 29); Canvas.SetTop(tip, 4.5); c.Children.Add(tip); return c;
    }
    static void Fit() { double w = Look.Need((FrameworkElement)s.Face.Child, 900, 60).Width + 2; if (Math.Abs(w - s.Width) < 0.5) return; s.Width = w; if (Bar.Dock.Width > 0) Bar.Arrange(); }
    public static void Wheel(int d) { int v = Math.Max(0, Math.Min(100, Sound.Level + (d > 0 ? 2 : -2))); Sound.Level = v; if (d > 0 && Sound.Muted) Sound.Muted = false; Volume = v; if (!Quick.Open) Toast.Say("소리 " + v, 0.9); Status(); }

    static void Ime()
    {
        string last = ""; while (true)
        {
            Thread.Sleep(Bar.Resting ? 2000 : 250); try
            {
                var h = N.GetForegroundWindow(); var i = h == IntPtr.Zero ? h : N.ImmGetDefaultIMEWnd(h); IntPtr r; if (i == IntPtr.Zero || N.SendMessageTimeoutW(i, 0x283, new IntPtr(1), IntPtr.Zero, 2, 60, out r) == IntPtr.Zero) continue;
                string now = (r.ToInt64() & 1) != 0 ? "가" : "A"; if (now != last) { last = now; s.Win.Dispatcher.BeginInvoke(new Action(() => han.Text = now)); }
            }
            catch (Exception) { }
        }
    }
}

/// 왼쪽 아래: 지금 나오는 음악이나 영상
static class NowBar
{
    static Surface s; static GlobalSystemMediaTransportControlsSessionManager man; static GlobalSystemMediaTransportControlsSession cur; static string key = ""; static Btn play; static TextBlock a, b; static Border art; public static bool Song; public static bool Any { get { return Song || Mode.Now == "공부"; } } static string title = "", by = ""; static bool playing; static DateTime wheel; static double drawn;
    public static async void Build(Surface x)
    {
        s = x; a = Look.Text("", 13, true); b = Look.Text("", 12, false, Look.Soft); a.MaxWidth = b.MaxWidth = 150; art = new Border { Width = 36, Height = 36, CornerRadius = new CornerRadius(18) }; play = new Btn("재생 또는 멈춤", art, 18) { Width = 36, Height = 36 }; play.Click += async (o, e) => { try { if (cur != null) await cur.TryTogglePlayPauseAsync(); } catch (Exception) { } };
        var t = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; t.Children.Add(a); t.Children.Add(b); var go = new Btn("듣고 있는 앱 열기", t, 14, null, Look.Touch) { Pad = new Thickness(4, 2, 6, 2) }; go.Click += (o, e) => { if (Mode.Now == "공부") { Mode.Hold(); Render(); } else OpenApp(); }; var sec = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) }; sec.Tick += (o, e) => { if (Mode.Now == "공부" && !Bar.Resting) { a.Text = "공부 " + Mode.Clock; if (Mode.Held) b.Text = "멈춤"; } }; sec.Start(); var row = Look.Row(6, play, go); row.Margin = new Thickness(5, 0, 12, 0); row.VerticalAlignment = VerticalAlignment.Center; s.Face.Child = row;
        s.Win.PreviewMouseWheel += async (o, e) => { if (cur == null || (DateTime.UtcNow - wheel).TotalMilliseconds < 500) return; wheel = DateTime.UtcNow; try { if (e.Delta < 0) await cur.TrySkipNextAsync(); else await cur.TrySkipPreviousAsync(); } catch (Exception) { } };
        try { man = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync(); } catch (Exception e) { Log.Add(e); return; } var k = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) }; k.Tick += (o, e) => { if (!Bar.Resting) Look_(); }; k.Start(); Look_();
    }
    static void OpenApp() { if (cur == null) return; string id = cur.SourceAppUserModelId ?? ""; var w = Wins.All.FirstOrDefault(x => x.Id == id) ?? Wins.All.FirstOrDefault(x => x.App != null && (x.App.Id == id || x.Path.EndsWith("\\" + id, StringComparison.OrdinalIgnoreCase))) ?? Wins.All.FirstOrDefault(x => x.Title.Contains(a.Text)); if (w != null) Wins.Go(w); }
    static async void Look_()
    {
        try
        {
            cur = man.GetCurrentSession(); if (cur == null) { if (Song) { Song = false; key = ""; Render(); } return; } var p = await cur.TryGetMediaPropertiesAsync(); var st = cur.GetPlaybackInfo().PlaybackStatus; bool on = st == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing; if (p == null || string.IsNullOrWhiteSpace(p.Title)) { Song = false; Render(); return; }
            string k = p.Title + "|" + p.Artist; bool song = k != key; if (!song && on == playing && Song) return; key = k; playing = on; title = p.Title; by = string.IsNullOrWhiteSpace(p.Artist) ? (on ? "재생 중" : "멈춤") : p.Artist;
            if (song) { art.Background = null; art.SetResourceReference(Border.BackgroundProperty, "ac"); if (p.Thumbnail != null) try { using (var r = await p.Thumbnail.OpenReadAsync()) { var m = new MemoryStream(); await r.AsStreamForRead().CopyToAsync(m); m.Position = 0; var i = new BitmapImage(); i.BeginInit(); i.CacheOption = BitmapCacheOption.OnLoad; i.DecodePixelWidth = 120; i.StreamSource = m; i.EndInit(); i.Freeze(); art.Background = new ImageBrush(i) { Stretch = Stretch.UniformToFill }; } } catch (Exception) { } }
            Song = true; Render();
        }
        catch (Exception) { }
    }
    /// 공부 중이면 시간을 크게, 음악은 아래 줄에
    public static void Render()
    {
        if (s == null || art == null) return; try
        {
            bool study = Mode.Now == "공부", on = Song ? playing : !Mode.Held; if (!Song) { art.Background = null; art.SetResourceReference(Border.BackgroundProperty, "ac"); } a.Text = study ? "공부 " + Mode.Clock : title; b.Text = study ? (Mode.Held ? "멈춤" : Song ? title : "알림 꺼짐") : by; a.MinWidth = study ? 92 : 0;
            bool pic = art.Background is ImageBrush; art.Child = new Border { CornerRadius = new CornerRadius(18), Background = pic ? Look.B(90, 0, 0, 0) : Look.Touch, Child = Look.Icon(!Song ? "clk" : on ? "pause" : "play", 17, pic ? null : "on", Look.Snow) }; s.Width = Look.Need((FrameworkElement)s.Face.Child, 600, 60).Width + 2; if (s.Width != drawn) { drawn = s.Width; Bar.Arrange(); } Bar.Again();
        }
        catch (Exception) { }
    }
}
