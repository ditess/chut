// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.


// Les captures de la fiche du Store, agrandies une fois et demie, avec des données inventées. Usage : Captures.exe <dossier>
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
namespace Chut { static class Captures {
  const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic; static string dossier;
  static void Attendre(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
  static void Mettre(object o, string champ, object v) { o.GetType().GetField(champ, Prive).SetValue(o, v); }
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr d, int f);
  [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr apres, int x, int y, int l, int t, uint f);
  // Le rendu de la carte graphique, pas celui de WPF en mémoire : lui réduit les grandes images, et le ruban devient flou.
  static void Prendre(Window w, string nom) { IntPtr h = new System.Windows.Interop.WindowInteropHelper(w).Handle; using (var b = new System.Drawing.Bitmap((int)w.ActualWidth, (int)w.ActualHeight, System.Drawing.Imaging.PixelFormat.Format24bppRgb)) { using (var g = System.Drawing.Graphics.FromImage(b)) { IntPtr d = g.GetHdc(); PrintWindow(h, d, 2); g.ReleaseHdc(d); } b.Save(Path.Combine(dossier, nom + ".png")); Console.WriteLine(nom + " : " + b.Width + " x " + b.Height); } }
  static void Etat(Moteur m, Etat e, string appli, bool vocal) { Mettre(m, "etatActuel", (int)e); Mettre(m, "appliActuelle", appli); Mettre(m, "discordEnVocal", vocal); }
  [STAThread] static void Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false); dossier = a[0]; Directory.CreateDirectory(dossier); Ruban.FinesseMini = 2; Paquet.PourCapture = true; new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown }; Reglages.DiscordRegle = true;
    var m = new Moteur(new[] { "personne" }, new[] { "personne" }, Touche.F24, 300000); var h = (List<DicteePassee>)m.GetType().GetField("historique", Prive).GetValue(m); foreach (int min in new[] { 51, 47, 46, 38, 33, 21, 20, 19, 12, 5, 2 }) h.Add(new DicteePassee { Appli = "Claude", Debut = DateTime.Now.AddMinutes(-min), Duree = TimeSpan.FromSeconds(12 + min) });
    var noms = (Dictionary<string, string>)m.GetType().GetField("noms", Prive).GetValue(m); var vues = (Dictionary<string, string>)m.GetType().GetField("vues", Prive).GetValue(m); foreach (var p in new[] { new[] { "claude", "Claude", @"C:\\Applis\\claude.exe" }, new[] { "chrome", "Google Chrome", @"C:\\Applis\\chrome.exe" }, new[] { "chatgpt", "ChatGPT", @"C:\\Applis\\chatgpt.exe" }, new[] { "obs64", "OBS Studio", @"C:\\Applis\\obs64.exe" } }) { noms[p[0]] = p[1]; vues[p[0]] = p[2]; }
    Reglages.ChoisirAppli("chatgpt", true); Reglages.ChoisirAppli("obs64", false);
    var w = new Accueil(m, delegate { }) { ShowInTaskbar = false, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = 200, Top = 30 };
    Etat(m, Chut.Etat.Ouvert, null, true); w.Width = 1500; w.Height = 960; ((FrameworkElement)w.Content).LayoutTransform = new ScaleTransform(1.5, 1.5); w.SourceInitialized += delegate { SetWindowPos(new System.Windows.Interop.WindowInteropHelper(w).Handle, new IntPtr(1), 0, 0, 0, 0, 0x13); }; w.Show(); Attendre(1500); // derrière les autres fenêtres : on ne gêne personne
    w.Ruban.Figer(82, 0); Attendre(300); Prendre(w, "1-discord-t-entend");
    Mettre(m.GetType().GetField("verificateur", Prive).GetValue(m), "constat", (int)Constat.Coupe); Etat(m, Chut.Etat.Coupe, "Claude", true); Attendre(1500); w.Ruban.Figer(82, 1); Attendre(300); Prendre(w, "2-discord-coupe");
    Etat(m, Chut.Etat.Ouvert, null, true); w.Aller(Page.Applis); Attendre(1600); Prendre(w, "3-tes-applis"); w.Aller(Page.Reglages); Attendre(1600); Prendre(w, "4-reglages"); w.Close(); } } }
