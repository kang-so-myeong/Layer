using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

/// 오른쪽 클릭 메뉴
static class Menu
{
    public class Line { public string Text; public Action Do; public Line(string t, Action d) { Text = t; Do = d; } }
    static Surface s; public static bool Open { get { return s != null && s.Shown; } }
    public static void Hide() { if (s != null) s.Show(false); }
    public static void Show(List<Line> lines, FrameworkElement at)
    {
        if (s == null) s = new Surface("Layer 메뉴", true) { Round = 18, Dy = 10, Lost = Hide }; double w = 190; var p = new StackPanel { Margin = new Thickness(6) };
        foreach (var l in lines)
        {
            if (l == null) { p.Children.Add(new Border { Height = 1, Background = Look.Rule, Margin = new Thickness(10, 5, 10, 5) }); continue; } var t = Look.Text(l.Text, 13); t.MaxWidth = 270; var b = new Btn(l.Text, t, 12) { Height = 34, Pad = new Thickness(12, 0, 12, 0) }; var x = l; b.Click += (o, e) => { Hide(); x.Do(); }; p.Children.Add(b); t.Measure(new Size(270, 40)); w = Math.Max(w, t.DesiredSize.Width + 40);
        }
        s.Face.Child = p; p.Measure(new Size(w, 2000)); double h = p.DesiredSize.Height + 2; Place(s, at, w, h); s.Show(true);
    }
    /// 도크 아이콘 옆, 아니면 마우스 옆
    public static void Place(Surface s, FrameworkElement at, double w, double h)
    {
        double x, y; if (at != null) { var c = at.PointToScreen(new Point(at.ActualWidth / 2, at.ActualHeight / 2)); x = c.X / Look.S; y = c.Y / Look.S; } else { POINT p; N.GetCursorPos(out p); x = p.X / Look.S; y = p.Y / Look.S; }
        bool dock = Bar.Side && at != null && Window.GetWindow(at) == Bar.Dock.Win; if (dock) { x = Set.Pos == "왼쪽" ? Bar.Dock.X + Bar.Dock.Width + 8 : Bar.Dock.X - w - 8; y -= h / 2; } else { x -= w / 2; y = (at != null ? Window.GetWindow(at) == Bar.Dock.Win ? Bar.Dock.Y : Bar.Sys.Y : y) - h - 8; } s.Put(Math.Max(8, Math.Min(Look.W - w - 8, x)), Math.Max(8, Math.Min(Look.H - h - 8, y)), w, h);
    }
}

/// 이름표와, 열린 창의 작은 화면
static class Preview
{
    [StructLayout(LayoutKind.Sequential)] struct THUMB { public int Flags; public RECT Dst, Src; public byte Alpha; public int Visible, Client; }
    [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr dst, IntPtr src, out IntPtr t); [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr t); [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr t, ref THUMB p); [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr t, out POINT s);
    static Surface tip, s; static readonly List<IntPtr> live = new List<IntPtr>(); static DispatcherTimer wait, bye; static Action next; static FrameworkElement at;
    public static bool Open { get { return s != null && s.Shown; } } public static bool Has(POINT p) { return Open && s.Has(p); }
    static void Init()
    {
        if (tip != null) return; tip = new Surface("Layer 이름") { Round = 12, Dy = 6 }; s = new Surface("Layer 미리 보기") { Round = 20, Dy = 10 }; wait = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(380) }; wait.Tick += (o, e) => { wait.Stop(); if (next != null) next(); }; bye = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(260) };
        bye.Tick += (o, e) => { POINT p; N.GetCursorPos(out p); if (Open && s.Has(p)) return; bye.Stop(); Close(); }; s.Win.MouseLeave += (o, e) => { bye.Stop(); bye.Start(); };
    }
    public static void Over(FrameworkElement b, string name, List<Win> w)
    {
        Init(); if (Menu.Open) return; bye.Stop(); at = b; if (w != null && w.Count > 0) { var l = w.Take(6).ToList(); next = () => { tip.Show(false); Show(l); }; if (Open) next(); else { Tip(name); wait.Stop(); wait.Start(); } } else { if (Open) Close(); wait.Stop(); Tip(name); }
    }
    public static void Leave() { if (tip == null) return; tip.Show(false); wait.Stop(); if (Open) { bye.Stop(); bye.Start(); } }
    public static void Hide() { if (tip == null) return; wait.Stop(); bye.Stop(); tip.Show(false); Close(); }
    static void Drop() { foreach (var t in live) DwmUnregisterThumbnail(t); live.Clear(); }
    static void Close() { Drop(); s.Show(false); }
    static void Tip(string name) { var t = Look.Text(name, 13, true); t.Margin = new Thickness(13, 0, 13, 1); t.MaxWidth = 320; tip.Face.Child = t; t.Measure(new Size(400, 40)); Menu.Place(tip, at, t.DesiredSize.Width + 3, 32); tip.Show(true); }

    static void Show(List<Win> wins)
    {
        Drop(); bool col = Bar.Side; double tw = Math.Min(208, (Look.W - 60) / wins.Count - 16), th = tw * 0.6, cw = tw + 12, ch = th + 42; if (col) { double most = (Look.H - 120) / wins.Count; if (ch > most) { ch = most; th = ch - 42; tw = th / 0.6; cw = tw + 12; } } var p = new StackPanel { Orientation = col ? Orientation.Vertical : Orientation.Horizontal, Margin = new Thickness(5) }; var spots = new List<Rect>(); int n = 0;
        foreach (var w in wins)
        {
            var x = w; var name = Look.Text(w.Title, 12.5, true); var shut = new Btn("닫기", Look.Icon("x", 12), 12) { Width = 26, Height = 26 }; shut.Click += (o, e) => { Wins.Shut(x); Hide(); }; DockPanel.SetDock(shut, System.Windows.Controls.Dock.Right); var head = new DockPanel { Height = 30, Margin = new Thickness(8, 0, 2, 0) }; head.Children.Add(shut); head.Children.Add(name);
            var body = new StackPanel(); body.Children.Add(head); body.Children.Add(new Border { Height = th }); var b = new Btn(w.Title, body, 15, null, Look.Hover) { Width = cw, Height = ch }; b.Click += (o, e) => { Wins.Go(x); Hide(); }; b.PreviewMouseDown += (o, e) => { if (e.ChangedButton == MouseButton.Middle) { Wins.Shut(x); Hide(); } }; p.Children.Add(b);
            spots.Add(new Rect(6 + (col ? 0 : n * cw) + 6, 6 + (col ? n * ch : 0) + 32, tw, th)); n++;
        }
        s.Face.Child = p; Menu.Place(s, at, (col ? cw : cw * n) + 12, (col ? ch * n : ch) + 12); s.Show(true); IntPtr dst = Glass.Ok ? s.Under.Handle : s.Handle;
        for (int i = 0; i < wins.Count; i++)
        {
            IntPtr t; POINT q; if (DwmRegisterThumbnail(dst, wins[i].H, out t) != 0) continue; live.Add(t); DwmQueryThumbnailSourceSize(t, out q); if (q.X <= 0 || q.Y <= 0) continue; var r = spots[i]; double k = Math.Min(r.Width / q.X, r.Height / q.Y), ww = q.X * k, hh = q.Y * k, l = (r.X + (r.Width - ww) / 2) * Look.S, tt = (r.Y + (r.Height - hh) / 2) * Look.S;
            var pr = new THUMB { Flags = 1 | 4 | 8, Alpha = 255, Visible = 1, Dst = new RECT { L = (int)l, T = (int)tt, R = (int)(l + ww * Look.S), B = (int)(tt + hh * Look.S) } }; DwmUpdateThumbnailProperties(t, ref pr);
        }
    }
}

/// 잠깐 떴다 사라지는 한 줄
static class Toast
{
    static Surface s; static DispatcherTimer t;
    public static void Say(string text, double sec = 2.2)
    {
        if (s == null) { s = new Surface("Layer 알림") { Round = 22, Dy = 14 }; t = new DispatcherTimer(); t.Tick += (o, e) => { t.Stop(); s.Show(false); }; } var x = Look.Text(text, 14, true); x.Margin = new Thickness(20, 0, 20, 1); s.Face.Child = x; x.Measure(new Size(900, 50)); double w = x.DesiredSize.Width + 4; s.Put((Look.W - w) / 2, Look.H - 140, w, 44); s.Show(true); t.Stop(); t.Interval = TimeSpan.FromSeconds(sec); t.Start();
    }
}
