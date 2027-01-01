using System;
using System.Diagnostics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

/// 잠금을 풀거나 컴퓨터를 켰을 때 별빛을 뚫고 화면이 나온다. 쓰던 화면은 한 장 찍어 메모리에만 두고, 끝나면 버린다
static class Intro
{
    class Warp : ShaderEffect
    {
        static readonly PixelShader code = Load(); static PixelShader Load() { var p = new PixelShader(); using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("warp.ps")) p.SetStreamSource(s); p.ShaderRenderMode = ShaderRenderMode.HardwareOnly; p.Freeze(); return p; }
        public static readonly DependencyProperty InputP = RegisterPixelShaderSamplerProperty("Input", typeof(Warp), 0), DeskP = RegisterPixelShaderSamplerProperty("Desk", typeof(Warp), 1, SamplingMode.Bilinear);
        public static readonly DependencyProperty TP = DependencyProperty.Register("T", typeof(double), typeof(Warp), new UIPropertyMetadata(0.0, PixelShaderConstantCallback(0))), AspP = DependencyProperty.Register("Asp", typeof(double), typeof(Warp), new UIPropertyMetadata(1.78, PixelShaderConstantCallback(1)));
        public Warp() { PixelShader = code; UpdateShaderValue(InputP); UpdateShaderValue(DeskP); UpdateShaderValue(TP); UpdateShaderValue(AspP); }
    }
    [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint a); [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
    [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleBitmap(IntPtr dc, int w, int h); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc); [DllImport("gdi32.dll")] static extern bool BitBlt(IntPtr d, int x, int y, int w, int h, IntPtr s, int sx, int sy, int op);

    const double Shoot = 0.30, Break = 0.74, Dock = 1.0, Last = 1.5;      // 찍기, 뚫기 직전, 도크가 올라올 때, 끝
    static Window win; static Warp fx; static Stopwatch clock = new Stopwatch(); static double skip; static bool shot, have; static DispatcherTimer late; static int frames; static double worst, before;
    /// 효과가 도는 동안 도크와 손잡이는 숨어 있는다
    public static bool Busy; public static bool On { get { return Set.Get("켜질 때", "워프") == "워프"; } }

    /// 잠글 때 미리 만들어 둔다. 보이지 않게 가려 두므로 Layer 가 멈춰도 화면을 막지 않는다
    public static void Prepare()
    {
        if (win != null || !On || !RenderCapability.IsPixelShaderVersionSupported(3, 0) || RenderCapability.Tier >> 16 < 2) return; fx = new Warp(); fx.SetValue(Warp.AspP, Look.W / Look.H);
        win = new Window { Title = "Layer 켜질 때", WindowStyle = WindowStyle.None, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, ShowActivated = false, Topmost = true, Background = Brushes.Black, WindowStartupLocation = WindowStartupLocation.Manual, Left = 0, Top = 0, Width = Look.W, Height = Look.H, Content = new Rectangle { Fill = Brushes.Black, Effect = fx } };
        var h = new WindowInteropHelper(win).EnsureHandle(); N.SetLong(h, -20, new IntPtr(N.GetLong(h, -20).ToInt64() | 0x08000080)); SetWindowDisplayAffinity(h, 0x11); Cloak(true); win.MouseDown += (s, e) => End(); win.Show();
    }
    static void Cloak(bool on) { int v = on ? 1 : 0; N.DwmSetWindowAttribute(new WindowInteropHelper(win).Handle, 13, ref v, 4); }
    public static void Play(bool force = false)
    {
        if (clock.IsRunning || !On && !force || !force && Wins.Full()) { if (!clock.IsRunning) Drop(); return; } string was = Set.Get("켜질 때", "워프"); if (force) Set.Put("켜질 때", "워프"); Prepare(); if (force) Set.Put("켜질 때", was); if (win == null) return;
        Busy = true; foreach (var s in Surface.All) s.Vanish(); skip = 0; shot = have = false; frames = 0; worst = before = 0; fx.SetValue(Warp.TP, 0.0); N.SetWindowPos(new WindowInteropHelper(win).Handle, new IntPtr(-1), 0, 0, (int)(Look.W * Look.S), (int)(Look.H * Look.S), 0x10); Cloak(false);
        clock.Restart(); CompositionTarget.Rendering += Tick; late = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromSeconds(4) }; late.Tick += (s, e) => End(); late.Start();
    }
    static void Tick(object o, EventArgs e)
    {
        double now = clock.Elapsed.TotalSeconds, t = now - skip; frames++; if (before > 0) worst = Math.Max(worst, now - before); before = now; if (!shot && t > Shoot) { shot = true; Take(); } if (!have && t > Break) { skip += t - Break; t = Break; if (skip > 1.5) { End(); return; } }
        if (t > Dock && Busy) { Busy = false; Bar.Greet(); } if (t > Last) { if (Set.Get("효과 기록", "0") == "1") Log.Add(string.Format("효과 {0}장, 1초에 {1:0}장, 가장 긴 사이 {2:0}ms, 기다림 {3:0}ms", frames, frames / now, worst * 1000, skip * 1000)); End(); return; } fx.SetValue(Warp.TP, t);
    }
    static void Take()
    {
        int w = (int)Math.Round(Look.W * Look.S), h = (int)Math.Round(Look.H * Look.S); var me = win; var ui = win.Dispatcher;
        Task.Run(() =>
        {
            BitmapSource b = null; IntPtr s = GetDC(IntPtr.Zero), d = CreateCompatibleDC(s), m = CreateCompatibleBitmap(s, w, h), old = SelectObject(d, m); try { if (BitBlt(d, 0, 0, w, h, s, 0, 0, 0xCC0020)) { SelectObject(d, old); b = Imaging.CreateBitmapSourceFromHBitmap(m, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()); b = new WriteableBitmap(new FormatConvertedBitmap(b, PixelFormats.Bgr32, null, 0)); b.Freeze(); } } catch (Exception x) { Log.Add(x); } finally { DeleteObject(m); DeleteDC(d); ReleaseDC(IntPtr.Zero, s); }
            ui.BeginInvoke(new Action(() => { if (win != me) return; if (b == null) { End(); return; } var i = new ImageBrush(b) { Stretch = Stretch.Fill }; i.Freeze(); fx.SetValue(Warp.DeskP, i); have = true; SetWindowDisplayAffinity(new WindowInteropHelper(win).Handle, 0); }));
        });
    }
    static void End() { if (late != null) late.Stop(); late = null; CompositionTarget.Rendering -= Tick; clock.Reset(); Busy = false; Drop(); }
    static void Drop() { if (win == null) return; var w = win; win = null; fx = null; w.Close(); }
}
