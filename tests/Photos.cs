// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Photographie les fenêtres, la pastille, le menu et les icônes, pour contrôler le rendu. Les fenêtres s'ouvrent hors de l'écran.
using System; using System.Collections.Generic; using System.IO; using System.Reflection; using System.Threading; using System.Windows; using System.Windows.Media; using System.Windows.Media.Imaging; using System.Windows.Threading;
namespace Chut { static class Photos {
  static string dossier;
  static void Attendre(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
  static void Prendre(Window w, string nom) { var r = (FrameworkElement)w.Content; var b = new RenderTargetBitmap((int)w.ActualWidth, (int)w.ActualHeight, 96, 96, PixelFormats.Pbgra32); var d = new DrawingVisual(); using (var dc = d.RenderOpen()) { dc.DrawRectangle(w.Background, null, new Rect(0, 0, w.ActualWidth, w.ActualHeight)); dc.DrawRectangle(new VisualBrush(r) { Stretch = Stretch.None, AlignmentX = AlignmentX.Left, AlignmentY = AlignmentY.Top, ViewboxUnits = BrushMappingMode.Absolute, Viewbox = new Rect(0, 0, w.ActualWidth, w.ActualHeight) }, null, new Rect(0, 0, w.ActualWidth, w.ActualHeight)); } b.Render(d); var e = new PngBitmapEncoder(); e.Frames.Add(BitmapFrame.Create(b)); using (var s = File.Create(Path.Combine(dossier, nom + ".png"))) e.Save(s); }
  static void Mettre(object o, string champ, object v) { o.GetType().GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(o, v); }
  static object Lire(object o, string champ) { return o.GetType().GetField(champ, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(o); }
  static void Etat(Moteur m, Etat e, string appli, bool vocal) { Mettre(m, "etatActuel", (int)e); Mettre(m, "appliActuelle", appli); Mettre(m, "discordEnVocal", vocal); }
  static void Voir(Moteur m, string cle, string nom, string chemin) { ((Dictionary<string, string>)Lire(m, "noms"))[cle] = nom; ((Dictionary<string, string>)Lire(m, "vues"))[cle] = chemin; }
  [STAThread] static void Main(string[] a) { dossier = a[0]; new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    var m = new Moteur(new[] { "personne" }, new[] { "personne" }, Touche.F24, 300000); Reglages.DiscordRegle = true;
    Voir(m, "claude", "Claude", @"C:\a\claude.exe"); Voir(m, "chrome", "Google Chrome", @"C:\a\chrome.exe"); Voir(m, "chatgpt", "ChatGPT", @"C:\a\ChatGPT.exe"); Voir(m, "valorant", "VALORANT", @"C:\Riot Games\VALORANT.exe"); Voir(m, "obs64", "OBS Studio", @"C:\a\obs64.exe"); Reglages.ChoisirAppli("chatgpt", true); Reglages.ChoisirAppli("obs64", false);
    var h = (List<DicteePassee>)Lire(m, "historique"); var alea = new Random(4); foreach (int min in new[] { 51, 47, 46, 38, 33, 21, 20, 19, 12, 5, 2 }) h.Add(new DicteePassee { Appli = alea.Next(2) == 0 ? "Claude" : "Google Chrome", Debut = DateTime.Now.AddMinutes(-min), Duree = TimeSpan.FromSeconds(alea.Next(4, 40)) });
    var planche = new DrawingVisual(); using (var dc = planche.RenderOpen()) for (int i = 0; i < 3; i++) { var r = new Ruban { Width = 1000, Height = 640 }; var g2 = new System.Windows.Controls.Grid { Width = 1000, Height = 640, Background = new SolidColorBrush(Encre.Fond) }; g2.Children.Add(r); g2.Measure(new Size(1000, 640)); g2.Arrange(new Rect(0, 0, 1000, 640)); r.Figer(82 + i * 1.3, i == 2 ? 1 : 0); var b2 = new RenderTargetBitmap(2000, 1280, 192, 192, PixelFormats.Pbgra32); b2.Render(g2); dc.DrawImage(new CroppedBitmap(b2, new Int32Rect(1040, 0, 960, 1280)), new Rect(i * 970, 0, 960, 1280)); }
    var pl = new RenderTargetBitmap(2900, 1280, 96, 96, PixelFormats.Pbgra32); pl.Render(planche); var pe = new PngBitmapEncoder(); pe.Frames.Add(BitmapFrame.Create(pl)); using (var fs = File.Create(Path.Combine(dossier, "ruban.png"))) pe.Save(fs); if (a.Length > 1 && a[1] == "ruban") return;
    if (a.Length > 1 && a[1] == "installateur") { var v = new Version(4, 3, 0);
      Func<string, Action<FenetreInstallation>, bool> voir = delegate(string nom, Action<FenetreInstallation> faire) { var w = new FenetreInstallation(false); w.Accueillir(null, v); w.Show(); faire(w); Attendre(1500); Prendre(w, nom); w.Close(); return true; };
      voir("i1_neuf", delegate(FenetreInstallation w) { }); voir("i2_maj", delegate(FenetreInstallation w) { w.Accueillir(new Version(4, 1, 0), v); }); voir("i3_dejala", delegate(FenetreInstallation w) { w.Accueillir(v, v); w.Ruban.Eteint = false; w.Ruban.Figer(82, 0); });
      voir("i4_encours", delegate(FenetreInstallation w) { w.Ruban.Figer(82, 0.55); }); voir("i5_fini", delegate(FenetreInstallation w) { w.Ruban.Figer(82, 0); w.Finir(true); }); voir("i6_depart", delegate(FenetreInstallation w) { w.Ruban.Figer(82, 0); w.DemanderDepart(); }); voir("i7_adieu", delegate(FenetreInstallation w) { w.DireAdieu(); });
      voir("i8_rate", delegate(FenetreInstallation w) { w.Rater("Un ancien Chut est encore ouvert. Fais un clic droit sur sa bulle près de l'horloge, Quitter, puis réessaie.", delegate { }); }); return; }
    if (a.Length < 2 || a[1] != "guide") {
      var w = new Accueil(m, delegate { }) { WindowStartupLocation = WindowStartupLocation.Manual, Left = -4000, Top = 0, ShowActivated = false, ShowInTaskbar = false };
      Etat(m, Chut.Etat.Ouvert, null, true); w.Show(); Attendre(1500); Prendre(w, "a1_ouvert");
      Etat(m, Chut.Etat.Coupe, "Google Chrome", true); Mettre(Lire(m, "verificateur"), "constat", (int)Constat.Coupe); Attendre(330); Prendre(w, "a2_transition"); Attendre(1400); Prendre(w, "a3_coupe");
      Etat(m, Chut.Etat.PasCoupe, "Claude", true); Mettre(m, "raison", "ferme ses paramètres"); Attendre(1500); Prendre(w, "a4_alerte");
      Etat(m, Chut.Etat.Ouvert, null, false); Attendre(1500); Prendre(w, "a5_horsvocal");
      w.Aller(Page.Applis); Attendre(1500); Prendre(w, "a6_applis"); w.Aller(Page.Reglages); Attendre(1500); Prendre(w, "a7_reglages"); w.Close(); }
    if (a.Length < 2 || a[1] != "accueil") {
      var g = new Guide(m, delegate { }) { Topmost = false, ShowActivated = false, ShowInTaskbar = false }; g.SizeChanged += delegate { g.Left = -4000; g.Top = 0; }; g.Show(); g.Left = -4000;
      for (int i = 0; i < 4; i++) { g.Aller(i); if (i == 1) { Attendre(160); Prendre(g, "g_transition"); } Attendre(900); Prendre(g, "g" + (i + 1)); }
      typeof(Guide).GetMethod("Echouer", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(g, null); Attendre(900); Prendre(g, "g5_echec"); g.Close(); } } } }
