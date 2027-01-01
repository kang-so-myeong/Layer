using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

/// 시작 메뉴에 있는 앱 하나
class App
{
    public string Id, Name;
    public IntPtr Pidl;
    public ImageSource Icon;
    /// 실제 프로그램 파일. 모르면 null
    public string Target;
    /// 시작 메뉴에 없는 프로그램
    public bool Loose { get { return Id.StartsWith("path:"); } }
}

static class Shell
{
    [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem
    {
        [return: MarshalAs(UnmanagedType.IUnknown)] object BindToHandler(IntPtr bc, ref Guid handler, ref Guid iid);
        IShellItem GetParent();
        [return: MarshalAs(UnmanagedType.LPWStr)] string GetDisplayName(uint kind);
        uint GetAttributes(uint mask);
        int Compare(IShellItem other, uint hint);
    }
    [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumShellItems
    {
        [PreserveSig] int Next(uint n, out IShellItem item, out uint got);
    }
    [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItemImageFactory
    {
        [PreserveSig] int GetImage(SIZE size, uint flags, out IntPtr bitmap);
    }
    [ComImport, Guid("7e9fb0d3-919f-4307-ab2e-9b1860310c93"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellItem2 { void A(); void B(); void C(); void D(); void E(); void F(); void G(); void H(); void I(); void J(); void K(); void L(); void M(); void N(); [PreserveSig] int GetString(ref PROPERTYKEY k, [MarshalAs(UnmanagedType.LPWStr)] out string s); }
    static PROPERTYKEY link = new PROPERTYKEY { G = new Guid("B9B4B3FC-2B51-4A42-B5D8-324146AFCF25"), P = 2 };
    [DllImport("shell32.dll")] static extern int SHGetKnownFolderPath(ref Guid id, uint f, IntPtr t, out IntPtr p);
    static string Aim(object item, string id)
    {
        string t; try { var i = item as IShellItem2; if (i != null && i.GetString(ref link, out t) == 0 && !string.IsNullOrEmpty(t)) return t; } catch (Exception) { }
        try { if (id.StartsWith("{")) { int c = id.IndexOf('}'); var g = new Guid(id.Substring(0, c + 1)); IntPtr p; if (SHGetKnownFolderPath(ref g, 0, IntPtr.Zero, out p) == 0) { t = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); return t + id.Substring(c + 1); } } else if (id.Length > 3 && id[1] == ':') return id; } catch (Exception) { }
        return null;
    }
    [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct EXEC
    {
        public int Size; public uint Mask; public IntPtr Hwnd; public string Verb, File, Params, Dir; public int Show; public IntPtr Inst, IdList;
        public string Class; public IntPtr Key; public uint HotKey; public IntPtr Icon, Process;
    }
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)] static extern void SHCreateItemFromParsingName(string name, IntPtr bc, ref Guid iid, out IShellItem item);
    [DllImport("shell32.dll", PreserveSig = false)] static extern void SHCreateItemFromIDList(IntPtr pidl, ref Guid iid, out IShellItem item);
    [DllImport("shell32.dll")] static extern int SHGetIDListFromObject([MarshalAs(UnmanagedType.IUnknown)] object o, out IntPtr pidl);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool ShellExecuteExW(ref EXEC e);
    [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);

    static Guid ItemId = new Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), EnumId = new Guid("70629033-e363-4a28-a567-0db78006e6d7"), EnumItems = new Guid("94f60519-2850-4924-aa5a-d15e84868039");

    /// 시작 메뉴의 "모든 앱"과 같은 목록
    public static List<App> List()
    {
        var all = new List<App>(); IShellItem folder; SHCreateItemFromParsingName("shell:AppsFolder", IntPtr.Zero, ref ItemId, out folder);
        var e = (IEnumShellItems)folder.BindToHandler(IntPtr.Zero, ref EnumItems, ref EnumId); IShellItem item; uint got;
        while (e.Next(1, out item, out got) == 0 && got == 1)
        {
            try
            {
                var a = new App { Name = item.GetDisplayName(0).Trim(), Id = item.GetDisplayName(0x80018001) };
                a.Target = Aim(item, a.Id); if (a.Name != "" && SHGetIDListFromObject(item, out a.Pidl) == 0) all.Add(a);
            }
            catch (Exception) { }
            Marshal.ReleaseComObject(item);
        }
        return all.GroupBy(a => a.Id).Select(g => g.First()).ToList();
    }

    public static ImageSource Icon(App a, int px)
    {
        IShellItem item = null; IntPtr h = IntPtr.Zero;
        try
        {
            if (a.Pidl != IntPtr.Zero) SHCreateItemFromIDList(a.Pidl, ref ItemId, out item); else SHCreateItemFromParsingName(a.Loose ? a.Target : "shell:AppsFolder\\" + a.Id, IntPtr.Zero, ref ItemId, out item);
            if (((IShellItemImageFactory)item).GetImage(new SIZE { W = px, H = px }, 4, out h) != 0) return null;
            return Tidy(Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions()));
        }
        catch (Exception) { return null; }
        finally { if (h != IntPtr.Zero) DeleteObject(h); if (item != null) Marshal.ReleaseComObject(item); }
    }

    static bool Box(byte[] px, int w, int h, out int l, out int t, out int r, out int b)
    {
        l = w; t = h; r = b = -1; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (px[(y * w + x) * 4 + 3] > 24) { if (x < l) l = x; if (x > r) r = x; if (y < t) t = y; if (y > b) b = y; }
        return r >= 0;
    }
    /// 큰 그림이 없는 아이콘에 윈도우가 두르는 얇은 네모 테두리인가
    static bool Framed(byte[] px, int w, int l, int t, int r, int b)
    {
        if (r - l < w * 0.8 || b - t < w * 0.8) return false; int line = 0, gap = 0, all = 0;
        for (int i = 6; i < r - l - 6 && i < b - t - 6; i++) { all += 4; foreach (int k in new[] { 0, 1 }) foreach (int at in new[] { (t + k * 4) * w + l + i, (b - k * 4) * w + l + i, (t + i) * w + l + k * 4, (t + i) * w + r - k * 4 }) { byte a = px[at * 4 + 3]; if (k == 0 && a > 24) line++; if (k == 1 && a < 24) gap++; } }
        return all > 0 && line > all * 0.95 && gap > all * 0.9;
    }

    /// 아이콘마다 다른 투명 여백을 잘라서 크기를 맞춘다
    static ImageSource Tidy(BitmapSource s)
    {
        int w = s.PixelWidth, h = s.PixelHeight; var px = new byte[w * h * 4]; new FormatConvertedBitmap(s, PixelFormats.Bgra32, null, 0).CopyPixels(px, w * 4, 0);
        int l, t, r, b; if (!Box(px, w, h, out l, out t, out r, out b)) return null;
        if (Framed(px, w, l, t, r, b))
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (x < l + 3 || x > r - 3 || y < t + 3 || y > b - 3) px[(y * w + x) * 4 + 3] = 0;
            if (!Box(px, w, h, out l, out t, out r, out b)) return null;
        }
        for (int i = 0; i < px.Length; i += 4) { byte a = px[i + 3]; if (px[i] > a) px[i] = a; if (px[i + 1] > a) px[i + 1] = a; if (px[i + 2] > a) px[i + 2] = a; }
        BitmapSource o = BitmapSource.Create(w, h, 96, 96, PixelFormats.Pbgra32, null, px, w * 4);
        int side = Math.Max(Math.Max(r - l, b - t) + 1, w / 4); if (side < w * 0.94) { int x = Math.Max(0, Math.Min(w - side, (l + r + 1 - side) / 2)), y = Math.Max(0, Math.Min(h - side, (t + b + 1 - side) / 2)); o = new CroppedBitmap(o, new Int32Rect(x, y, side, side)); }
        var copy = new WriteableBitmap(o); copy.Freeze(); return copy;
    }

    public static bool Open(App a, bool admin)
    {
        var e = new EXEC { Mask = 0x100, File = a.Loose ? a.Target : "shell:AppsFolder\\" + a.Id, Verb = admin ? "runas" : null, Show = 1 }; if (a.Loose) e.Dir = Path.GetDirectoryName(a.Target); e.Size = Marshal.SizeOf(typeof(EXEC)); return ShellExecuteExW(ref e) || Marshal.GetLastWin32Error() == 1223;
    }
}

/// 아이콘을 여러 갈래로 나눠 읽고, 다음에 바로 뜨도록 "아이콘.dat"에 모아 둔다
static class Icons
{
    static readonly object gate = new object(); static Dictionary<string, byte[]> kept;
    static string Key(App a, int px) { return a.Id + "|" + px; }

    public static void Load(IEnumerable<App> apps, int px, string file, Action<App, ImageSource> got, Action done)
    {
        var want = apps.Where(a => a.Icon == null).ToList(); int at = -1, live = 6; bool added = false;
        lock (gate) if (kept == null) kept = Read(file);
        for (int n = 0; n < 6; n++)
        {
            var t = new Thread(() =>
            {
                for (int i; (i = Interlocked.Increment(ref at)) < want.Count; )
                {
                    var a = want[i]; ImageSource s = null; byte[] png; lock (gate) kept.TryGetValue(Key(a, px), out png);
                    try
                    {
                        if (png != null) { var f = BitmapFrame.Create(new MemoryStream(png), BitmapCreateOptions.None, BitmapCacheOption.OnLoad); f.Freeze(); s = f; }
                        else if ((s = Shell.Icon(a, px)) != null) { var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create((BitmapSource)s)); var m = new MemoryStream(); e.Save(m); lock (gate) { kept[Key(a, px)] = m.ToArray(); added = true; } }
                    }
                    catch (Exception) { }
                    if (s != null) got(a, s);
                }
                if (Interlocked.Decrement(ref live) != 0) return;
                if (added) lock (gate) Write(file);
                if (done != null) done();
            }) { IsBackground = true };
            t.SetApartmentState(ApartmentState.STA); t.Start();
        }
    }
    static Dictionary<string, byte[]> Read(string file)
    {
        var d = new Dictionary<string, byte[]>();
        try { using (var r = new BinaryReader(File.OpenRead(file))) for (int n = r.ReadInt32(); n > 0; n--) { string k = r.ReadString(); d[k] = r.ReadBytes(r.ReadInt32()); } } catch (Exception) { d.Clear(); }
        return d;
    }
    static void Write(string file) { try { using (var w = new BinaryWriter(File.Create(file))) { w.Write(kept.Count); foreach (var p in kept) { w.Write(p.Key); w.Write(p.Value.Length); w.Write(p.Value); } } } catch (Exception) { } }
}

/// 윈도우가 이미 적어 둔 사용 기록과 작업 표시줄 고정 목록. 첫 배치를 정할 때만 읽는다
static class Habit
{
    public static List<string> Pinned()
    {
        try { return new DirectoryInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar")).GetFiles("*.lnk").Select(f => Path.GetFileNameWithoutExtension(f.Name)).ToList(); }
        catch (Exception) { return new List<string>(); }
    }
}
