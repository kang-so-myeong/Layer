using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

/// 소리: 전체 크기, 앱마다 크기, 나가는 장치, 마이크
static class Sound
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("870af99c-171d-4f9e-af0d-e63df40c2bc9")] class Policy { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IMMDeviceCollection c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice d); }
    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection { [PreserveSig] int GetCount(out int n); [PreserveSig] int Item(int i, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int mode, out IPropertyStore s); [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id); [PreserveSig] int GetState(out int s); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        [PreserveSig] int A(IntPtr p); [PreserveSig] int B(IntPtr p); [PreserveSig] int C(out int n); [PreserveSig] int D(float v, ref Guid g); [PreserveSig] int SetMasterVolumeLevelScalar(float v, ref Guid g); [PreserveSig] int E(out float v);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float v); [PreserveSig] int F(int c, float v, ref Guid g); [PreserveSig] int G(int c, float v, ref Guid g); [PreserveSig] int H(int c, out float v); [PreserveSig] int I(int c, out float v);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2 { [PreserveSig] int A(IntPtr g, int f, out IntPtr o); [PreserveSig] int B(IntPtr g, int f, out IntPtr o); [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e); }
    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object s); }
    [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int s); [PreserveSig] int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string n); [PreserveSig] int C(IntPtr p, IntPtr g); [PreserveSig] int D(out IntPtr p); [PreserveSig] int E(IntPtr p, IntPtr g); [PreserveSig] int F(out Guid g); [PreserveSig] int G(ref Guid g, IntPtr e); [PreserveSig] int H(IntPtr n); [PreserveSig] int I(IntPtr n);
        [PreserveSig] int J(out IntPtr s); [PreserveSig] int K(out IntPtr s); [PreserveSig] int GetProcessId(out uint pid); [PreserveSig] int IsSystemSoundsSession();
    }
    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume { [PreserveSig] int SetMasterVolume(float v, ref Guid g); [PreserveSig] int GetMasterVolume(out float v); [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid g); [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m); }
    [ComImport, Guid("f8679f50-850a-41cf-9c72-430f290290c8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IPolicyConfig { [PreserveSig] int A(); [PreserveSig] int B(); [PreserveSig] int C(); [PreserveSig] int D(); [PreserveSig] int E(); [PreserveSig] int F(); [PreserveSig] int G(); [PreserveSig] int H(); [PreserveSig] int I(); [PreserveSig] int J(); [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, int role); }

    static readonly IMMDeviceEnumerator all = (IMMDeviceEnumerator)new Enumerator(); static Guid none = Guid.Empty, vol = typeof(IAudioEndpointVolume).GUID, man = typeof(IAudioSessionManager2).GUID;
    static T Get<T>(IMMDevice d, Guid id) where T : class { object o; return d != null && d.Activate(ref id, 23, IntPtr.Zero, out o) == 0 ? o as T : null; }
    static IMMDevice First(int flow) { IMMDevice d; return all.GetDefaultAudioEndpoint(flow, flow == 0 ? 1 : 2, out d) == 0 ? d : null; }
    static IAudioEndpointVolume V(int flow) { return Get<IAudioEndpointVolume>(First(flow), vol); }

    /// 0~100, 장치가 없으면 -1
    public static int Level { get { var v = V(0); float f; return v != null && v.GetMasterVolumeLevelScalar(out f) == 0 ? (int)Math.Round(f * 100) : -1; } set { var v = V(0); if (v != null) v.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(100, value)) / 100f, ref none); } }
    public static bool Muted { get { var v = V(0); bool m; return v != null && v.GetMute(out m) == 0 && m; } set { var v = V(0); if (v != null) v.SetMute(value, ref none); } }
    public static bool HasMic { get { return First(1) != null; } }
    public static bool MicMuted { get { var v = V(1); bool m; return v != null && v.GetMute(out m) == 0 && m; } set { var v = V(1); if (v != null) v.SetMute(value, ref none); } }

    public class Device { public string Id, Name; public bool Now; }
    static PROPERTYKEY nameKey = new PROPERTYKEY { G = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0"), P = 2 };   // "스피커", 괄호 속 제조사 이름 없이
    public static List<Device> Outputs()
    {
        var l = new List<Device>(); IMMDeviceCollection c; int n; string now = null; var m = First(0); if (m != null) m.GetId(out now); if (all.EnumAudioEndpoints(0, 1, out c) != 0 || c.GetCount(out n) != 0) return l;
        for (int i = 0; i < n; i++) { IMMDevice d; string id; IPropertyStore s; if (c.Item(i, out d) != 0 || d.GetId(out id) != 0) continue; string name = d.OpenPropertyStore(0, out s) == 0 ? Prop.Text(s, nameKey) : null; l.Add(new Device { Id = id, Name = name ?? "소리 장치", Now = id == now }); }
        return l;
    }
    public static bool Use(string id) { var p = (IPolicyConfig)new Policy(); bool ok = true; for (int r = 0; r < 3; r++) ok &= p.SetDefaultEndpoint(id, r) == 0; return ok; }

    /// 지금 소리를 낼 수 있는 앱. 같은 프로그램이 여러 줄로 나오지 않게 묶는다
    public class Player { public string Path, Name; public bool Active, System; internal List<ISimpleAudioVolumeBox> V = new List<ISimpleAudioVolumeBox>();
        public int Level { get { return V.Count == 0 ? 0 : V.Max(x => x.Level); } set { foreach (var x in V) x.Level = value; } } public bool Muted { get { return V.Count > 0 && V.All(x => x.Muted); } set { foreach (var x in V) x.Muted = value; } } }
    internal class ISimpleAudioVolumeBox { internal object O; public int Level { get { float f; ((ISimpleAudioVolume)O).GetMasterVolume(out f); return (int)Math.Round(f * 100); } set { ((ISimpleAudioVolume)O).SetMasterVolume(Math.Max(0, Math.Min(100, value)) / 100f, ref none); } } public bool Muted { get { bool m; ((ISimpleAudioVolume)O).GetMute(out m); return m; } set { ((ISimpleAudioVolume)O).SetMute(value, ref none); } } }
    public static List<Player> Players()
    {
        var l = new List<Player>(); var m = Get<IAudioSessionManager2>(First(0), man); IAudioSessionEnumerator e; int n; if (m == null || m.GetSessionEnumerator(out e) != 0 || e.GetCount(out n) != 0) return l;
        for (int i = 0; i < n; i++)
        {
            object o; int st; uint pid; if (e.GetSession(i, out o) != 0) continue; var c = o as IAudioSessionControl2; if (c == null || c.GetState(out st) != 0 || st == 2) continue; c.GetProcessId(out pid);
            bool sys = c.IsSystemSoundsSession() == 0; string path = sys ? "system" : N.PathOf(pid); if (path == null) continue;
            var p = l.FirstOrDefault(x => string.Equals(x.Path, path, StringComparison.OrdinalIgnoreCase)); if (p == null) l.Add(p = new Player { Path = path, System = sys, Name = sys ? "윈도우 알림음" : N.NameOf(path) });
            p.Active |= st == 1; p.V.Add(new ISimpleAudioVolumeBox { O = o });
        }
        return l.OrderBy(p => p.System).ThenByDescending(p => p.Active).ToList();
    }
}
