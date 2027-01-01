using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

/// 기본, 공부, 게임, 밤. 모드마다 도크에 나오는 앱이 다르고, 나갈 때는 바꾼 것만 되돌린다
static class Mode
{
    public static readonly string[][] All = { new[] { "기본", "home" }, new[] { "공부", "book" }, new[] { "게임", "pad" }, new[] { "밤", "moon" } };
    public static string Now = "기본"; static readonly List<IntPtr> away = new List<IntPtr>(); static DateTime began; static DateTime? held; static TimeSpan rest;
    /// 그 모드의 앱만 도크에 남기는가
    public static bool Only { get { return Now == "공부" || Now == "게임"; } }
    public static void Load() { string m = Set.Get("모드", "기본"); if (All.Any(x => x[0] == m)) Now = m; long t; began = long.TryParse(Set.Get("공부 시작", ""), out t) ? new DateTime(t, DateTimeKind.Utc) : DateTime.UtcNow; }

    public static TimeSpan Spent { get { return (held ?? DateTime.UtcNow) - began - rest; } }
    public static bool Held { get { return held != null; } }
    public static void Hold() { if (held == null) held = DateTime.UtcNow; else { rest += DateTime.UtcNow - held.Value; held = null; } }
    public static string Clock { get { var s = Spent; return s.TotalHours >= 1 ? string.Format("{0}:{1:00}:{2:00}", (int)s.TotalHours, s.Minutes, s.Seconds) : string.Format("{0:00}:{1:00}", s.Minutes, s.Seconds); } }

    public static void To(string m, bool quiet = false)
    {
        if (m == Now) { if (m == "기본" || quiet) return; m = "기본"; } string was = Now, say = null; if (was == "공부") { var s = Spent; say = s.TotalMinutes < 1 ? null : "공부 " + (s.TotalHours >= 1 ? (int)s.TotalHours + "시간 " : "") + s.Minutes + "분 했습니다"; }
        Undo(); Back(); Now = m; held = null; rest = TimeSpan.Zero; began = DateTime.UtcNow; Set.Put("모드", m); Set.Put("공부 시작", began.Ticks); if (m != "기본") Do(m); Set.Save(); Bar.Screen(); if (Only) Away(); NowBar.Render(); Quick.Again();
        if (!quiet) Toast.Say(m == "공부" ? "공부 모드: 공부 앱만 남기고 알림을 끕니다" : m == "게임" ? "게임 모드: 게임 앱만 남기고 알림을 끕니다" : m == "밤" ? "밤 모드: 화면이 어둡고 따뜻해집니다" : say ?? "기본 모드", 2.6);
    }

    // 윈도우 설정: 들어갈 때 원래 값을 적어 두고, 나갈 때 그사이 직접 바꾼 것은 그대로 둔다
    static void Do(string m)
    {
        try
        {
            if (Gear.Quiet == false && Gear.SetQuiet(true)) Set.Put("되돌릴 방해 금지", 1); if (m != "밤") return; if (Gear.Night == false && Gear.SetNight(true)) Set.Put("되돌릴 눈 편하게", 1);
            int b = Gear.Bright(); if (b > 45) { Set.Put("되돌릴 밝기", b); Quick.Dim(45); }
        }
        catch (Exception e) { Log.Add(e); }
    }
    static bool Took(string k) { bool on = Set.Get(k, "0") != "0"; Set.Put(k, 0); return on; }
    static void Undo()
    {
        try { int b = Set.Num("되돌릴 밝기", 0, 0, 100); if (Took("되돌릴 방해 금지") && Gear.Quiet == true) Gear.SetQuiet(false); if (Took("되돌릴 눈 편하게") && Gear.Night == true) Gear.SetNight(false); if (Took("되돌릴 밝기") && Math.Abs(Gear.Bright() - 45) <= 2) Quick.Dim(b); } catch (Exception e) { Log.Add(e); }
    }
    /// 프로그램을 끝낼 때. 밝기까지 확실히 되돌리고 나간다
    public static void End() { if (Now == "기본") return; int b = Set.Get("되돌릴 밝기", "0") != "0" && Math.Abs(Gear.Bright() - 45) <= 2 ? Set.Num("되돌릴 밝기", 0, 0, 100) : 0; Set.Put("되돌릴 밝기", 0); Undo(); if (b > 0) Gear.Bright(b); Back(); Now = "기본"; Set.Put("모드", Now); Set.Save(); }

    // 다른 앱 창은 내려 두었다가 그대로 다시 올린다
    static void Away() { var keep = Bar.Kept(Now).SelectMany(i => new[] { i.A, i.B }).Where(a => a != null).ToList(); foreach (var w in Wins.Stack()) if (!N.IsIconic(w.H) && !keep.Contains(w.App)) { away.Add(w.H); N.ShowWindowAsync(w.H, 7); } }
    static void Back() { var l = away.ToList(); away.Clear(); l.Reverse(); foreach (var h in l) if (N.IsWindow(h) && N.IsIconic(h)) N.ShowWindowAsync(h, 9); }
}
