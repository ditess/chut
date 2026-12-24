// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Ouvre le micro par defaut et affiche seulement le niveau max par tranche. Rien n'est stocke.
using System; using System.Runtime.InteropServices; using System.Threading; using System.Diagnostics;
[ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDE {}
[ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IEnum { [PreserveSig] int Enum(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int f, int r, out IDev d); }
[ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IDev { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface IAudioClient { [PreserveSig] int Initialize(int share, int flags, long dur, long per, IntPtr fmt, IntPtr guid); [PreserveSig] int GetBufferSize(out uint n); [PreserveSig] int GetStreamLatency(out long l); [PreserveSig] int GetCurrentPadding(out uint n); [PreserveSig] int IsFormatSupported(int s, IntPtr f, out IntPtr c); [PreserveSig] int GetMixFormat(out IntPtr f); [PreserveSig] int GetDevicePeriod(out long a, out long b); [PreserveSig] int Start(); [PreserveSig] int Stop(); [PreserveSig] int Reset(); [PreserveSig] int SetEventHandle(IntPtr h); [PreserveSig] int GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
interface ICap { [PreserveSig] int GetBuffer(out IntPtr d, out uint n, out int fl, out long p, out long q); [PreserveSig] int ReleaseBuffer(uint n); [PreserveSig] int GetNextPacketSize(out uint n); }
class M { static void Main(string[] a) { Capturer(a); if (a.Length > 1) { GC.Collect(); GC.WaitForPendingFinalizers(); Thread.Sleep((int)(1000 * double.Parse(a[1], System.Globalization.CultureInfo.InvariantCulture))); Capturer(a); } }
 static void Capturer(string[] a) {
  double secs = double.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture); string tag = Process.GetCurrentProcess().ProcessName;
  IDev d; ((IEnum)new MMDE()).GetDefaultAudioEndpoint(1, 0, out d); object o; var i1 = typeof(IAudioClient).GUID; d.Activate(ref i1, 23, IntPtr.Zero, out o); var ac = (IAudioClient)o; IntPtr f; ac.GetMixFormat(out f);
  int ch = Marshal.ReadInt16(f, 2), bits = Marshal.ReadInt16(f, 14); int hr = ac.Initialize(0, 0, 2000000, 0, f, IntPtr.Zero); if (hr != 0) { Console.WriteLine(tag + " init " + hr.ToString("X")); return; }
  var i2 = typeof(ICap).GUID; ac.GetService(ref i2, out o); var cap = (ICap)o; ac.Start(); Console.WriteLine("DEBUT " + DateTime.Now.Ticks); Console.Out.Flush(); var sw = Stopwatch.StartNew(); double next = 250; float peak = 0; int cnt = 0;
  while (sw.Elapsed.TotalSeconds < secs) { uint n; while (cap.GetNextPacketSize(out n) == 0 && n > 0) { IntPtr p; int fl; long x, y; cap.GetBuffer(out p, out n, out fl, out x, out y);
      if (bits == 32 && (fl & 2) == 0) { var b = new float[n * ch]; Marshal.Copy(p, b, 0, b.Length); foreach (var v in b) { var z = Math.Abs(v); if (z > peak) peak = z; } } cnt += (int)n; cap.ReleaseBuffer(n); }
    if (sw.ElapsedMilliseconds >= next) { Console.WriteLine(DateTime.Now.ToString("HH:mm:ss.fff") + " " + tag + " niveau=" + peak.ToString("E2") + " echantillons=" + cnt); peak = 0; cnt = 0; next += 250; } Thread.Sleep(10); }
  ac.Stop(); foreach (var x in new object[] { cap, ac, d }) Marshal.FinalReleaseComObject(x); } }
