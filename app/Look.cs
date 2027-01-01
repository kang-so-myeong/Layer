using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using IOPath = System.IO.Path;

/// 꾸미기 값. 설정.txt 에 그대로 적힌다
static class Set
{
    static readonly string file = IOPath.Combine(Log.Here, "설정.txt"); static readonly Dictionary<string, string> d = new Dictionary<string, string>();
    public static bool First;
    public static void Load() { try { foreach (var l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) d[l.Substring(0, i).Trim()] = l.Substring(i + 1).Trim(); } } catch (Exception) { First = true; } }
    public static void Save() { try { File.WriteAllLines(file, d.Select(p => p.Key + "=" + p.Value)); } catch (Exception e) { Log.Add(e); } }
    public static string Get(string k, string other) { string v; return d.TryGetValue(k, out v) ? v : other; }
    public static int Num(string k, int other, int min, int max) { int n; return Math.Max(min, Math.Min(max, int.TryParse(Get(k, ""), out n) ? n : other)); }
    public static void Put(string k, object v) { d[k] = v.ToString(); }
    public static string Pos { get { var p = Get("자리", "아래"); return p == "왼쪽" || p == "오른쪽" ? p : "아래"; } }
    public static int Size { get { return Num("아이콘 크기", 44, 32, 60); } }
    public static int Glass { get { return Num("유리 진하기", 70, 30, 100); } }
    public static int Round { get { return Num("모서리", 26, 4, 34); } }
    public static string Shape { get { return Get("아이콘 모양", "원래대로"); } }
    public static string Color { get { return Get("색", "배경"); } }
    public static bool Always { get { return Way == "항상"; } }
    /// 도크를 언제 보일지: 직접(화면 맨 아래를 누르거나 단축키로 올리고 내리기), 숨기(창이 가리면 저절로), 항상
    public static string Way { get { var w = Get("도크", "직접"); return w == "숨기" || w == "항상" ? w : "직접"; } } public static bool Own { get { return Way == "직접"; } }
    public static bool Down { get { return Own && Get("도크 내림", "0") == "1"; } }
}

static class Look
{
    public static double S = 1, W, H;      // 배율, 화면 크기(논리 픽셀)
    public static readonly FontFamily Font = new FontFamily("Noto Sans KR, Malgun Gothic");
    public static Color Tint, Accent; public static event Action Changed;
    public static Brush B(byte a, byte r, byte g, byte b) { var x = new SolidColorBrush(Color.FromArgb(a, r, g, b)); x.Freeze(); return x; }
    public static readonly Brush White = B(255, 255, 255, 255), Soft = B(178, 255, 255, 255), Cell = B(26, 255, 255, 255), Hover = B(40, 255, 255, 255), Line = B(30, 255, 255, 255), Well = B(60, 0, 0, 0), Touch = B(1, 0, 0, 0);
    // 이름, 강조색, 강조색 위 글자, 유리 색
    public static readonly string[][] Themes = { new[] { "새벽", "#A9BFFF", "#101B3D", "#141A32" }, new[] { "노을", "#FFB59A", "#43161A", "#2E162A" }, new[] { "바다", "#93E2D4", "#06302E", "#0A262E" }, new[] { "벚꽃", "#FFB3CC", "#431428", "#2C1624" }, new[] { "먹", "#E6E7EA", "#17181B", "#18191C" } };
    static Color C(string s) { return (Color)ColorConverter.ConvertFromString(s); }
    public static void Theme()
    {
        string ac, on, ti; var t = Themes.FirstOrDefault(x => x[0] == Set.Color); if (t != null) { ac = t[1]; on = t[2]; ti = t[3]; } else Wall.Colors(out ac, out on, out ti);
        var r = Application.Current.Resources; Accent = C(ac); r["ac"] = new SolidColorBrush(Accent); r["on"] = new SolidColorBrush(C(on)); Tint = C(ti); if (Changed != null) Changed();
    }
    public static Color Paint { get { var a = Glass.Ok ? Set.Glass / 100.0 : Math.Max(0.93, Set.Glass / 100.0); return Color.FromArgb((byte)(a * 255), Tint.R, Tint.G, Tint.B); } }
    public static void Measure() { using (var g = System.Drawing.Graphics.FromHwnd(IntPtr.Zero)) S = g.DpiX / 96.0; var b = System.Windows.Forms.Screen.PrimaryScreen.Bounds; W = b.Width / S; H = b.Height / S; }

    public static TextBlock Text(string s, double size, bool bold = false, Brush c = null) { return new TextBlock { Text = s, FontFamily = Font, FontSize = size, Foreground = c ?? White, FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis }; }
    public static readonly Dictionary<string, string> P = new Dictionary<string, string> {
        {"wifi","M2 9a15 15 0 0 1 20 0M5.5 12.8a10 10 0 0 1 13 0M9 16.4a5 5 0 0 1 6 0M12 20h.01"},{"bt","M7 7l10 10-5 4V3l5 4L7 17"},{"bell","M6 16V11a6 6 0 0 1 12 0v5l2 2H4zM10 21h4"},{"moon","M20 14A8.5 8.5 0 1 1 10 4a7 7 0 0 0 10 10z"},
        {"sun","M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8M12 2v2M12 20v2M2 12h2M20 12h2M5 5l1.4 1.4M17.6 17.6L19 19M5 19l1.4-1.4M17.6 6.4L19 5"},{"vol","M4 9v6h4l5 4V5L8 9zM16.5 8.500a5 5 0 0 1 0 7M19 6a9 9 0 0 1 0 12"},{"mute","M4 9v6h4l5 4V5L8 9zM17 9.500l5 5M22 9.500l-5 5"},
        {"mic","M12 3a3 3 0 0 0-3 3v5a3 3 0 0 0 6 0V6a3 3 0 0 0-3-3M5.5 11a6.500 6.500 0 0 0 13 0M12 17.500V21"},{"shot","M4 8V4h4M16 4h4v4M20 16v4h-4M8 20H4v-4M9 12h6M12 9v6"},{"wire","M5 4h14v9H5zM12 13v4M5 20h14M12 17h.01"},{"nonet","M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M6 6l12 12"},
        {"home","M4 11l8-7 8 7v9H4z"},{"book","M12 6c-3-2-6-2-9-1v14c3-1 6-1 9 1 3-2 6-2 9-1V5c-3-1-6-1-9 1zM12 6v14"},{"pad","M7 8h10a5 5 0 0 1 4 8c-1 2-3 2-4 0l-1-1H8l-1 1c-1 2-3 2-4 0a5 5 0 0 1 4-8zM8 10.500v3M6.500 12h3M16 11.500h.01M17.500 13h.01"},{"clk","M12 3a9 9 0 1 0 0 18 9 9 0 0 0 0-18M12 7v5l3 2"},{"down","M6 9l6 6 6-6"},{"up","M6 15l6-6 6 6"},{"x","M6 6l12 12M18 6L6 18"},{"play","M8 5l11 7-11 7z"},{"pause","M8 5v14M16 5v14"},{"note","M9 18V5l11-2v13M9 18a3 3 0 1 1-6 0 3 3 0 0 1 6 0M20 16a3 3 0 1 1-6 0 3 3 0 0 1 6 0"},
        {"power","M12 3v8M7 6a8 8 0 1 0 10 0"},{"gear","M4 7h9M17 7h3M4 17h3M11 17h9M15 5a2 2 0 1 0 0 4 2 2 0 0 0 0-4M9 15a2 2 0 1 0 0 4 2 2 0 0 0 0-4"},{"brush","M4 20c4 0 5-1 5-3.500a2.500 2.500 0 0 0-5 0C4 18 4 19 4 20M9.500 14.500L19 4l1 1-9.500 11"},{"lock","M6 11h12v9H6zM8.500 11V8a3.500 3.500 0 0 1 7 0v3"},{"again","M20 5v5h-5M19.500 10A8 8 0 1 0 20 14"},{"bolt","M13 3L6 13h5l-1 8 7-10h-5z"} };
    /// 24칸짜리 선 그림
    public static FrameworkElement Icon(string n, double size, string res = null, Brush b = null) { var p = new System.Windows.Shapes.Path { Data = Geometry.Parse(P[n]), StrokeThickness = 1.9, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round }; if (res != null) p.SetResourceReference(Shape.StrokeProperty, res); else p.Stroke = b ?? White; var c = new Canvas { Width = 24, Height = 24 }; c.Children.Add(p); return new Viewbox { Width = size, Height = size, Child = c, IsHitTestVisible = false }; }
    public static Image Pic(App a, double size) { var i = new Image { Width = size, Height = size, Stretch = Stretch.Uniform, IsHitTestVisible = false, Source = a.Icon }; RenderOptions.SetBitmapScalingMode(i, BitmapScalingMode.HighQuality); return i; }
    static readonly Dictionary<ImageSource, bool> pale = new Dictionary<ImageSource, bool>();
    /// 흰 판 위에서 안 보이는 하얀 아이콘인가
    public static bool Pale(App a)
    {
        var b = a.Icon as System.Windows.Media.Imaging.BitmapSource; bool v; if (b == null) return false; if (pale.TryGetValue(b, out v)) return v; int w = b.PixelWidth, h = b.PixelHeight; var p = new byte[w * h * 4]; new System.Windows.Media.Imaging.FormatConvertedBitmap(b, PixelFormats.Bgra32, null, 0).CopyPixels(p, w * 4, 0); double sum = 0, n = 0, dark = 0;
        for (int i = 0; i < p.Length; i += 4) if (p[i + 3] > 100) { double l = (p[i] * 0.11 + p[i + 1] * 0.59 + p[i + 2] * 0.3) / 255; sum += l; n++; if (l < 0.6) dark++; } return pale[b] = n > 0 && sum / n > 0.85 && dark / n < 0.06;
    }
    static readonly IEasingFunction ease = new CubicEase { EasingMode = EasingMode.EaseOut };
    public static void Move(IAnimatable o, DependencyProperty p, double to, int ms) { o.BeginAnimation(p, new DoubleAnimation(to, TimeSpan.FromMilliseconds(ms)) { EasingFunction = ease }); }
    /// 숨어 있는 창에서도 크기를 새로 잰다
    public static Size Need(FrameworkElement e, double w, double h) { Stale(e); e.Measure(new Size(w, h)); return e.DesiredSize; }
    static void Stale(DependencyObject o) { var u = o as UIElement; if (u != null) u.InvalidateMeasure(); int n = VisualTreeHelper.GetChildrenCount(o); for (int i = 0; i < n; i++) Stale(VisualTreeHelper.GetChild(o, i)); }
    public static StackPanel Row(double gap, params UIElement[] e) { var s = new StackPanel { Orientation = Orientation.Horizontal }; foreach (FrameworkElement x in e) { if (s.Children.Count > 0) x.Margin = new Thickness(gap, x.Margin.Top, x.Margin.Right, x.Margin.Bottom); s.Children.Add(x); } return s; }
}

/// 둥근 단추. 누르면 살짝 작아진다
class Btn : Button
{
    readonly Border back; readonly ScaleTransform sc = new ScaleTransform(1, 1); Brush normal, hover; string res; public double Grow = 1; public Action<MouseButtonEventArgs> Right;
    public Btn(string name, UIElement inside, double radius = 14, Brush bg = null, Brush over = null)
    {
        AutomationProperties.SetName(this, name); Focusable = false; normal = bg ?? Look.Touch; hover = over ?? Look.Hover; back = new Border { CornerRadius = new CornerRadius(radius), Background = normal, Child = inside };
        var t = new ControlTemplate(typeof(Button)); t.VisualTree = new FrameworkElementFactory(typeof(ContentPresenter)); Template = t; Content = back; HorizontalContentAlignment = HorizontalAlignment.Stretch; RenderTransform = sc; RenderTransformOrigin = new Point(0.5, 0.5);
        MouseEnter += (s, e) => { Paint(); Size(Grow); }; MouseLeave += (s, e) => { Paint(); Size(1); }; PreviewMouseLeftButtonDown += (s, e) => Size(0.95); PreviewMouseLeftButtonUp += (s, e) => Size(IsMouseOver ? Grow : 1); MouseRightButtonUp += (s, e) => { if (Right != null) { Right(e); e.Handled = true; } };
    }
    void Size(double v) { Look.Move(sc, ScaleTransform.ScaleXProperty, v, 130); Look.Move(sc, ScaleTransform.ScaleYProperty, v, 130); }
    void Paint() { if (res != null) back.SetResourceReference(Border.BackgroundProperty, res); else back.Background = IsMouseOver ? hover : normal; }
    /// 켜짐이면 강조색
    public bool Lit { set { res = value ? "ac" : null; Paint(); } }
    public UIElement Inside { get { return back.Child; } set { back.Child = value; } }
    public Thickness Pad { set { back.Padding = value; } }
}

/// 떠 있는 유리 한 장
class Surface
{
    public readonly Window Win; public readonly IntPtr Handle; public readonly Border Face; readonly Glass glass; readonly Glass.Piece piece; readonly Stopwatch clock = new Stopwatch();
    public double X, Y, Width, Height, Dx, Dy; public double? Round; public bool Fill, Bare; double t, from, to; bool moving; readonly bool focus; public Action Lost; public static readonly List<Surface> All = new List<Surface>();
    public bool Shown { get { return to > 0.5; } } public double Radius { get { return Math.Min(Round ?? Set.Round, Math.Min(Width, Height) / 2); } } public Glass Under { get { return glass; } }

    public Surface(string name, bool focus = false)
    {
        this.focus = focus; Face = new Border { BorderThickness = new Thickness(1), BorderBrush = Look.Line, Background = Look.Touch };
        Win = new Window { Title = name, WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, AllowsTransparency = true, Background = Brushes.Transparent, ShowInTaskbar = false, Topmost = true, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0, Width = 10, Height = 10, Content = Face, UseLayoutRounding = true };
        Handle = new WindowInteropHelper(Win).EnsureHandle(); long ex = N.GetLong(Handle, -20).ToInt64() | 0x80; if (!focus) ex |= 0x08000000; N.SetLong(Handle, -20, new IntPtr(ex));
        glass = new Glass(name + " 유리"); piece = glass.Add(); Win.Deactivated += (s, e) => { if (focus && Shown && Lost != null) Lost(); }; Win.Closing += (s, e) => e.Cancel = true; Look.Changed += Draw; All.Add(this);
    }
    public void Put(double x, double y, double w, double h) { X = x; Y = y; Width = w; Height = h; Draw(); }
    public void Show(bool on)
    {
        if (on == Shown && (on || !moving)) { return; } from = t; to = on ? 1 : 0; if (on) { Draw(); if (!Win.IsVisible) Win.Show(); Draw(); if (focus) { Win.Activate(); N.SetForegroundWindow(Handle); } }
        clock.Restart(); if (!moving) { moving = true; CompositionTarget.Rendering += Tick; }
    }
    void Tick(object s, EventArgs e) { double k = Math.Min(1, clock.ElapsedMilliseconds / (to > from ? 240.0 : 170.0)); t = from + (to - from) * (1 - Math.Pow(1 - k, 3)); Draw(); if (k < 1) return; moving = false; CompositionTarget.Rendering -= Tick; if (to == 0) { glass.Hide(); Win.Hide(); } }
    public void Draw()
    {
        if (Width <= 0) return; double r = Radius, sc = Look.S; int x = (int)Math.Round((X + Dx * (1 - t)) * sc), y = (int)Math.Round((Y + Dy * (1 - t)) * sc), w = (int)Math.Round(Width * sc), h = (int)Math.Round(Height * sc);
        Face.CornerRadius = new CornerRadius(r); Face.Opacity = t; if (!Glass.Ok && !Bare) Face.Background = new SolidColorBrush(Look.Paint);
        N.SetWindowPos(Handle, new IntPtr(-1), x, y, w, h, 0x10); if (!Bare && (t > 0 || to > 0)) { Glass.Set(piece, 0, 0, w, h, r * sc, t, Fill ? Color.FromArgb(96, Look.Accent.R, Look.Accent.G, Look.Accent.B) : Look.Paint); glass.Place(Handle, x, y, w, h); }
    }
    public bool Has(POINT p) { return Shown && p.X >= X * Look.S - 1 && p.X <= (X + Width) * Look.S + 1 && p.Y >= Y * Look.S - 1 && p.Y <= (Y + Height) * Look.S + 1; }
}

/// 배경 그림에서 어울리는 색 뽑기
static class Wall
{
    static string[] last;
    [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint f);
    public static void Forget() { last = null; }
    static System.Drawing.Bitmap Shot()
    {
        var p = N.FindWindowW("Progman", null); RECT r; if (p != IntPtr.Zero && N.GetWindowRect(p, out r) && r.W > 100) { var b = new System.Drawing.Bitmap(r.W, r.H); using (var g = System.Drawing.Graphics.FromImage(b)) { var dc = g.GetHdc(); bool ok = PrintWindow(p, dc, 2); g.ReleaseHdc(dc); if (ok) return b; } b.Dispose(); }
        var s = new System.Text.StringBuilder(600); N.SystemParametersInfoW(0x73, 600, s, 0); return s.Length > 0 && File.Exists(s.ToString()) ? new System.Drawing.Bitmap(s.ToString()) : null;
    }
    public static void Colors(out string ac, out string on, out string tint)
    {
        if (last == null)
        {
            last = new[] { Look.Themes[0][1], Look.Themes[0][2], Look.Themes[0][3] };
            try
            {
                using (var b = Shot()) if (b != null) using (var s = new System.Drawing.Bitmap(b, 64, 36))
                {
                    var sum = new double[24]; double all = 0; for (int y = 0; y < 36; y++) for (int x = 0; x < 64; x++) { var c = s.GetPixel(x, y); double sat = c.GetSaturation() * (1 - Math.Abs(2 * c.GetBrightness() - 1)); all += sat; sum[(int)(c.GetHue() / 15) % 24] += sat; }
                    int best = 0; double top = 0; for (int i = 0; i < 24; i++) { double v = sum[i] + 0.6 * (sum[(i + 1) % 24] + sum[(i + 23) % 24]); if (v > top) { top = v; best = i; } }
                    double h = best * 15 + 7.5; last = all / 2304 < 0.03 ? new[] { Look.Themes[4][1], Look.Themes[4][2], Look.Themes[4][3] } : new[] { Hsl(h, 0.9, 0.81), Hsl(h, 0.55, 0.14), Hsl(h, 0.38, 0.13) };
                }
            }
            catch (Exception e) { Log.Add(e); }
        }
        ac = last[0]; on = last[1]; tint = last[2];
    }
    static string Hsl(double h, double s, double l) { Func<double, int> f = n => { double k = (n + h / 30) % 12, a = s * Math.Min(l, 1 - l); return (int)Math.Round(255 * (l - a * Math.Max(-1, Math.Min(Math.Min(k - 3, 9 - k), 1)))); }; return string.Format("#{0:X2}{1:X2}{2:X2}", f(0), f(8), f(4)); }
}
