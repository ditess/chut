// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// L'écran « J'accepte » : rien ne se passe sans clic, puis chaque issue mène au bon écran. À compiler avec TestsReglage.cs, pour sa fausse page.
using System; using System.Collections.Generic; using System.Reflection; using System.Windows; using System.Windows.Automation.Peers; using System.Windows.Automation.Provider; using System.Windows.Controls; using System.Windows.Media; using System.Windows.Threading;
namespace Chut {
  class PageRapide : FaussePage, IPageDiscord { public bool Demandee; bool IPageDiscord.Demander() { Demandee = true; return Demander(); } IList<Element> IPageDiscord.Lire() { Frapper("F24"); return Lire(); } }
  static class TestsGuide {
  static int echecs, total; static Guide g; static bool fini; static PageRapide p;
  static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }
  static void Attendre(int ms) { var f = new DispatcherFrame(); var t = new DispatcherTimer(DispatcherPriority.Send) { Interval = TimeSpan.FromMilliseconds(ms) }; t.Tick += delegate { t.Stop(); f.Continue = false; }; t.Start(); Dispatcher.PushFrame(f); }
  static void Chercher<T>(DependencyObject o, List<T> l) where T : UIElement { for (int i = 0; i < VisualTreeHelper.GetChildrenCount(o); i++) { var e = VisualTreeHelper.GetChild(o, i); var x = e as T; if (x != null && x.IsVisible) l.Add(x); Chercher(e, l); } }
  static Pilule Bouton(string debut) { var l = new List<Pilule>(); Chercher(g, l); return l.Find(delegate(Pilule b) { return ((b.Content as string) ?? "").Replace('\u2019', '\'').Replace('\u00a0', ' ').StartsWith(debut); }); }
  static bool Dit(string texte) { var l = new List<TextBlock>(); Chercher(g, l); return l.Exists(delegate(TextBlock t) { return t.Text.Replace('\u2019', '\'').Replace('\u00a0', ' ').Contains(texte); }); }
  static void Cliquer(string debut) { var b = Bouton(debut); if (b == null) { Verifie("bouton « " + debut + " » présent", false); return; } ((IInvokeProvider)new ButtonAutomationPeer(b).GetPattern(PatternInterface.Invoke)).Invoke(); Attendre(250); }
  static bool Voir(string texte) { for (int i = 0; i < 40; i++) { if (Dit(texte)) return true; Attendre(200); } return false; }
  static void Neuf(Moteur m) { if (g != null) g.Close(); fini = false; Reglages.DiscordRegle = false; p = new PageRapide(); g = new Guide(m, delegate { fini = true; }) { Topmost = false, ShowActivated = false, ShowInTaskbar = false }; g.SizeChanged += delegate { g.Left = -4000; }; g.OuvrirPage = delegate { return p; }; g.Show(); g.Left = -4000; Attendre(400); }
  [STAThread] static int Main() { Console.OutputEncoding = new System.Text.UTF8Encoding(false); new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
    var m = new Moteur(new[] { "personne" }, new[] { "personne" }, Touche.F24, 300000);
    Neuf(m); Attendre(800); Verifie("sans clic, Chut ne touche à rien", !p.Demandee && p.Clics == 0 && Bouton("J'accepte") != null);
    Cliquer("J'accepte"); Verifie("« J'accepte » : Discord est réglé", Voir("C'EST RÉGLÉ") && p.Lignes.Count == 1 && p.Lignes[0].Cle == "F24" && Reglages.DiscordRegle); Cliquer("Terminer"); Verifie("puis l'accueil s'ouvre", fini);
    Neuf(m); p.Absent = true; Cliquer("J'accepte"); Verifie("Discord absent : on le dit, et on peut réessayer", Voir("DISCORD DORT") && Bouton("Réessayer") != null && !Reglages.DiscordRegle); p.Absent = false; Cliquer("Réessayer"); Verifie("deuxième essai réussi", Voir("C'EST RÉGLÉ"));
    Neuf(m); p.SansMenu = true; Cliquer("J'accepte"); Verifie("bloqué au milieu : à la personne de finir", Voir("À TOI DE FINIR") && !Reglages.DiscordRegle); Cliquer("Montre-moi"); Verifie("elle reprend à l'étape 2", Bouton("C'est fait") != null && Dit("Une ligne « Non assigné »"));
    Neuf(m); p.OuvreApres = 0; Cliquer("J'accepte"); Verifie("pendant le réglage : on peut arrêter", Dit("NE TOUCHE À RIEN") && Bouton("Arrêter") != null); Cliquer("Arrêter"); Verifie("arrêté : retour à la question, sans un clic dans Discord", Voir("ON RÈGLE DISCORD") && p.Clics == 0);
    Neuf(m); p.OuvreApres = 0; Cliquer("J'accepte"); g.Close(); g = null; Attendre(600); Verifie("fenêtre fermée en plein réglage : tout s'arrête", p.Clics == 0);
    Neuf(m); p.CroixAbsente = true; Cliquer("J'accepte"); Verifie("paramètres restés ouverts : on demande de les fermer", Voir("PRESQUE FINI")); Cliquer("C'est fermé"); Verifie("puis c'est réglé", Voir("C'EST RÉGLÉ")); g.Close();
    Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
