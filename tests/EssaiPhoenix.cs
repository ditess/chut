// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Le réglage automatique sur une fausse fenêtre de Phoenix, le Discord réécrit fin 2026 : même page, mais une autre sorte de fenêtre.
// Hors de l'écran et sans vraie touche : ne gêne personne. Ne prouve pas que le vrai Phoenix se laisse lire, seulement que Chut trouve sa fenêtre.
using System; using System.Diagnostics; using System.Runtime.InteropServices; using System.Threading; using System.Windows; using System.Windows.Automation; using System.Windows.Automation.Peers; using System.Windows.Automation.Provider; using System.Windows.Controls; using System.Windows.Interop; using System.Windows.Threading;
namespace Chut {
  // Un menu fermé dont la liste s'ouvre dans la page : ceux de Windows se referment tout seuls hors de l'écran.
  class MenuAction : Control { public string Texte; public Action Ouvrir; protected override AutomationPeer OnCreateAutomationPeer() { return new Pair(this); }
    class Pair : FrameworkElementAutomationPeer, IValueProvider, IExpandCollapseProvider { readonly MenuAction m; public Pair(MenuAction m) : base(m) { this.m = m; }
      protected override AutomationControlType GetAutomationControlTypeCore() { return AutomationControlType.ComboBox; } public override object GetPattern(PatternInterface p) { return p == PatternInterface.Value || p == PatternInterface.ExpandCollapse ? this : null; }
      public string Value { get { return m.Texte; } } public bool IsReadOnly { get { return true; } } public void SetValue(string v) { } public ExpandCollapseState ExpandCollapseState { get { return ExpandCollapseState.Collapsed; } } public void Collapse() { } public void Expand() { m.Dispatcher.BeginInvoke(m.Ouvrir); } } }
  class PagePhoenix : StackPanel {
    Button enregistre; TextBox champ; bool ecoute; public string Touche = "", Action = ""; public bool CroixFenetre, Ouverte = true;
    static T Nomme<T>(T e, string nom) where T : UIElement { AutomationProperties.SetName(e, nom); return e; }
    Button B(string nom, Action clic) { var b = Nomme(new Button { Content = nom, Height = 30 }, nom); b.Click += delegate { clic(); }; return b; }
    public PagePhoenix() {
      var barre = new StackPanel { Orientation = Orientation.Horizontal }; foreach (var n in new[] { "Minimiser", "Maximiser" }) barre.Children.Add(B(n, delegate { })); barre.Children.Add(B("Fermer", delegate { CroixFenetre = true; })); Children.Add(barre);
      var page = new StackPanel { Margin = new Thickness(0, 60, 0, 0) }; Children.Add(new ScrollViewer { Content = page });
      page.Children.Add(B("Fermer", delegate { Ouverte = false; page.Children.Clear(); })); page.Children.Add(B("Ajouter un raccourci clavier", delegate { Ajouter(page); })); }
    void Ajouter(StackPanel page) {
      var ligne = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 40, 0, 40) };
      var menu = Nomme(new MenuAction { Texte = "Non assigné", Width = 200, Height = 30 }, "Action du raccourci clavier"); ligne.Children.Add(menu);
      var liste = new ListBox(); foreach (var a in new[] { "Non assigné", "Appuyer-pour-parler (Normal)", "Appuyer-pour-rendre-muet", "Rendre muet" }) liste.Items.Add(new ListBoxItem { Content = a });
      menu.Ouvrir = delegate { if (!page.Children.Contains(liste)) page.Children.Add(liste); }; liste.SelectionChanged += delegate { menu.Texte = Action = (string)((ListBoxItem)liste.SelectedItem).Content; page.Children.Remove(liste); };
      ligne.Children.Add(champ = Nomme(new TextBox { IsReadOnly = true, Width = 100 }, "Aucun raccourci clavier"));
      ligne.Children.Add(enregistre = B("", delegate { ecoute = !ecoute; Dessiner(); })); Dessiner(); page.Children.Add(ligne); }
    void Dessiner() { string n = ecoute ? "Arrêter la saisie" : Touche == "" ? "Enregistrer le raccourci clavier" : "Modifier le raccourci clavier"; enregistre.Content = n; Nomme(enregistre, n); champ.Text = Touche; }
    public void Recevoir(string touche) { if (!ecoute) return; Touche = touche; ecoute = false; Dessiner(); } }

  static class EssaiPhoenix {
    static int echecs, total; static void Verifie(string nom, bool ok, string detail) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom + (detail == "" ? "" : "  [" + detail + "]")); }
    delegate IntPtr Procedure(IntPtr h, uint m, IntPtr w, IntPtr l); [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct CLASSE { public uint Style; public Procedure Proc; public int A, B; public IntPtr Instance, Icone, Curseur, Fond; public string Menu, Nom; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern ushort RegisterClassW(ref CLASSE c); [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DefWindowProcW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateWindowExW(uint ex, string classe, string nom, uint style, int x, int y, int l, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr p); [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr GetModuleHandleW(string n);
    static readonly Procedure proc = DefWindowProcW;
    [MTAThread] static int Main(string[] a) { Console.OutputEncoding = new System.Text.UTF8Encoding(false);
      PagePhoenix page = null; Dispatcher fil = null; var prete = new ManualResetEvent(false);
      var t = new Thread(delegate() { var c = new CLASSE { Proc = proc, Instance = GetModuleHandleW(null), Nom = "Zed::Window" }; RegisterClassW(ref c);
        var h = CreateWindowExW(0x08000080, c.Nom, "Faux Phoenix", 0x90000000, -4000, 100, 900, 700, IntPtr.Zero, IntPtr.Zero, c.Instance, IntPtr.Zero); // hors écran, sans jamais prendre la main
        page = new PagePhoenix(); new HwndSource(new HwndSourceParameters("page", 900, 700) { ParentWindow = h, WindowStyle = 0x50000000 }).RootVisual = page;
        fil = Dispatcher.CurrentDispatcher; fil.BeginInvoke(new Action(delegate { prete.Set(); }), DispatcherPriority.ApplicationIdle); Dispatcher.Run(); }) { IsBackground = true }; t.SetApartmentState(ApartmentState.STA); t.Start(); prete.WaitOne();
      var s = Stopwatch.StartNew(); var lue = new PageDiscord(new[] { Process.GetCurrentProcess().ProcessName }, delegate { return true; });
      var issue = Essayer(lue, fil, page);
      Verifie("Phoenix : tout se règle", issue == Issue.Regle && page.Touche == "F24" && page.Action == "Appuyer-pour-rendre-muet", issue + " en " + s.ElapsedMilliseconds + " ms, « " + page.Action + " » sur « " + page.Touche + " »");
      Verifie("  la page est fermée, pas la fenêtre de Discord", !page.Ouverte && !page.CroixFenetre, "");
      Verifie("  son bouton micro, jamais vérifié, n'est pas cru", BoutonDiscord.Fenetres(new[] { Process.GetCurrentProcess().ProcessName }).Count == 0, "");
      Console.WriteLine(total + " essais, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; }
    static Issue Essayer(PageDiscord lue, Dispatcher fil, PagePhoenix page) { return new ReglageAuto(lue, "F24", delegate { fil.Invoke(new Action(delegate { page.Recevoir("F24"); })); }, Thread.Sleep, delegate { return Environment.TickCount; }, delegate { return false; }, delegate(PasAuto p) { Console.WriteLine("         étape : " + p); }).Faire(); }
  } }
