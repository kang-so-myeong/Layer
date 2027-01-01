using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;
using Windows.Networking.Connectivity;

/// 와이파이, 블루투스, 밝기, 야간 모드, 방해 금지, 배터리
static class Gear
{
    static async Task<Radio> Find(RadioKind k) { var all = await Radio.GetRadiosAsync(); return all.FirstOrDefault(r => r.Kind == k); }
    /// 켜짐, 꺼짐, 없음(null)
    public static async Task<bool?> Radio_(RadioKind k) { try { var r = await Find(k); return r == null ? (bool?)null : r.State == RadioState.On; } catch (Exception e) { Log.Add(e); return null; } }
    public static async Task<bool> Radio_(RadioKind k, bool on) { try { await Radio.RequestAccessAsync(); var r = await Find(k); return r != null && await r.SetStateAsync(on ? RadioState.On : RadioState.Off) == RadioAccessStatus.Allowed; } catch (Exception e) { Log.Add(e); return false; } }

    public class Net { public bool Wifi; public string Name; public int Bars; }
    public static Net Line()
    {
        try { var p = NetworkInformation.GetInternetConnectionProfile(); if (p == null) return new Net(); bool w = p.IsWlanConnectionProfile; var b = w ? p.GetSignalBars() : null; return new Net { Wifi = w, Name = p.ProfileName, Bars = b == null ? 4 : (int)b.Value }; }
        catch (Exception) { return new Net(); }
    }
    public static async Task<List<string>> Paired()
    {
        try
        {
            var a = await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected)); var b = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected));
            return a.Concat(b).Select(d => d.Name).Where(n => !string.IsNullOrWhiteSpace(n)).Distinct().ToList();
        }
        catch (Exception) { return new List<string>(); }
    }

    /// 0~100, 못 바꾸는 화면이면 -1. WMI 라서 느리다: 화면 스레드에서 부르지 말 것
    public static int Bright()
    {
        try { using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) return (byte)o["CurrentBrightness"]; } catch (Exception) { }
        return -1;
    }
    public static void Bright(int v)
    {
        try { using (var s = new ManagementObjectSearcher("root\\wmi", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, (byte)Math.Max(0, Math.Min(100, v)) }); } catch (Exception e) { Log.Add(e); }
    }

    const string night = @"Software\Microsoft\Windows\CurrentVersion\CloudStore\Store\DefaultAccount\Current\default$windows.data.bluelightreduction.bluelightreductionstate\windows.data.bluelightreduction.bluelightreductionstate";
    /// 아는 모양이 아니면 null 이고, 그때는 건드리지 않는다
    static byte[] Blob() { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(night)) { var b = k == null ? null : k.GetValue("Data") as byte[]; if (b == null || b.Length < 41) return null; bool on = b.Length == 43 && b[18] == 0x15 && b[23] == 0x10 && b[24] == 0, off = b.Length == 41 && b[18] == 0x13; return on || off ? b : null; } }
    public static bool? Night { get { try { var b = Blob(); return b == null ? (bool?)null : b[18] == 0x15; } catch (Exception) { return null; } } }
    public static bool SetNight(bool on)
    {
        try
        {
            var b = Blob(); if (b == null) return false; if (b[18] == 0x15 == on) return true; byte[] n;
            if (on) { n = new byte[43]; Array.Copy(b, 0, n, 0, 23); Array.Copy(b, 23, n, 25, 18); n[18] = 0x15; n[23] = 0x10; } else { n = new byte[41]; Array.Copy(b, 0, n, 0, 23); Array.Copy(b, 25, n, 23, 18); n[18] = 0x13; }
            for (int i = 10; i < 15; i++) if (n[i] != 0xff) { n[i]++; break; }
            using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(night, true)) k.SetValue("Data", n, Microsoft.Win32.RegistryValueKind.Binary); return true;
        }
        catch (Exception e) { Log.Add(e); return false; }
    }

    [ComImport, Guid("f53321fa-34f8-4b7f-b9a3-361877cb94cf")] class Quiet_ { }
    [ComImport, Guid("6bff4732-81ec-4ffb-ae67-b6c1bc29631f"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IQuietHoursSettings { [PreserveSig] int GetProfile([MarshalAs(UnmanagedType.LPWStr)] out string p); [PreserveSig] int SetProfile([MarshalAs(UnmanagedType.LPWStr)] string p); }
    public static string QuietName() { try { string p; return ((IQuietHoursSettings)new Quiet_()).GetProfile(out p) == 0 ? p : null; } catch (Exception) { return null; } }
    public static bool? Quiet { get { var p = QuietName(); return p == null ? (bool?)null : !p.EndsWith("Unrestricted"); } }
    public static bool SetQuiet(bool on) { try { return ((IQuietHoursSettings)new Quiet_()).SetProfile("Microsoft.QuietHoursProfile." + (on ? "PriorityOnly" : "Unrestricted")) == 0; } catch (Exception e) { Log.Add(e); return false; } }

    [StructLayout(LayoutKind.Sequential)] struct POWER { public byte Ac, Flag, Percent, Saver; public int Life, Full; }
    [DllImport("kernel32.dll")] static extern bool GetSystemPowerStatus(out POWER p);
    /// 배터리 %, 없으면 -1
    public static int Battery(out bool plugged) { POWER p; plugged = true; if (!GetSystemPowerStatus(out p) || (p.Flag & 128) != 0 || p.Percent == 255) return -1; plugged = p.Ac == 1; return p.Percent; }
}
