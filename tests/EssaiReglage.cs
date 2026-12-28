// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Le réglage automatique, de bout en bout, sur une fausse page Discord ouverte dans Edge. Le vrai Discord n'est pas touché.
// Usage : EssaiReglage.exe <msedge.exe> <FausseDiscord.html> <dossier de profil jetable> [cas]
using System; using System.Collections.Generic; using System.Diagnostics; using System.Runtime.InteropServices; using System.Threading;
namespace Chut { static class EssaiReglage {
  static int echecs, total;
  static void Verifie(string nom, bool ok, string detail) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom + (detail == "" ? "" : "  [" + detail + "]")); }
  // La fenêtre d'essai passe devant : on attend que la personne ne touche plus à rien.
  [StructLayout(LayoutKind.Sequential)] struct REPOS { public uint Taille, Heure; } [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref REPOS r);
  static bool Calme() { for (int i = 0; i < 600; i++) { var r = new REPOS { Taille = 8 }; GetLastInputInfo(ref r); if (unchecked((uint)Environment.TickCount - r.Heure) > 4000) return true; Thread.Sleep(300); } return false; }
  static string Lignes(PageDiscord p) { var s = new List<string>(); foreach (var e in p.Lire() ?? new Element[0]) s.Add(e.Nature + ":" + e.Nom + (string.IsNullOrEmpty(e.Valeur) ? "" : "=" + e.Valeur) + (e.Allume == null ? "" : e.Allume.Value ? "(on)" : "(off)")); return string.Join(" | ", s.ToArray()); }
  static void Cas(string[] a, string nom, string options, Issue attendue) {
    var noms = new[] { "msedge" }; if (BoutonDiscord.Fenetres(noms).Count > 0) { Console.WriteLine("  Edge est déjà ouvert : essai annulé"); echecs++; return; }
    var touche = Touche.Nommee("F23"); if (!Calme()) { Console.WriteLine("  personne au repos : essai non fait, " + nom); echecs++; return; } var clavier = new ClavierWindows(); string fin = "";
    Action<string> lancer = delegate(string o) { Process.Start(new ProcessStartInfo(a[0], "--user-data-dir=\"" + a[2] + "\" --no-first-run --disable-sync --window-size=900,700 --app=\"" + new Uri(a[1]).AbsoluteUri + o + "\"") { UseShellExecute = false }); };
    var page = new PageDiscord(noms, delegate { if (BoutonDiscord.Fenetres(noms).Count == 0) lancer(options); return true; });
    var s = Stopwatch.StartNew(); long pret = 0;
    try {
      var issue = new ReglageAuto(page, touche.Nom, delegate { clavier.Envoyer(touche, true); Thread.Sleep(60); clavier.Envoyer(touche, false); fin = ""; }, Thread.Sleep, delegate { return Environment.TickCount; }, delegate { return false; }, delegate(PasAuto p) { if (p == PasAuto.Ajoute) pret = s.ElapsedMilliseconds; if (p == PasAuto.Verifie) fin = Lignes(page); }).Faire();
      Verifie(nom, issue == attendue, issue + ", " + (s.ElapsedMilliseconds - pret) + " ms une fois la page ouverte"); if (fin != "") Console.WriteLine("           " + fin);
      if (issue == Issue.Regle) { var apres = Lignes(page); Verifie("  la page est fermée, le brouillon de message n'est pas lu", !apres.Contains("brouillon") && !apres.Contains("Ajouter"), ""); }
      foreach (var p in Process.GetProcessesByName("msedge")) Verifie("  la croix de la fenêtre n'a pas été cliquée", p.MainWindowTitle != "CROIX CLIQUEE", "");
    } finally { foreach (var f in Process.GetProcessesByName("msedge")) if (f.MainWindowHandle != IntPtr.Zero && f.MainWindowTitle.Contains("Discord")) f.CloseMainWindow(); Thread.Sleep(1500); } }
  [MTAThread] static int Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false); string seul = a.Length > 3 ? a[3] : "";
    if (seul == "" || seul == "fr") Cas(a, "page vide, en français", "", Issue.Regle);
    if (seul == "" || seul == "en") Cas(a, "page en anglais", "?en", Issue.Regle);
    if (seul == "" || seul == "reste") Cas(a, "une ligne vide laissée en plan, et un autre raccourci", "?reste", Issue.Regle);
    if (seul == "" || seul == "sourd") Cas(a, "la touche n'est jamais attrapée", "?sourd", Issue.AEnregistrer);
    Console.WriteLine(total + " essais, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
