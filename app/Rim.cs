using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

/// 화면 가장자리의 보이지 않는 얇은 띠. 짧게 누르면 반응하고, 끌거나 길게 누르거나 휠을 굴리면 뒤에 있는 창에 넘긴다 (스크롤 막대가 가장자리에 붙어 있을 때가 많다)
static class Rim
{
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int x, int y, int data, IntPtr extra);
    public static Surface Make(string name, Action<POINT> click, Action menu = null)
    {
        var s = new Surface(name) { Round = 0, Bare = true }; s.Face.BorderThickness = new Thickness(0); s.Face.Background = Look.B(1, 0, 0, 0); POINT at = new POINT(); bool down = false; DateTime last = DateTime.MinValue;
        var hold = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(350) }; var back = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        back.Tick += (o, e) => { if ((N.GetAsyncKeyState(1) & 0x8000) != 0 || (DateTime.UtcNow - last).TotalMilliseconds < 600) return; back.Stop(); Through(s, false); };
        Action<uint, int> pass = (flag, data) => { last = DateTime.UtcNow; Through(s, true); back.Start(); mouse_event(flag, 0, 0, data, IntPtr.Zero); };
        Action drop = () => { down = false; hold.Stop(); if (s.Win.IsMouseCaptured) s.Win.ReleaseMouseCapture(); }; Action give = () => { if (!down) return; drop(); pass(2, 0); };
        hold.Tick += (o, e) => give(); s.Win.MouseLeftButtonDown += (o, e) => { if (e.ClickCount == 2) return; N.GetCursorPos(out at); down = true; s.Win.CaptureMouse(); hold.Start(); };
        s.Win.MouseMove += (o, e) => { if (!down) return; POINT p; N.GetCursorPos(out p); if (Math.Abs(p.X - at.X) + Math.Abs(p.Y - at.Y) > 5 * Look.S) give(); };
        s.Win.MouseLeftButtonUp += (o, e) => { if (!down) return; drop(); click(at); }; s.Win.MouseWheel += (o, e) => { e.Handled = true; pass(0x800, e.Delta); }; if (menu != null) s.Win.MouseRightButtonUp += (o, e) => menu();
        return s;
    }
    static void Through(Surface s, bool on) { long ex = N.GetLong(s.Handle, -20).ToInt64(); N.SetLong(s.Handle, -20, new IntPtr(on ? ex | 0x20 : ex & ~0x20L)); }
}
