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
    w.Close(); Reglages.ChoisirAppli("essai", null); Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
