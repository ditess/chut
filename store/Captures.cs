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
    // L'option casque : la fenêtre entière, puis le même réglage affiché trois fois plus grand, pas une image agrandie.
    Reglages.Casque = true; Etat(m, Chut.Etat.Coupe, "ChatGPT", true); Attendre(1500); Prendre(w, "2-casque");
    var page = (FrameworkElement)w.Content; w.Width = 1290; w.Height = 470; page.Width = 1000; page.Height = 640; page.LayoutTransform = new ScaleTransform(3, 3); page.HorizontalAlignment = HorizontalAlignment.Right; page.VerticalAlignment = VerticalAlignment.Bottom; Attendre(900); Prendre(w, "2-casque-zoom");
    Reglages.Casque = false; page.Width = page.Height = double.NaN; page.HorizontalAlignment = HorizontalAlignment.Stretch; page.VerticalAlignment = VerticalAlignment.Stretch; page.LayoutTransform = new ScaleTransform(1.5, 1.5); w.Width = 1500; w.Height = 960; Attendre(600);
    Etat(m, Chut.Etat.Ouvert, null, true); w.Aller(Page.Applis); Attendre(1600); Prendre(w, "3-tes-applis"); w.Aller(Page.Reglages); Attendre(1600); Prendre(w, "4-reglages"); w.Close();
    // Le guide, étape par étape, sauf la troisième : elle tape une touche.
    var g = new Guide(m, delegate { }) { ShowInTaskbar = false, ShowActivated = false, Topmost = false, Width = 647 }; ((FrameworkElement)g.Content).LayoutTransform = new ScaleTransform(1.4, 1.4); g.SourceInitialized += delegate { SetWindowPos(new System.Windows.Interop.WindowInteropHelper(g).Handle, new IntPtr(1), 0, 0, 0, 0, 0x13); }; g.Show();
    foreach (int n in new[] { 0, 1, 3 }) { g.Aller(n); Attendre(1300); Prendre(g, "guide-" + (n + 1)); } g.Close();
    // La pastille, dessinée trois fois plus grand et prise à l'écran.
    foreach (var c in new[] { new { Nom = "pastille-coupe", Titre = "Discord coupé", Detail = "Claude", Ton = Ton.Coupe }, new { Nom = "pastille-rouvert", Titre = "Discord rouvert", Detail = (string)null, Ton = Ton.Ouvert } }) { var p = new Pastille(); p.Montrer(c.Titre, c.Detail, c.Ton, 0); Mettre(p, "u", Convert.ChangeType(3, p.GetType().GetField("u", Prive).FieldType)); Attendre(1100); RECT z; GetWindowRect(p.Handle, out z); using (var b = new System.Drawing.Bitmap(z.D - z.G, z.B - z.H)) { using (var gr = System.Drawing.Graphics.FromImage(b)) gr.CopyFromScreen(z.G, z.H, 0, 0, b.Size); b.Save(Path.Combine(dossier, c.Nom + ".png")); Console.WriteLine(c.Nom + " : " + b.Width + " x " + b.Height); } p.Dispose(); } }
  struct RECT { public int G, H, D, B; } [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r); } }
