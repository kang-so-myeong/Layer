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
        var g = new Grid(); for (int i = 0; i < v.Length; i++) { string x = v[i].Split('|')[0], show = v[i].Split('|').Last(); g.ColumnDefinitions.Add(new ColumnDefinition()); var t = Look.Text(show, 13, x == now); t.HorizontalAlignment = HorizontalAlignment.Center; if (x == now) t.SetResourceReference(TextBlock.ForegroundProperty, "on"); var b = new Btn(show, t, 12) { Height = 32, Lit = x == now }; b.Click += (o, e) => { Set.Put(key, x); Apply(); Build(); }; Grid.SetColumn(b, i); g.Children.Add(b); }
        return new Border { Background = Look.Well, CornerRadius = new CornerRadius(15), Padding = new Thickness(4), Child = g };
    }
    static UIElement Bar_(string name, string key, int now, int min, int max) { var l = new Slide(name, null, 30) { Value = (now - min) * 100 / (max - min) }; l.Moved = v => { Set.Put(key, min + (max - min) * v / 100); Apply(); }; return l; }
    static void Apply() { Look.Theme(); Bar.Arrange(); }
    static void Build()
    {
        var left = new StackPanel { Width = 268 }; var right = new StackPanel { Width = 268, Margin = new Thickness(24, 0, 0, 0) };
        var cols = new StackPanel { Orientation = Orientation.Horizontal }; string ac, on, ti; Wall.Colors(out ac, out on, out ti); foreach (var t in new[] { new[] { "배경", ac, on, ti } }.Concat(Look.Themes))
        {
            var x = t; var dot = new Border { Width = 30, Height = 30, CornerRadius = new CornerRadius(15), Background = (Brush)new BrushConverter().ConvertFromString(t[1]), BorderThickness = new Thickness(7), BorderBrush = (Brush)new BrushConverter().ConvertFromString(t[3]), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }; if (t[0] == "배경") dot.Child = null;
            var ring = new Border { Width = 40, Height = 40, CornerRadius = new CornerRadius(20), BorderThickness = new Thickness(2), BorderBrush = Set.Color == t[0] ? Look.White : Look.Touch, Child = dot }; var name = Look.Text(t[0], 11.5); name.HorizontalAlignment = HorizontalAlignment.Center; var q = new StackPanel(); q.Children.Add(ring); q.Children.Add(name); var b = new Btn(t[0] + " 색", q, 12, null, Look.Touch) { Width = 44 }; b.Click += (o, e) => { if (x[0] == "배경") Wall.Forget(); Set.Put("색", x[0]); Apply(); Build(); }; cols.Children.Add(b);
        }
        left.Children.Add(Part("색 (배경은 배경 화면 색을 따라갑니다)", cols)); left.Children.Add(Part("도크 자리", Pick("자리", Set.Pos, "왼쪽", "아래", "오른쪽"))); left.Children.Add(Part("아이콘 모양", Pick("아이콘 모양", Set.Shape, "원래대로", "둥근 네모", "동그라미"))); left.Children.Add(Part("도크 올리고 내리기", Pick("도크", Set.Way, "직접|직접", "숨기|저절로 숨기기", "항상|항상")));
        right.Children.Add(Part("아이콘 크기", Bar_("아이콘 크기", "아이콘 크기", Set.Size, 32, 60))); right.Children.Add(Part("유리 진하기", Bar_("유리 진하기", "유리 진하기", Set.Glass, 30, 100))); right.Children.Add(Part("모서리 둥글기", Bar_("모서리 둥글기", "모서리", Set.Round, 4, 34)));
        bool auto = Program.Auto; var at = Look.Text(auto ? "컴퓨터 켤 때 같이 시작: 켜짐" : "컴퓨터 켤 때 같이 시작: 꺼짐", 13, auto); if (auto) at.SetResourceReference(TextBlock.ForegroundProperty, "on"); at.HorizontalAlignment = HorizontalAlignment.Center; var ab = new Btn("컴퓨터 켤 때 같이 시작", at, 16, Look.Cell) { Height = 40, Lit = auto }; ab.Click += (o, e) => { Program.Auto = !auto; Build(); }; var rt = Look.Text("원래 작업 표시줄로  (" + Hotkey.Keys + ")", 13); rt.HorizontalAlignment = HorizontalAlignment.Center; var rb = new Btn("원래 작업 표시줄로", rt, 16, Look.Cell) { Height = 40, Margin = new Thickness(0, 8, 0, 0) }; rb.Click += (o, e) => Program.Rest(true); bool eg = Edge.On; var et = Look.Text(eg ? "엣지 패널: 켜짐  (Ctrl+Alt+E)" : "엣지 패널: 꺼짐", 13, eg); if (eg) et.SetResourceReference(TextBlock.ForegroundProperty, "on"); et.HorizontalAlignment = HorizontalAlignment.Center; var eb = new Btn("엣지 패널", et, 16, Look.Cell) { Height = 36, Lit = eg, Margin = new Thickness(0, 0, 0, 8) }; eb.Click += (o, e) => { Set.Put("엣지 패널", eg ? "끔" : "켬"); Build(); }; right.Children.Add(eb); right.Children.Add(ab); right.Children.Add(rb);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(20, 19, 20, 4) }; row.Children.Add(left); row.Children.Add(right); s.Face.Child = row; row.Measure(new Size(2000, 2000)); double w = row.DesiredSize.Width + 2, h = row.DesiredSize.Height + 2; s.Put((Look.W - w) / 2, Look.H - h - (Bar.Side ? 70 : Bar.Dock.Height + 18), w, h);
    }
}
