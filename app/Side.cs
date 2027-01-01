using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

/// 마우스 옆 버튼 하나로 바로 뒤의 창을 앞으로 꺼낸다. 다시 누르면 보던 창으로 돌아온다.
/// 고른 버튼의 신호만 여기서 멈추고, 나머지 마우스 신호는 그대로 넘긴다. 게임이나 영상이 화면을 꽉 채우면 고른 버튼도 돌려준다.
static class Side
{
    public const string Key = "옆 버튼";
    /// 앞(앞으로 가기 버튼), 뒤(뒤로 가기 버튼), 끔
    public static string Pick { get { var v = Set.Get(Key, "끔"); return v == "앞" || v == "뒤" ? v : "끔"; } }

    delegate IntPtr Proc(int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern IntPtr SetWindowsHookExW(int id, Proc f, IntPtr mod, uint thread);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h, int code, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] static extern bool PostThreadMessageW(uint thread, uint m, IntPtr w, IntPtr l);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    static uint thread; static volatile int want; static bool held; static Win gone;

    /// 설정대로 켜거나 끈다. 끄면 마우스 신호를 아예 듣지 않는다
    public static void Apply()
    {
        bool on = !Bar.Resting && Pick != "끔"; want = Pick == "뒤" ? 1 : 2;
        if (!on) { if (thread != 0) { PostThreadMessageW(thread, 0x12, IntPtr.Zero, IntPtr.Zero); thread = 0; } return; } if (thread != 0) return;
        var up = new ManualResetEventSlim(); var t = new Thread(() =>
        {
            thread = GetCurrentThreadId(); held = false; Proc f = Hear; var h = SetWindowsHookExW(14, f, GetModuleHandleW(null), 0); if (h == IntPtr.Zero) Log.Add("마우스 옆 버튼을 들을 수 없음"); up.Set();
            System.Windows.Forms.Application.Run(); UnhookWindowsHookEx(h); GC.KeepAlive(f);
        }) { IsBackground = true, Name = "옆 버튼", Priority = ThreadPriority.Highest }; t.Start(); up.Wait(1000);
    }
    static IntPtr Hear(int code, IntPtr w, IntPtr l)
    {
        int m = (int)w; if (code == 0 && (m == 0x20B || m == 0x20C) && Marshal.ReadInt32(l, 8) >> 16 == want)
        {
            if (m == 0x20B && !Wins.Full()) { held = true; Program.Ui(Next); return new IntPtr(1); } if (m == 0x20C && held) { held = false; return new IntPtr(1); }
        }
        return CallNextHookEx(IntPtr.Zero, code, w, l);
    }
    /// 맨 앞 창 a 와 바로 뒤 창 b. 항상 위에 뜨는 창과 다른 모니터의 창은 빼고 센다
    static void Two(out Win a, out Win b)
    {
        var l = Wins.Stack().Where(w => N.IsWindowVisible(w.H) && !N.IsIconic(w.H) && !N.Cloaked(w.H) && (N.GetLong(w.H, -20).ToInt64() & 8) == 0).ToList(); var f = N.GetAncestor(N.GetForegroundWindow(), 3); var x = a = l.FirstOrDefault(w => w.H == f) ?? l.FirstOrDefault(); b = null; if (x == null) return;
        var screen = N.MonitorFromWindow(x.H, 2); b = l.SkipWhile(w => w != x).Skip(1).FirstOrDefault(w => N.MonitorFromWindow(w.H, 2) == screen);
    }
    /// 바로 뒤의 창을 앞으로. 뒤에 다른 창이 없으면 최소화해서 바탕화면을 보여 주고, 다시 누르면 되돌린다
    static void Next()
    {
        Win a, b; Two(out a, out b); if (b != null) Desk.Raise(b); else if (a != null) { gone = a; N.ShowWindowAsync(a.H, 6); } else if (gone != null && N.IsWindow(gone.H) && N.IsIconic(gone.H)) { N.ShowWindow(gone.H, 9); Desk.Raise(gone); gone = null; }
    }
}
