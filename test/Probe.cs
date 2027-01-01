using System; using System.Linq; using Windows.Devices.Radios; using Windows.Media.Control;
static class Probe { static void Main() { Console.OutputEncoding = System.Text.Encoding.UTF8; Action<string, Func<object>> t = (n, f) => { var w = System.Diagnostics.Stopwatch.StartNew(); object o; try { o = f(); } catch (Exception e) { o = "!! " + e.GetType().Name + " " + e.Message; } Console.WriteLine(n + ": " + (o ?? "null") + "   (" + w.ElapsedMilliseconds + "ms)"); };
 t("volume", () => Sound.Level + " muted " + Sound.Muted + " mic " + Sound.HasMic + " micmuted " + Sound.MicMuted);
 t("outputs", () => string.Join(" / ", Sound.Outputs().Select(d => d.Name + (d.Now ? "*" : ""))));
 t("players", () => string.Join(" / ", Sound.Players().Select(d => d.Name + " " + d.Level + (d.Active ? "*" : ""))));
 t("wifi", () => Gear.Radio_(RadioKind.WiFi).Result); t("bt", () => Gear.Radio_(RadioKind.Bluetooth).Result); t("net", () => { var n = Gear.Line(); return "wifi=" + n.Wifi + " named=" + !string.IsNullOrEmpty(n.Name) + " bars=" + n.Bars; });
 t("paired", () => Gear.Paired().Result.Count); t("bright", () => Gear.Bright()); t("night", () => Gear.Night); t("quiet", () => Gear.QuietName()); t("battery", () => { bool p; return Gear.Battery(out p) + " plugged " + p; });
 t("media", () => { var m = GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask().Result; return string.Join(" / ", m.GetSessions().Select(s => s.SourceAppUserModelId + " " + s.GetPlaybackInfo().PlaybackStatus)); });
 t("taskbar", () => { RECT r; N.GetWindowRect(N.FindWindowW("Shell_TrayWnd", null), out r); return r.L + "," + r.T + "," + r.R + "," + r.B; });
} }
