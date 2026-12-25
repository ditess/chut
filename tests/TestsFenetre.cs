// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// La page Applis : un bouton doit rester le même entre l'appui et le relâchement de la souris, et chaque choix doit pouvoir être défait.
using System; using System.Collections.Generic; using System.Reflection; using System.Windows; using System.Windows.Automation.Peers; using System.Windows.Automation.Provider; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Threading;
namespace Chut { static class TestsFenetre {
  static int echecs, total; const BindingFlags Prive = BindingFlags.Instance | BindingFlags.NonPublic;
  static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }
  static void Attendre(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
  static void Chercher(DependencyObject o, List<Pilule> l) { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var e = VisualTreeHelper.GetChild(o, i); var p = e as Pilule; if (p != null) l.Add(p); Chercher(e, l); } }
  static Pilule Bouton(Accueil w, string texte) { var l = new List<Pilule>(); Chercher((StackPanel)typeof(Accueil).GetField("lignes", Prive).GetValue(w), l); return l.Find(delegate(Pilule p) { return (p.Content as string) == texte; }); }
  static void Cliquer(Pilule p) { ((IInvokeProvider)new ButtonAutomationPeer(p).GetPattern(PatternInterface.Invoke)).Invoke(); Attendre(300); }
  [STAThread] static int Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false); new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    Reglages.ChoisirAppli("essai", true);
    var m = new Moteur(new[] { "personne" }, new[] { "personne" }, Touche.F24, 300000); var w = new Accueil(m, delegate { }) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0 }; w.Show(); Attendre(300);
    var aller = typeof(Accueil).GetMethod("Basculer"); if (aller != null) aller.Invoke(w, new object[] { true }); else typeof(Accueil).GetMethod("Aller").Invoke(w, new[] { Enum.Parse(typeof(Accueil).Assembly.GetType("Chut.Page"), "Applis") }); Attendre(700);
    var avant = Bouton(w, "Automatique"); Attendre(500);
    Verifie("un clic lent tombe toujours sur le même bouton", avant != null && ReferenceEquals(avant, Bouton(w, "Automatique")));
    foreach (var suite in new[] { "Automatique", "Jamais", "Automatique", "Toujours", "Automatique" }) { Cliquer(Bouton(w, suite)); Verifie("choisir " + suite, Reglages.Appli("essai") == (suite == "Toujours" ? true : suite == "Jamais" ? false : (bool?)null) && Bouton(w, suite) != null); }
    // Le bouton Discord : le lien de l'appli, ou celui, plus récent, de l'annonce signée.
    var adresse = typeof(Accueil).GetProperty("AdresseDiscord", Prive); string base_ = (string)adresse.GetValue(w, null); Verifie("lien Discord sans mise à jour : celui de l'appli", base_ == "https://discord.gg/VgssaYAhF6");
    w.Close();
    // Une version est prête : le bouton apparaît. La fenêtre oubliée ne bloque pas l'installation, la fenêtre regardée si.
    var maj = new MiseAJour(delegate { return false; }); var w2 = new Accueil(m, delegate { }, maj) { ShowActivated = false, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.Manual, Left = -3000, Top = 0 }; w2.Show(); Attendre(400);
    var bouton = (Pilule)typeof(Accueil).GetField("nouveaute", Prive).GetValue(w2); var etape = typeof(MiseAJour).GetField("etape", Prive); Verifie("à jour : pas de bouton", bouton.Visibility == Visibility.Collapsed);
    Verifie("rien de reçu : le lien de l'appli", (string)adresse.GetValue(w2, null) == base_); typeof(MiseAJour).GetField("invitation", Prive).SetValue(maj, "https://discord.gg/nouveau"); Verifie("lien reçu : il remplace celui de l'appli", (string)adresse.GetValue(w2, null) == "https://discord.gg/nouveau");
    etape.SetValue(maj, (int)EtapeMaj.Prete); Attendre(300); Verifie("version prête : le bouton apparaît", bouton.Visibility == Visibility.Visible && bouton.IsEnabled); Cliquer(bouton); Verifie("il demande l'installation", (bool)typeof(MiseAJour).GetField("installerVite", Prive).GetValue(maj));
    etape.SetValue(maj, (int)EtapeMaj.Installe); Attendre(300); Verifie("pendant l'installation : plus cliquable", !bouton.IsEnabled); w2.Close();
    var v = new Vitrine(m, null, delegate { }); Verifie("aucune fenêtre : rien ne bloque", !v.Regardee); typeof(Vitrine).GetField("accueil", Prive).SetValue(v, w2); var quittee = typeof(Vitrine).GetField("quitteeA", Prive); var devant = typeof(Vitrine).GetField("devant", Prive);
    devant.SetValue(v, true); quittee.SetValue(v, Environment.TickCount - 3600000); Verifie("fenêtre au premier plan : on attend", v.Regardee); devant.SetValue(v, false); quittee.SetValue(v, Environment.TickCount - 60000); Verifie("quittée depuis une minute : on attend encore", v.Regardee); quittee.SetValue(v, Environment.TickCount - 301000); Verifie("oubliée depuis cinq minutes : ça ne bloque plus", !v.Regardee);
    Reglages.ChoisirAppli("essai", null); Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
