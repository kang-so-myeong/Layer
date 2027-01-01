using System;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

[assembly: AssemblyTitle("Layer")]
[assembly: AssemblyProduct("Layer")]
[assembly: AssemblyVersion("1.2.0.0")]

static class Program
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run"; static Dispatcher ui; static HwndSource ear; static bool leaving;
    [STAThread]
    static void Main(string[] args)
    {
        if (args.Length == 2 && args[0] == "--guard") { Taskbar.Guard(int.Parse(args[1])); return; }
        bool mine; var one = new Mutex(true, "Layer.One", out mine); var key = new EventWaitHandle(false, EventResetMode.AutoReset, "Layer.Key"); var open = new EventWaitHandle(false, EventResetMode.AutoReset, "Layer.Open"); var quit = new EventWaitHandle(false, EventResetMode.AutoReset, "Layer.Quit");
        if (args.Contains("--quit")) { if (!mine) quit.Set(); return; } if (args.Contains("--key")) Hotkey.Shed(); if (!mine) { if (args.Contains("--key")) key.Set(); else open.Set(); return; }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; ui = app.Dispatcher; app.DispatcherUnhandledException += (s, e) => { Log.Add(e.Exception); e.Handled = true; }; AppDomain.CurrentDomain.UnhandledException += (s, e) => { Log.Add(e.ExceptionObject); Taskbar.Back(); };
        Wait(key, Hotkey.Started); Wait(open, () => Rest(false)); Wait(quit, Quit); app.SessionEnding += (s, e) => { Mode.End(); Taskbar.Back(); };
        app.Startup += (s, e) => Begin(args.Contains("--auto")); app.Run(); GC.KeepAlive(one);
    }
    [System.Runtime.InteropServices.DllImport("wtsapi32.dll")] static extern bool WTSRegisterSessionNotification(IntPtr h, int all);
    static void Wait(WaitHandle h, Action a) { ThreadPool.RegisterWaitForSingleObject(h, (o, t) => ui.BeginInvoke(a), null, -1, false); }
    static void Begin(bool auto)
    {
        Set.Load(); Look.Measure(); Look.Theme(); Mode.Load(); Listen(); WTSRegisterSessionNotification(ear.Handle, 0); if (auto) Intro.Busy = true; Bar.Start(); Edge.Start(); Edge.Listen(ear.Handle); Edge.Keys(ear.Handle); Wins.Start(ui); Desk.Start(); Side.Apply(); Taskbar.StartGuard(); Taskbar.Hide(); Bar.Arrange(); Hotkey.Prepare(); Hotkey.Hit += () => ui.BeginInvoke(new Action(() => Rest(!Bar.Resting))); Hotkey.Start(); if (auto) { Intro.Busy = false; Intro.Play(); }
        if (Set.First) { Set.Put("자리", "아래"); Set.Put("도크", Taskbar.WasAuto ? "숨기" : "항상"); Set.Save(); Bar.Arrange(); Toast.Say(Hotkey.Keys + " 을 누르면 원래 작업 표시줄로 돌아갑니다", 6); }
    }
    static uint made, hook;
    static void Listen()
    {
        ear = new HwndSource(new HwndSourceParameters("Layer 듣기") { Width = 0, Height = 0, WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 }); made = N.RegisterWindowMessageW("TaskbarCreated"); hook = N.RegisterWindowMessageW("SHELLHOOK"); N.RegisterShellHookWindow(ear.Handle);
        ear.AddHook((IntPtr h, int m, IntPtr w, IntPtr l, ref bool done) => { if (m == (int)hook) { if (w.ToInt64() == 0x8006) Wins.Flash(l); } else if (m == 0x31D) Later(60, () => Edge.Copied()); else if (m == 0x2B1) { if (w.ToInt64() == 7) Intro.Prepare(); else if (w.ToInt64() == 8) Intro.Play(); } else if (m == 0x312) Edge.Key(w.ToInt64()); else if (m == (int)made) { if (!Bar.Resting) Later(1200, () => { if (!Bar.Resting) Taskbar.Hide(); Bar.Arrange(); }); } else if (m == 0x7E) Later(500, () => { Look.Measure(); Bar.Screen(); }); return IntPtr.Zero; });
    }
    public static void Ui(Action a) { ui.BeginInvoke(a); }
    public static void Later(int ms, Action a) { var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += (s, e) => { t.Stop(); a(); }; t.Start(); }

    /// 쉬기: 도크를 치우고 원래 작업 표시줄을 꺼낸다. 프로그램은 남아서 단축키를 기다린다
    public static void Rest(bool on)
    {
        if (on == Bar.Resting) return; if (on) { Bar.Rest(true); Taskbar.Back(); } else { Taskbar.StartGuard(); Taskbar.Hide(); Bar.Rest(false); } Side.Apply();
    }
    public static void Quit() { if (leaving) return; leaving = true; Mode.End(); Bar.Rest(true); Taskbar.Back(); Wins.Stop(); N.DeregisterShellHookWindow(ear.Handle); Later(250, () => Application.Current.Shutdown()); }
    public static bool Auto
    {
        get { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("Layer") != null; }
        set { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey)) if (value) k.SetValue("Layer", "\"" + Assembly.GetExecutingAssembly().Location + "\" --auto"); else k.DeleteValue("Layer", false); }
    }
}
