using System;
using System.Collections.Generic;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using WC = Windows.UI.Composition;

/// 뒤가 비치는 유리. 글자를 그리는 창 바로 아래에 창을 하나 더 깔고, 둥근 조각마다 뒤쪽 화면을 흐리게 비춘다.
/// 안 되는 컴퓨터에서는 Ok 가 false 이고, 그때는 바탕을 진하게 칠한다.
class Glass : IDisposable
{
    [StructLayout(LayoutKind.Sequential)] struct QOPT { public int Size, Thread, Apartment; }
    [DllImport("CoreMessaging.dll")] static extern int CreateDispatcherQueueController(QOPT o, out IntPtr c);
    [ComImport, Guid("29E691FA-4567-4DCA-B319-D0F207EB6807"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ICompositorDesktopInterop { [PreserveSig] int CreateDesktopWindowTarget(IntPtr h, [MarshalAs(UnmanagedType.Bool)] bool top, out IntPtr target); }
    static WC.Compositor comp; static IntPtr queue; static bool tried; public static bool Ok { get { Start(); return comp != null; } }
    static void Start()
    {
        if (tried) return; tried = true;
        try { if (Windows.System.DispatcherQueue.GetForCurrentThread() == null) { var o = new QOPT { Thread = 2, Apartment = 2 }; o.Size = Marshal.SizeOf(typeof(QOPT)); CreateDispatcherQueueController(o, out queue); } comp = new WC.Compositor(); } catch (Exception e) { Log.Add(e); comp = null; }
    }

    public class Piece { internal WC.ContainerVisual Box; internal WC.SpriteVisual Blur, Tint; internal WC.CompositionRoundedRectangleGeometry Shape; internal WC.CompositionColorBrush Paint; }
    HwndSource src; WC.Desktop.DesktopWindowTarget target; WC.ContainerVisual root; public IntPtr Handle { get { return src == null ? IntPtr.Zero : src.Handle; } } bool shown;

    public Glass(string name)
    {
        if (!Ok) return;
        try
        {
            // WS_POPUP / TOOLWINDOW NOACTIVATE TRANSPARENT LAYERED TOPMOST NOREDIRECTIONBITMAP
            src = new HwndSource(new HwndSourceParameters(name) { WindowStyle = unchecked((int)0x80000000), ExtendedWindowStyle = 0x80 | 0x08000000 | 0x20 | 0x80000 | 0x8 | 0x200000, Width = 10, Height = 10 });
            SetLayeredWindowAttributes(src.Handle, 0, 255, 2); int on = 1; N.DwmSetWindowAttribute(src.Handle, 17, ref on, 4);
            IntPtr t; ((ICompositorDesktopInterop)(object)comp).CreateDesktopWindowTarget(src.Handle, false, out t); target = (WC.Desktop.DesktopWindowTarget)Marshal.GetObjectForIUnknown(t); Marshal.Release(t);
            root = comp.CreateContainerVisual(); root.RelativeSizeAdjustment = Vector2.One; target.Root = root;
        }
        catch (Exception e) { Log.Add(e); comp = null; }
    }
    [DllImport("user32.dll")] static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte a, uint f);

    public Piece Add()
    {
        if (root == null) return null; var p = new Piece(); p.Box = comp.CreateContainerVisual(); p.Shape = comp.CreateRoundedRectangleGeometry(); p.Box.Clip = comp.CreateGeometricClip(p.Shape);
        p.Blur = comp.CreateSpriteVisual(); p.Blur.RelativeSizeAdjustment = Vector2.One; p.Blur.Brush = comp.CreateHostBackdropBrush(); p.Tint = comp.CreateSpriteVisual(); p.Tint.RelativeSizeAdjustment = Vector2.One; p.Paint = comp.CreateColorBrush(); p.Tint.Brush = p.Paint;
        p.Box.Children.InsertAtTop(p.Blur); p.Box.Children.InsertAtTop(p.Tint); root.Children.InsertAtTop(p.Box); return p;
    }
    /// 화면 픽셀로 받는다
    public static void Set(Piece p, double x, double y, double w, double h, double r, double opacity, Color c)
    {
        if (p == null) return; p.Box.Offset = new Vector3((float)x, (float)y, 0); var s = new Vector2((float)Math.Max(0, w), (float)Math.Max(0, h)); p.Box.Size = s; p.Shape.Size = s; p.Shape.CornerRadius = new Vector2((float)Math.Min(r, Math.Min(w, h) / 2)); p.Box.Opacity = (float)opacity; p.Paint.Color = Windows.UI.Color.FromArgb(c.A, c.R, c.G, c.B);
    }
    /// over 창 바로 아래에 놓는다
    public void Place(IntPtr over, int x, int y, int w, int h) { if (src != null) N.SetWindowPos(src.Handle, over, x, y, w, h, 0x10 | (shown ? 0 : 0x40u)); shown = true; }
    public void Hide() { if (src != null && shown) N.ShowWindow(src.Handle, 0); shown = false; }
    public void Dispose() { if (target != null) target.Dispose(); if (src != null) src.Dispose(); src = null; }
}
