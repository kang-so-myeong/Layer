using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

/// 꾸미기. 바꾸는 즉시 화면에 나타난다
static class Style
{
    static Surface s; public static bool Open { get { return s != null && s.Shown; } }
    public static void Hide() { if (!Open) return; Set.Save(); s.Show(false); }
    public static void Show()
    {
        if (s == null) { s = new Surface("Layer 꾸미기", true) { Dy = 26, Lost = Hide }; s.Win.KeyDown += (o, e) => { if (e.Key == Key.Escape) Hide(); }; } Quick.Hide(); Build(); s.Show(true);
    }
    static StackPanel Part(string name, UIElement e) { var p = new StackPanel { Margin = new Thickness(0, 0, 0, 15) }; var t = Look.Text(name, 12.5, true, Look.Soft); t.Margin = new Thickness(2, 0, 0, 7); p.Children.Add(t); p.Children.Add(e); return p; }
    static UIElement Pick(string key, string now, params string[] v)
    {
        var g = new Grid(); for (int i = 0; i < v.Length; i++) { string x = v[i].Split('|')[0], show = v[i].Split('|').Last(); g.ColumnDefinitions.Add(new ColumnDefinition()); var t = Look.Text(show, 13, x == now); t.HorizontalAlignment = HorizontalAlignment.Center; var b = new Btn(show, t, 12, x == now ? Look.Cell : null, x == now ? Look.Cell : null) { Height = 32 }; b.Click += (o, e) => { Set.Put(key, x); Apply(); Build(); }; Grid.SetColumn(b, i); g.Children.Add(b); }
        return new Border { Background = Look.Well, CornerRadius = new CornerRadius(15), Padding = new Thickness(4), Child = g };
    }
    static UIElement Bar_(string name, string key, int now, int min, int max) { var l = new Slide(name, null, 30) { Value = (now - min) * 100 / (max - min) }; l.Moved = v => { Set.Put(key, min + (max - min) * v / 100); Apply(); }; return l; }
    /// 켜고 끄는 줄. 켜지면 오른쪽 스위치만 검정
    static UIElement Switch(string name, string keys, bool on, Action flip)
    {
        var d = new DockPanel { Margin = new Thickness(14, 0, 10, 0) }; var knob = new Border { Width = 16, Height = 16, CornerRadius = new CornerRadius(8), Margin = new Thickness(3, 0, 3, 0), HorizontalAlignment = on ? HorizontalAlignment.Right : HorizontalAlignment.Left }; if (on) knob.SetResourceReference(Border.BackgroundProperty, "on"); else knob.Background = Look.Cell;
        var sw = new Border { Width = 38, Height = 22, CornerRadius = new CornerRadius(11), Child = knob, VerticalAlignment = VerticalAlignment.Center }; if (on) sw.SetResourceReference(Border.BackgroundProperty, "ac"); else sw.Background = Look.Dim; DockPanel.SetDock(sw, Dock.Right); d.Children.Add(sw);
        var k = Look.Text(keys, 11.5, false, Look.Soft); k.Margin = new Thickness(0, 0, 10, 0); DockPanel.SetDock(k, Dock.Right); d.Children.Add(k); d.Children.Add(Look.Text(name, 13)); var b = new Btn(name + (on ? " 켜짐" : " 꺼짐"), d, 16, Look.Cell) { Height = 36, Margin = new Thickness(0, 0, 0, 8) }; b.Click += (o, e) => { flip(); Build(); }; return b;
    }
    /// 바탕화면 세 번 클릭으로 띄울 앱 고르기
    static UIElement Tap()
    {
        var a = Desk.App; var d = new DockPanel { Margin = new Thickness(12, 0, 12, 0) }; var i = Look.Icon("down", 15); DockPanel.SetDock(i, Dock.Right); d.Children.Add(i);
        if (a != null) { var pic = Look.Pic(a, 22); pic.Margin = new Thickness(0, 0, 9, 0); DockPanel.SetDock(pic, Dock.Left); d.Children.Add(pic); if (a.Icon == null) Bar.Icon(a, () => pic.Source = Look.Seen(a)); }
        d.Children.Add(Look.Text(a == null ? "아무 일도 안 함" : a.Name + " 띄우기", 13, a != null)); var b = new Btn("세 번 클릭으로 띄울 앱", d, 15, Look.Cell) { Height = 40 }; b.Click += (o, e) => Menu.Show(Desk.Lines(Show), b); return b;
    }
    static void Apply() { Look.Theme(); Bar.Arrange(); Side.Apply(); }
    static void Build()
    {
        var left = new StackPanel { Width = 268 }; var right = new StackPanel { Width = 268, Margin = new Thickness(24, 0, 0, 0) };
        left.Children.Add(Part("색", Pick("색", Set.Color == "어둡게" ? "어둡게" : "밝게", "밝게", "어둡게"))); left.Children.Add(Part("도크 자리", Pick("자리", Set.Pos, "왼쪽", "아래", "오른쪽"))); left.Children.Add(Part("아이콘 모양", Pick("아이콘 모양", Set.Shape, "원래대로", "둥근 네모", "동그라미"))); left.Children.Add(Part("도크가 나오고 숨는 때", Pick("도크", Set.Way, "직접|마우스 대면", "숨기|창이 가리면", "항상|항상 보임")));
        left.Children.Add(Part("바탕화면 빈 곳을 세 번 클릭하면", Tap())); left.Children.Add(Part("마우스 옆 버튼으로 창 넘기기", Pick(Side.Key, Side.Pick, "앞|앞쪽", "뒤|뒤쪽", "끔|끄기")));
        right.Children.Add(Part("아이콘 크기", Bar_("아이콘 크기", "아이콘 크기", Set.Size, 32, 60))); right.Children.Add(Part("유리 진하기", Bar_("유리 진하기", "유리 진하기", Set.Glass, 70, 100))); right.Children.Add(Part("모서리 둥글기", Bar_("모서리 둥글기", "모서리", Set.Round, 4, 34)));
        bool auto = Program.Auto, eg = Edge.On, wp = Intro.On;
        right.Children.Add(Switch("엣지 패널", "Ctrl+Alt+E", eg, () => Set.Put("엣지 패널", eg ? "끔" : "켬"))); right.Children.Add(Switch("켜질 때 워프 효과", "", wp, () => { Set.Put("켜질 때", wp ? "끔" : "워프"); Set.Save(); if (!wp) { Hide(); Program.Later(300, () => Intro.Play()); } })); right.Children.Add(Switch("컴퓨터 켤 때 같이 시작", "", auto, () => Program.Auto = !auto));
        var rt = Look.Text("원래 작업 표시줄로  (" + Hotkey.Keys + ")", 13); rt.HorizontalAlignment = HorizontalAlignment.Center; var rb = new Btn("원래 작업 표시줄로", rt, 16, Look.Off) { Height = 36 }; rb.Click += (o, e) => Program.Rest(true); right.Children.Add(rb);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 19, 20, 16) }; row.Children.Add(left); row.Children.Add(right); s.Face.Child = row; row.Measure(new Size(2000, 2000)); double w = row.DesiredSize.Width + 2, h = row.DesiredSize.Height + 2; s.Put((Look.W - w) / 2, Look.H - h - (Bar.Side ? 70 : Bar.Dock.Height + 18), w, h);
    }
}
