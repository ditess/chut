// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// L'option casque, de bout en bout, avec un faux Discord qui joue du silence. Le vrai Discord n'est pas touché.
// Usage : EssaiCasque.exe <Chut.exe> <obs64.exe : dicte> <obs32.exe : micro du faux Discord> <obs32son.exe : son du faux Discord>
using System; using System.Diagnostics; using System.IO; using System.Runtime.InteropServices; using System.Threading;
namespace Chut { static class EssaiCasque {
  static int echecs, total; static string[] exe; static Process chut;
  static void Verifie(string nom, bool ok, string detail) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom + (detail == "" ? "" : "  [" + detail + "]")); }
  static Process Lancer(string e, string args) { return Process.Start(new ProcessStartInfo(e, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); }
  static Process Pret(string e, string args) { var p = Lancer(e, args); p.StandardOutput.ReadLine(); ThreadPool.QueueUserWorkItem(delegate { p.StandardOutput.ReadToEnd(); }); return p; }
  static void Tuer(Process p) { if (!p.HasExited) p.Kill(); p.WaitForExit(); }
  static void DemarrerChut() { chut = Lancer(exe[0], "--touche F23 --ecouter obs64 --discord obs32 " + Environment.GetEnvironmentVariable("CHUT_OPTIONS")); Thread.Sleep(1300); }
  // Lit (et au besoin change) le bouton muet du faux Discord dans le mélangeur de Windows. Null : pas de son en cours, ou des sons pas tous d'accord.
  static bool? Muet(bool? mettre) {
    bool? r = null; bool mele = false; var en = (IMMDeviceEnumerator)new MMDeviceEnumerator(); IMMDeviceCollection l; int n; en.EnumAudioEndpoints(0, 1, out l); l.GetCount(out n);
    for (int i = 0; i < n; i++) { IMMDevice d; object o; l.Item(i, out d); var iid = typeof(IAudioSessionManager2).GUID; if (d.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) continue; IAudioSessionEnumerator s; int m; ((IAudioSessionManager2)o).GetSessionEnumerator(out s); s.GetCount(out m);
      for (int k = 0; k < m; k++) { object x; s.GetSession(k, out x); uint pid; int etat; var c = (IAudioSessionControl2)x; if (c.GetProcessId(out pid) < 0 || c.GetState(out etat) != 0 || etat == 2 || Path.GetFileNameWithoutExtension(SurveillantMicro.CheminDuProcessus(pid)) != "obs32son") continue; var v = (ISimpleAudioVolume)x; var g = Guid.Empty; if (mettre != null) v.SetMute(mettre.Value, ref g); bool b; v.GetMute(out b); if (r != null && r != b) mele = true; r = b; } }
    return mele ? null : r; }
  static long Attendre(bool voulu, int max) { var s = Stopwatch.StartNew(); while (s.ElapsedMilliseconds < max) { if (Muet(null) == voulu) return s.ElapsedMilliseconds; Thread.Sleep(10); } return -1; }
  [MTAThread] static int Main(string[] a) { exe = a; Console.OutputEncoding = new System.Text.UTF8Encoding(false); Environment.SetEnvironmentVariable("CHUT_ESSAI", "Essaicasque");
    var micro = Pret(a[2], "60"); var son = Pret(a[3], "60"); var son2 = Pret(a[3], "60"); Muet(false); // deux sons à la fois, comme le vrai Discord
    try {
      Reglages.Casque = false; Reglages.ChoisirAppli("obs64", true); DemarrerChut();
      var p = Pret(a[1], "1"); Verifie("option éteinte : le son ne bouge pas", Attendre(true, 900) < 0, ""); p.WaitForExit(); Quitter();
      Reglages.Casque = true; DemarrerChut();
      p = Pret(a[1], "1.2"); long t = Attendre(true, 1000); Verifie("option allumée : le son de Discord se coupe", t >= 0, t + " ms"); p.WaitForExit(); t = Attendre(false, 1500); Verifie("il revient à la fin de la dictée", t >= 0, t + " ms"); Thread.Sleep(200); Verifie("rien ne reste à rendre", Reglages.SonsARendre.Count == 0, "");
      p = Pret(a[1], "1.6"); Attendre(true, 1000); Muet(false); Thread.Sleep(800); Verifie("la personne remet le son pendant la dictée : Chut n'insiste pas", Muet(null) == false, ""); p.WaitForExit(); Thread.Sleep(400);
      Muet(true); p = Pret(a[1], "0.8"); p.WaitForExit(); Thread.Sleep(900); Verifie("déjà coupé par la personne : il reste coupé après", Muet(null) == true, ""); Muet(false);
      p = Pret(a[1], "10"); Attendre(true, 1000); Tuer(son); Tuer(son2); Tuer(p); Thread.Sleep(500); son = Pret(a[3], "60"); son2 = Pret(a[3], "60"); t = Attendre(false, 6000); Verifie("Discord fermé pendant la dictée, puis rouvert : le son revient", t >= 0, t + " ms");
      p = Pret(a[1], "10"); Attendre(true, 1000); chut.Kill(); chut.WaitForExit(); Tuer(p); Verifie("Chut tué de force : le son est resté coupé", Muet(null) == true, ""); DemarrerChut(); t = Attendre(false, 3000); Verifie("et le Chut suivant le rend", t >= 0 && Reglages.SonsARendre.Count == 0, "");
      p = Pret(a[1], "10"); Attendre(true, 1000); Quitter(); Verifie("on quitte Chut en pleine dictée : le son revient", Muet(null) == false, ""); Tuer(p);
    } finally { if (!chut.HasExited) Quitter(); Tuer(son); Tuer(son2); Tuer(micro); }
    Console.WriteLine(total + " essais, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; }
  static void Quitter() { Lancer(exe[0], "--quitter").WaitForExit(6000); if (!chut.WaitForExit(3000)) chut.Kill(); } } }
