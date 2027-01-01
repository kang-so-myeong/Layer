using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

[StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; public int W { get { return R - L; } } public int H { get { return B - T; } } }
[StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
[StructLayout(LayoutKind.Sequential, Pack = 4)] struct PROPERTYKEY { public Guid G; public int P; }
[StructLayout(LayoutKind.Explicit, Size = 24)] struct PROPVARIANT { [FieldOffset(0)] public ushort T; [FieldOffset(8)] public IntPtr P; }
[ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IPropertyStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PROPERTYKEY k); [PreserveSig] int GetValue(ref PROPERTYKEY k, out PROPVARIANT v); }

static class Prop
{
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT v);
    [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, ref Guid iid, out IPropertyStore s);
    static Guid iid = typeof(IPropertyStore).GUID; static PROPERTYKEY aumid = new PROPERTYKEY { G = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), P = 5 };
    public static string Text(IPropertyStore s, PROPERTYKEY k) { PROPVARIANT v; if (s == null || s.GetValue(ref k, out v) != 0) return null; string t = v.T == 31 ? Marshal.PtrToStringUni(v.P) : null; PropVariantClear(ref v); return t; }
    public static string IdOf(IntPtr h) { IPropertyStore s; if (SHGetPropertyStoreForWindow(h, ref iid, out s) != 0) return null; try { return Text(s, aumid); } finally { Marshal.ReleaseComObject(s); } }
}

static class N
{
    public delegate bool EnumProc(IntPtr h, IntPtr l); public delegate void EventProc(IntPtr hook, uint ev, IntPtr h, int obj, int child, uint thread, uint time);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr p, EnumProc f, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint a, uint b, IntPtr mod, EventProc f, uint pid, uint tid, uint flags);
    [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern bool IsHungAppWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern bool ShowWindowAsync(IntPtr h, int c);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern void SwitchToThisWindow(IntPtr h, bool alt);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint c);
    [DllImport("user32.dll")] public static extern IntPtr GetAncestor(IntPtr h, uint c);
    [DllImport("user32.dll")] public static extern IntPtr GetLastActivePopup(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetDesktopWindow();
    [DllImport("user32.dll")] public static extern IntPtr GetShellWindow();
    [DllImport("user32.dll")] public static extern IntPtr MonitorFromWindow(IntPtr h, uint f);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] public static extern IntPtr GetLong(IntPtr h, int i);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")] public static extern IntPtr SetLong(IntPtr h, int i, IntPtr v);
    [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hh, uint f);
    [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassNameW(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowW(string c, string t);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowExW(IntPtr p, IntPtr a, string c, string t);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterWindowMessageW(string s);
    [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool DeregisterShellHookWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeoutW(IntPtr h, uint m, IntPtr w, IntPtr l, uint f, uint ms, out IntPtr r);
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int k);
    [DllImport("user32.dll")] public static extern void keybd_event(byte k, byte s, uint f, IntPtr x);
    [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, uint mod, uint vk);
    [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr h, int id);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool SystemParametersInfoW(uint a, uint n, StringBuilder s, uint f);
    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")] public static extern bool GetArea(uint a, uint n, ref RECT r, uint f);
    [DllImport("imm32.dll")] public static extern IntPtr ImmGetDefaultIMEWnd(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int a, out int v, int size);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int size);
    [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(uint a, bool i, uint pid);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageNameW(IntPtr h, uint f, StringBuilder s, ref int n);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetApplicationUserModelId(IntPtr h, ref int n, StringBuilder s);

    public static string Title(IntPtr h) { var s = new StringBuilder(300); GetWindowTextW(h, s, 300); return s.ToString(); }
    public static string Class(IntPtr h) { var s = new StringBuilder(120); GetClassNameW(h, s, 120); return s.ToString(); }
    public static string PathOf(uint pid) { var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null; try { var s = new StringBuilder(1024); int n = 1024; return QueryFullProcessImageNameW(p, 0, s, ref n) ? s.ToString() : null; } finally { CloseHandle(p); } }
    /// 스토어 앱의 이름표
    public static string PackOf(uint pid) { var p = OpenProcess(0x1000, false, pid); if (p == IntPtr.Zero) return null; try { var s = new StringBuilder(512); int n = 512; return GetApplicationUserModelId(p, ref n, s) == 0 ? s.ToString() : null; } finally { CloseHandle(p); } }
    static readonly Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public static string NameOf(string path)
    {
        string n; lock (names) if (names.TryGetValue(path, out n)) return n;
        try { n = FileVersionInfo.GetVersionInfo(path).FileDescription; } catch (Exception) { } if (string.IsNullOrWhiteSpace(n)) n = Path.GetFileNameWithoutExtension(path); n = n.Trim(); lock (names) names[path] = n; return n;
    }
    public static void Combo(params byte[] k) { foreach (var x in k) keybd_event(x, 0, 0, IntPtr.Zero); for (int i = k.Length - 1; i >= 0; i--) keybd_event(k[i], 0, 2, IntPtr.Zero); }
    public static void Open(string what, string args = "") { try { Process.Start(new ProcessStartInfo(what, args) { UseShellExecute = true }); } catch (Exception e) { Log.Add(e); } }
    public static bool Cloaked(IntPtr h) { int v; return DwmGetWindowAttribute(h, 14, out v, 4) == 0 && v != 0; }
}

static class Log
{
    public static readonly string Here = AppDomain.CurrentDomain.BaseDirectory;
    public static void Add(object e) { try { var f = Path.Combine(Here, "오류.txt"); if (File.Exists(f) && new FileInfo(f).Length > 300000) File.Delete(f); File.AppendAllText(f, DateTime.Now + "\r\n" + e + "\r\n\r\n"); } catch (Exception) { } }
}
