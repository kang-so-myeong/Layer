using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

/// 원래 작업 표시줄을 숨기고 되돌린다. 윈도우 파일이나 다른 프로그램은 건드리지 않고, 창을 숨기기만 한다.
static class Taskbar
{
    [StructLayout(LayoutKind.Sequential)] struct BAR { public int Size; public IntPtr H; public uint Msg, Edge; public RECT R; public IntPtr L; }
    [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(uint m, ref BAR b);
    static readonly string note = Path.Combine(Log.Here, "원래 작업 표시줄.txt"); public static bool Hidden, Peeking, WasAuto;
    public static IntPtr Tray { get { IntPtr h = IntPtr.Zero; uint pid; while ((h = N.FindWindowExW(IntPtr.Zero, h, "Shell_TrayWnd", null)) != IntPtr.Zero) { N.GetWindowThreadProcessId(h, out pid); var p = N.PathOf(pid); if (p != null && p.EndsWith("\\explorer.exe", StringComparison.OrdinalIgnoreCase)) return h; } return IntPtr.Zero; } }
    static BAR New(IntPtr h) { var b = new BAR { H = h }; b.Size = Marshal.SizeOf(typeof(BAR)); return b; }
    /// 윈도우 설정의 "작업 표시줄 자동으로 숨기기"
    public static bool AutoHide { get { var b = New(Tray); return ((int)SHAppBarMessage(4, ref b) & 1) != 0; } set { var b = New(Tray); b.L = new IntPtr(value ? 1 : 0); SHAppBarMessage(10, ref b); } }

    public static void Hide()
    {
        if (!File.Exists(note)) File.WriteAllText(note, AutoHide ? "자동 숨김" : "늘 보임"); WasAuto = File.ReadAllText(note).Contains("자동"); if (!AutoHide) AutoHide = true;      // 자리를 비워 주게 한다
        N.ShowWindow(Tray, 0); Hidden = true;
    }
    /// 탐색기가 다시 꺼내 놓았으면 도로 숨긴다
    public static void Keep() { if (!Hidden || Peeking) return; var t = Tray; if (t != IntPtr.Zero && N.IsWindowVisible(t)) N.ShowWindow(t, 0); }
    public static void Back()
    {
        Hidden = Peeking = false; var t = Tray; if (t != IntPtr.Zero) N.ShowWindow(t, 8); try { if (File.Exists(note)) { bool was = File.ReadAllText(note).Contains("자동"); if (AutoHide != was) AutoHide = was; File.Delete(note); } } catch (Exception e) { Log.Add(e); }
    }
    public static void Peek(bool on) { Peeking = on; if (on) { N.ShowWindow(Tray, 5); N.SetForegroundWindow(Tray); } else Keep(); }

    /// Layer 가 어떻게 꺼지든 작업 표시줄을 되돌리는 지킴이
    public static void Guard(int pid) { try { Process.GetProcessById(pid).WaitForExit(); } catch (Exception) { } if (File.Exists(note)) Back(); }
    static Process guard;
    public static void StartGuard() { if (guard != null && !guard.HasExited) return; guard = Process.Start(new ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "--guard " + Process.GetCurrentProcess().Id) { UseShellExecute = false }); }

    static IntPtr mine; static string held;
    /// "항상 보이기"일 때 다른 창이 도크를 가리지 않게 자리를 잡는다
    public static void Hold(IntPtr h, string pos, int thick)
    {
        string want = thick > 0 ? pos + thick : null; if (want == held) return; if (held != null) { var d = New(mine); SHAppBarMessage(1, ref d); } held = want; if (want == null) return;
        mine = h; var b = New(h); b.Msg = 0x8001; SHAppBarMessage(0, ref b); var s = System.Windows.Forms.Screen.PrimaryScreen.Bounds; b.R = new RECT { L = s.Left, T = s.Top, R = s.Right, B = s.Bottom };
        if (pos == "왼쪽") { b.Edge = 0; b.R.R = b.R.L + thick; } else if (pos == "오른쪽") { b.Edge = 2; b.R.L = b.R.R - thick; } else { b.Edge = 3; b.R.T = b.R.B - thick; } SHAppBarMessage(3, ref b);
    }
}
