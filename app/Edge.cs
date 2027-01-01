using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

/// 화면 옆 손잡이를 누르면 나오는 패널: 자주 쓰는 앱과 복사한 것들
static class Edge
{
    static Surface hand, apps, clip; public static bool Open { get { return apps != null && apps.Shown; } } static DateTime opened; static bool Left { get { return Set.Pos == "오른쪽"; } }
    public static bool On { get { return Set.Get("엣지 패널", "켬") == "켬"; } }
    public static void Start()
    {
        hand = new Surface("Layer 손잡이") { Round = 3.5 }; var line = new Border { Background = Look.B(190, 255, 255, 255), CornerRadius = new CornerRadius(3) }; hand.Face.Child = line; hand.Win.Cursor = Cursors.Hand; hand.Win.MouseEnter += (s, e) => line.SetResourceReference(Border.BackgroundProperty, "ac"); hand.Win.MouseLeave += (s, e) => line.Background = Look.B(190, 255, 255, 255);
        double from = 0, top = 0; bool held = false, moved = false; hand.Win.MouseLeftButtonDown += (s, e) => { POINT p; N.GetCursorPos(out p); from = p.Y / Look.S; top = hand.Y; held = true; moved = false; hand.Win.CaptureMouse(); };
        hand.Win.MouseMove += (s, e) => { if (!held) return; POINT p; N.GetCursorPos(out p); double d = p.Y / Look.S - from; if (!moved && Math.Abs(d) < 6) return; moved = true; double y = Math.Max(30, Math.Min(Look.H - 180, top + d)); Set.Put("손잡이 높이", (int)(y * 100 / Look.H)); Spot(); };
        hand.Win.MouseLeftButtonUp += (s, e) => { if (!held) return; held = false; hand.Win.ReleaseMouseCapture(); if (moved) Set.Save(); else Toggle(); }; hand.Win.MouseRightButtonUp += (s, e) => Menu.Show(new List<Menu.Line> { new Menu.Line("엣지 패널 끄기 (꾸미기에서 다시 켜기)", () => { Set.Put("엣지 패널", "끔"); Set.Save(); }) }, null);
        apps = new Surface("Layer 엣지"); clip = new Surface("Layer 복사한 것들"); Spot();
    }
    public static void Spot() { if (hand == null) return; hand.Put(Left ? 1 : Look.W - 8, Look.H * Set.Num("손잡이 높이", 36, 3, 80) / 100.0, 7, 84); }

    public static void Toggle() { if (Open) Hide(); else Show(); }
    /// 패널은 초점을 가져가지 않으므로, 떠 있는 동안만 Esc 를 대신 받는다. 안 그러면 뒤에 있는 앱까지 Esc 가 눌린다
    static IntPtr ear; static bool esc, hasE, hasD; static int tries;
    public static void Esc(bool on) { if (on == esc) return; if (on) esc = N.RegisterHotKey(ear, 8, 0x4000, 0x1B); else { N.UnregisterHotKey(ear, 8); esc = false; } }
    public static void Key(long id) { if (id == 8) { if (Split.Active) Split.Cancel(); else Hide(); } else if (id == 9) Bar.Toggle(); else if (id == 7 && !Bar.Resting && !Wins.Full()) Toggle(); }
    /// Ctrl+Alt+E 는 엣지 패널, Ctrl+Alt+D 는 도크. 방금 꺼진 것이 아직 쥐고 있으면 조금 뒤에 다시 받는다
    public static void Keys(IntPtr h) { ear = h; if (!hasE) hasE = N.RegisterHotKey(h, 7, 0x4003, 0x45); if (!hasD) hasD = N.RegisterHotKey(h, 9, 0x4003, 0x44); if (hasE && hasD) return; if (++tries < 20) Program.Later(1000, () => Keys(h)); else Log.Add((hasE ? "Ctrl+Alt+D" : hasD ? "Ctrl+Alt+E" : "Ctrl+Alt+E, Ctrl+Alt+D") + " 는 다른 프로그램이 쓰는 중"); }
    public static void Hide() { if (!Open) return; Esc(false); apps.Show(false); clip.Show(false); }
    public static void Show()
    {
        Quick.Hide(); Style.Hide(); Preview.Hide(); double side = Left ? -130 : 130; apps.Dx = side; clip.Dx = side * 2.4; Apps(); Clips(); opened = DateTime.UtcNow; N.GetAsyncKeyState(1); N.GetAsyncKeyState(0x1B); clip.Show(true); apps.Show(true); Esc(true);
    }
    /// 다른 곳을 누르거나 Esc 를 누르면 닫는다
    public static void Watch(POINT p, bool full)
    {
        if (hand == null) return; hand.Show(On && !full && !Open && !Split.Active && Mode.Now != "게임"); if (!Open || (DateTime.UtcNow - opened).TotalMilliseconds < 250) return; if (full) { Hide(); return; }
        bool hit = (N.GetAsyncKeyState(1) & 0x8001) != 0, esc = (N.GetAsyncKeyState(0x1B) & 0x8001) != 0; if (Menu.Open) return; if (esc || hit && !apps.Has(p) && !clip.Has(p) && !Split.Active) Hide();
    }

    static void Apps()
    {
        var l = Bar.Kept("엣지"); var p = new StackPanel { Margin = new Thickness(0, 9, 0, 9) }; double c = Math.Min(50, (Look.H - 190) / (l.Count + 1) - 8);
        foreach (var i in l)
        {
            var a = i.A; var b = new Btn(a.Name, Bar.Plate(a, c), c * 0.31, null, Look.Touch) { Width = c, Height = c, Grow = 1.1, Margin = new Thickness(0, 4, 0, 4) }; ((FrameworkElement)b.Inside).HorizontalAlignment = HorizontalAlignment.Center; ((FrameworkElement)b.Inside).VerticalAlignment = VerticalAlignment.Center;
            b.Click += (s, e) => { Hide(); var w = Wins.Of(a); if (w != null) Wins.Go(w); else Wins.Open(a); }; var x = i; b.Right = e => Menu.Show(new List<Menu.Line> { new Menu.Line(a.Name + " 빼기", () => { l.Remove(x); Bar.Save(); if (Open) Apps(); }) }, null); Split.From(b, a, () => true); p.Children.Add(b);
            if (a.Icon == null) Bar.Icon(a, () => b.Inside = Bar.Plate(a, c));
        }
        var plus = Look.Text("+", 22, false, Look.Soft); plus.HorizontalAlignment = HorizontalAlignment.Center; plus.Margin = new Thickness(0, -3, 0, 0); var add = new Btn("앱 넣기", plus, 17, Look.Cell) { Width = 34, Height = 34, Margin = new Thickness(0, 5, 0, 5) }; add.Click += (s, e) => Menu.Show(Bar.Choices("엣지").Take(14).Select(a => new Menu.Line(a.Name, () => { Bar.Keep("엣지", a, true); if (Open) Apps(); })).ToList(), null); p.Children.Add(add);
        var tip = Look.Text("끌어서\n화면 나누기", 11, false, Look.Soft); tip.TextAlignment = TextAlignment.Center; tip.HorizontalAlignment = HorizontalAlignment.Center; tip.Margin = new Thickness(0, 3, 0, 0); p.Children.Add(tip);
        apps.Face.Child = p; double w1 = 82, h = Look.Need(p, w1 - 2, 2000).Height + 2; apps.Put(Left ? 10 : Look.W - w1 - 10, (Look.H - 60 - h) / 2, w1, h);
    }

    // 복사한 것들. 메모리에만 두고 파일로 남기지 않는다
    class Cut { public string Text; public BitmapSource Pic, Small; } static readonly List<Cut> cuts = new List<Cut>(); static bool own;
    static void Clips()
    {
        var head = new DockPanel { Margin = new Thickness(5, 0, 0, 5) }; if (cuts.Count > 0) { var t = Look.Text("모두 지우기", 12); t.SetResourceReference(TextBlock.ForegroundProperty, "ac"); var b = new Btn("모두 지우기", t, 10) { Pad = new Thickness(7, 2, 7, 2) }; b.Click += (s, e) => { cuts.Clear(); Clips(); }; DockPanel.SetDock(b, Dock.Right); head.Children.Add(b); } head.Children.Add(Look.Text("복사한 것들", 13, true));
        var p = new StackPanel { Margin = new Thickness(11) }; p.Children.Add(head); double room = Look.H - 200; if (cuts.Count == 0) { var t = Look.Text("복사하면 여기에 모입니다", 13, false, Look.Soft); t.Margin = new Thickness(5, 8, 0, 8); p.Children.Add(t); }
        foreach (var c in cuts)
        {
            double h = c.Text != null ? 38 : 74; if ((room -= h + 6) < 0) break; var x = c; FrameworkElement face;
            if (c.Text != null) { string one = Regex.Replace(c.Text, @"\s+", " ").Trim(); var t = Look.Text(one.Length > 120 ? one.Substring(0, 120) : one, 13); face = t; if (Regex.IsMatch(one, "^#[0-9a-fA-F]{6}$")) { var dot = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Background = (Brush)new BrushConverter().ConvertFromString(one), BorderThickness = new Thickness(1), BorderBrush = Look.Line }; face = Look.Row(9, dot, t); } }
            else face = new Border { CornerRadius = new CornerRadius(9), Background = new ImageBrush(c.Small) { Stretch = Stretch.UniformToFill }, Margin = new Thickness(-7, 5, -7, 5) };
            var b = new Btn(c.Text != null ? "붙여 넣기" : "그림 붙여 넣기", face, 14, Look.Cell) { Height = h, Margin = new Thickness(0, 6, 0, 0), Pad = new Thickness(12, 0, 12, 0) }; b.Click += (s, e) => Paste(x); b.Right = e => Menu.Show(new List<Menu.Line> { new Menu.Line("지우기", () => { cuts.Remove(x); if (Open) Clips(); }) }, null); p.Children.Add(b);
        }
        clip.Face.Child = p; double w = 244, hh = Look.Need(p, w - 2, 2000).Height + 2; clip.Put(Left ? 100 : Look.W - w - 100, (Look.H - 60 - hh) / 2, w, hh);
    }
    [DllImport("user32.dll")] static extern bool AddClipboardFormatListener(IntPtr h); public static void Listen(IntPtr h) { AddClipboardFormatListener(h); }
    /// 무언가 복사됐을 때. 비밀번호 앱처럼 기록하지 말라고 표시한 것은 담지 않는다
    public static void Copied(int again = 0)
    {
        if (own) { own = false; return; } if (!On) return; try
        {
            var d = Clipboard.GetDataObject(); if (d == null) return; var f = d.GetFormats(false); if (f.Contains("ExcludeClipboardContentFromMonitorProcessing") || f.Contains("Clipboard Viewer Ignore")) return; if (f.Contains("CanIncludeInClipboardHistory")) { var m = d.GetData("CanIncludeInClipboardHistory") as System.IO.Stream; if (m == null || m.ReadByte() == 0) return; }
            Cut c = null; if (d.GetDataPresent(DataFormats.UnicodeText)) { var t = d.GetData(DataFormats.UnicodeText) as string; if (string.IsNullOrWhiteSpace(t) || t.Length > 200000) return; cuts.RemoveAll(x => x.Text == t); c = new Cut { Text = t }; }
            else if (Clipboard.ContainsImage()) { var i = Clipboard.GetImage(); if (i == null) return; var full = new WriteableBitmap(new FormatConvertedBitmap(i, PixelFormats.Bgr32, null, 0)); full.Freeze(); double k = Math.Min(1, 480.0 / full.PixelWidth); var small = new WriteableBitmap(new TransformedBitmap(full, new ScaleTransform(k, k))); small.Freeze(); c = new Cut { Pic = full, Small = small }; foreach (var old in cuts.Where(x => x.Pic != null).Skip(2).ToList()) cuts.Remove(old); }
            if (c == null) return; cuts.Insert(0, c); if (cuts.Count > 12) cuts.RemoveAt(12); if (Open) Clips();
        }
        catch (Exception) { if (again < 10) Program.Later(150, () => Copied(again + 1)); }
    }
    /// 커서가 있던 앱에 붙여 넣는다. 패널은 초점을 가져가지 않아서 커서가 그대로 있다
    static void Paste(Cut c)
    {
        Hide(); Put(c, 0); } static void Put(Cut c, int n) { try { own = true; if (c.Text != null) Clipboard.SetDataObject(c.Text, true); else Clipboard.SetImage(c.Pic); } catch (Exception) { own = false; if (n < 5) Program.Later(80, () => Put(c, n + 1)); return; }
        cuts.Remove(c); cuts.Insert(0, c); Program.Later(90, () => { own = false; N.Combo(0x11, 0x56); });
    }
}

/// 앱을 끌어다 화면 왼쪽이나 오른쪽에 놓기
static class Split
{
    static Surface ghost, zone; static DispatcherTimer t; static App app; public static bool Active; static bool cancel; public static void Cancel() { cancel = true; } static string at = ""; static double size = 54;
    public static void From(Btn b, App a, Func<bool> ok)
    {
        Point from = new Point(); bool down = false; b.PreviewMouseLeftButtonDown += (s, e) => { from = e.GetPosition(b); down = true; }; b.PreviewMouseLeftButtonUp += (s, e) => down = false; b.PreviewMouseMove += (s, e) => { if (!down || e.LeftButton != MouseButtonState.Pressed || !ok()) return; var p = e.GetPosition(b); if (Math.Abs(p.X - from.X) + Math.Abs(p.Y - from.Y) < 12) return; down = false; if (b.IsMouseCaptured) b.ReleaseMouseCapture(); Begin(a); };
    }
    public static void Begin(App a)
    {
        if (Active) return; if (ghost == null) { ghost = new Surface("Layer 끌기") { Round = 18 }; zone = new Surface("Layer 놓을 자리") { Fill = true }; t = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(12) }; t.Tick += (s, e) => Tick(); }
        app = a; Active = true; at = ""; var i = Look.Pic(a, 38); i.HorizontalAlignment = HorizontalAlignment.Center; i.VerticalAlignment = VerticalAlignment.Center; ghost.Face.Child = i; Edge.Hide(); Edge.Esc(true); cancel = false; Preview.Hide(); Tick(); ghost.Show(true); t.Start();
    }
    static void Tick()
    {
        POINT p; N.GetCursorPos(out p); double x = p.X / Look.S, y = p.Y / Look.S; bool down = (N.GetAsyncKeyState(1) & 0x8000) != 0, esc = cancel || (N.GetAsyncKeyState(0x1B) & 0x8000) != 0; if (down && !esc)
        {
            ghost.Put(x - size / 2, y - size / 2, size, size); string now = y > Look.H - 90 && !Bar.Side ? "" : x < Look.W * 0.38 ? "왼쪽" : x > Look.W * 0.62 ? "오른쪽" : ""; if (now != at) { at = now; if (now != "") { var a = System.Windows.Forms.Screen.PrimaryScreen.WorkingArea; double w = a.Width / Look.S / 2 - 9, l = a.Left / Look.S; zone.Put(now == "왼쪽" ? l + 6 : l + a.Width / Look.S / 2 + 3, a.Top / Look.S + 6, w, a.Height / Look.S - 12); ghost.Draw(); } zone.Show(now != ""); } return;
        }
        t.Stop(); ghost.Show(false); zone.Show(false); Active = false; Edge.Esc(false); if (esc) return; if (at != "") Wins.Beside(app, at == "왼쪽"); else if (y < Look.H - 90 || Bar.Side) { var w = Wins.Of(app); if (w != null) Wins.Go(w); else Wins.Open(app); }
    }
}
