using System;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using WF = System.Windows.Forms;

/// Ctrl+Alt+L 로 켜고, 켜져 있으면 원래 작업 표시줄과 번갈아 바꾼다.
/// 꺼져 있을 때는 시작 메뉴의 바로 가기가 단축키를 대신 받는다. 윈도우가 3초쯤 걸려서, 켜져 있는 동안은 직접 본다 (Dejavu 와 같은 방법)
static class Hotkey
{
    public const string Keys = "Ctrl+Alt+L"; const double Echo = 12; public static event Action Hit; static volatile bool on; static double calm; static double Now { get { return Environment.TickCount / 1000.0; } }
    static string Link { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Layer.lnk"); } } static string Exe { get { return Assembly.GetExecutingAssembly().Location; } }
    static dynamic Entry() { dynamic sh = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell")); return sh.CreateShortcut(Link); }
    /// 바로 가기를 만들거나, 폴더가 옮겨졌으면 따라가게 고친다
    public static void Prepare()
    {
        try
        {
            if (File.Exists(Link)) { dynamic o = Entry(); on = true; if (string.Equals((string)o.TargetPath, Exe, StringComparison.OrdinalIgnoreCase)) return; }
            else { bool free = N.RegisterHotKey(IntPtr.Zero, 1, 0x4003, 0x4C); if (free) N.UnregisterHotKey(IntPtr.Zero, 1); else { Log.Add(Keys + " 는 다른 프로그램이 쓰는 중"); return; } }
            dynamic l = Entry(); l.TargetPath = Exe; l.Arguments = "--key"; l.WorkingDirectory = Path.GetDirectoryName(Exe); l.Description = "도크와 빠른 설정"; l.Hotkey = "CTRL+ALT+L"; l.Save(); on = true;
        }
        catch (Exception e) { Log.Add(e); }
    }
    public static void Shed() { var w = new WF.NativeWindow(); w.CreateHandle(new WF.CreateParams()); w.DestroyHandle(); }
    static bool Down(int k) { return (N.GetAsyncKeyState(k) & 0x8000) != 0; }
    public static void Start()
    {
        calm = Now + Echo; new Thread(() => { bool all = false; while (true) { Thread.Sleep(20); if (!on) { Thread.Sleep(300); continue; } bool c = Down(0x11), a = Down(0x12), l = Down(0x4C); if (c && a && l && !Down(0x10) && !Down(0x5B)) all = true; else if (all && !c && !a && !l) { all = false; calm = Now + Echo; if (Hit != null) Hit(); } } }) { IsBackground = true, Name = "hotkey" }.Start();
    }
    public static void Started() { if (Now < calm) { calm = Now + Echo; return; } if (Hit != null) Hit(); }
}
