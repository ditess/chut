// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;

namespace Chut
{
    /// <summary>
    /// Le bouton micro dans la fenêtre de Discord, lu par l'accessibilité de Windows, comme le ferait un lecteur d'écran.
    /// Ne regarde que les boutons à deux états, jamais les messages, et ne clique sur rien.
    /// Réduit ou entièrement recouvert, Discord obéit toujours mais ne redessine plus : son bouton ment, on ne le lit pas.
    /// </summary>
    class BoutonDiscord : IBoutonMicro
    {
        // Les noms vérifiés dans Discord. Dans une autre langue, on le reconnaît à sa place.
        static readonly HashSet<string> nomsConnus = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "Rendre muet", "Mute" };

        const int RedessinMs = 700;

        readonly string[] discord;
        AutomationElement bouton;
        IntPtr fenetreDuBouton;
        int figeeA = Environment.TickCount - RedessinMs;

        /// <param name="discord">Débuts de noms acceptés pour le programme Discord.</param>
        public BoutonDiscord(IEnumerable<string> discord) { this.discord = new List<string>(discord).ToArray(); }

        public bool? Coupe()
        {
            // Deux essais : Discord redessine parfois son bouton, l'ancien devient alors invalide.
            for (int essai = 0; essai < 2; essai++)
            {
                try
                {
                    if (bouton == null) bouton = Chercher();
                    if (bouton == null) return null;
                    if (!Visible(fenetreDuBouton)) figeeA = Environment.TickCount;
                    // Tout juste réaffichée, elle montre encore l'ancien état un instant.
                    if (unchecked(Environment.TickCount - figeeA) < RedessinMs) return null;
                    return Etat(bouton) == ToggleState.On;
                }
                catch (Exception e) { if (!Attendue(e)) throw; bouton = null; }
            }
            return null;
        }

        /// <summary>La page des raccourcis de Discord est ouverte : tant qu'elle l'est, il les ignore tous.</summary>
        public bool PageRaccourcisOuverte()
        {
            try
            {
                foreach (var fenetre in Fenetres(discord))
                    foreach (AutomationElement e in Bascules(fenetre))
                        if (e.Cached.Name.IndexOf("raccourci clavier", StringComparison.OrdinalIgnoreCase) >= 0 || e.Cached.Name.IndexOf("keybind", StringComparison.OrdinalIgnoreCase) >= 0) return true;
            }
            catch (Exception e) { if (!Attendue(e)) throw; }
            return false;
        }

        static AutomationElementCollection Bascules(IntPtr fenetre)
        {
            var infos = new CacheRequest();
            infos.Add(AutomationElement.NameProperty);
            infos.Add(AutomationElement.BoundingRectangleProperty);
            using (infos.Activate())
                return AutomationElement.FromHandle(fenetre).FindAll(TreeScope.Descendants, new AndCondition(new PropertyCondition(AutomationElement.IsTogglePatternAvailableProperty, true), new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button)));
        }

        // Au moins un point de la fenêtre se voit à l'écran : Discord redessine donc ses boutons.
        public static bool Visible(IntPtr fenetre)
        {
            const int Points = 8, Racine = 2;
            RECT r;
            if (!IsWindowVisible(fenetre) || IsIconic(fenetre) || !GetWindowRect(fenetre, out r)) return false;
            for (int i = 1; i < Points; i++)
                for (int j = 1; j < Points; j++)
                    if (GetAncestor(WindowFromPoint(new POINT { X = r.Gauche + (r.Droite - r.Gauche) * i / Points, Y = r.Haut + (r.Bas - r.Haut) * j / Points }), Racine) == fenetre) return true;
            return false;
        }

        static ToggleState Etat(AutomationElement e) { return ((TogglePattern)e.GetCurrentPattern(TogglePattern.Pattern)).Current.ToggleState; }

        AutomationElement Chercher()
        {
            var parFenetre = new Dictionary<IntPtr, AutomationElementCollection>();
            foreach (var fenetre in Fenetres(discord)) parFenetre[fenetre] = Bascules(fenetre);

            // Le nom exact d'abord, dans toutes les fenêtres : un appel détaché a aussi des boutons.
            foreach (var f in parFenetre)
                foreach (AutomationElement e in f.Value)
                    if (nomsConnus.Contains(e.Cached.Name)) { fenetreDuBouton = f.Key; return e; }

            // Autre langue : le micro et le casque sont les seules bascules jumelles posées côte à côte.
            foreach (var f in parFenetre)
                for (int i = 0; i + 1 < f.Value.Count; i++)
                {
                    var trouvees = f.Value;
                    var a = trouvees[i].Cached.BoundingRectangle;
                    var b = trouvees[i + 1].Cached.BoundingRectangle;
                    if (a.Width > 0 && a.Size == b.Size && a.Top == b.Top && b.Left > a.Left && b.Left - a.Right < 2 * a.Width) { fenetreDuBouton = f.Key; return trouvees[i]; }
                }
            return null;
        }

        /// <summary>Les fenêtres du Discord que Chut connaît bien, même cachées.</summary>
        public static List<IntPtr> Fenetres(string[] discord) { return Celles(discord, delegate(IntPtr h) { return Classe(h) == "Chrome_WidgetWin_1"; }); }

        /// <summary>
        /// Les grandes fenêtres que Discord montre à l'écran, de n'importe quelle sorte : fin 2026, Discord a commencé à changer d'appli, et la nouvelle (« Phoenix ») a une autre fenêtre.
        /// La petite fenêtre de démarrage ne compte pas.
        /// </summary>
        public static List<IntPtr> Grandes(string[] discord)
        {
            const int LargeurMin = 500, HauteurMin = 300;
            return Celles(discord, delegate(IntPtr h)
            {
                RECT r;
                if (!IsWindowVisible(h) || IsIconic(h) || !GetWindowRect(h, out r)) return false;
                double echelle = Echelle(h);
                return r.Droite - r.Gauche >= LargeurMin * echelle && r.Bas - r.Haut >= HauteurMin * echelle;
            });
        }

        public static string Classe(IntPtr fenetre)
        {
            var classe = new StringBuilder(64);
            GetClassName(fenetre, classe, classe.Capacity);
            return classe.ToString();
        }

        // GetDpiForWindow n'existe que depuis Windows 10.
        static double Echelle(IntPtr h)
        {
            try { return Math.Max(1, GetDpiForWindow(h) / 96.0); }
            catch (EntryPointNotFoundException) { return 1; }
        }

        static List<IntPtr> Celles(string[] discord, Predicate<IntPtr> voulue)
        {
            var fenetres = new List<IntPtr>();
            EnumWindows(delegate(IntPtr h, IntPtr inutile)
            {
                if (!voulue(h)) return true;
                uint pid;
                GetWindowThreadProcessId(h, out pid);
                string nom = System.IO.Path.GetFileNameWithoutExtension(SurveillantMicro.CheminDuProcessus(pid));
                foreach (var debut in discord)
                    if (nom.StartsWith(debut, StringComparison.OrdinalIgnoreCase)) { fenetres.Add(h); break; }
                return true;
            }, IntPtr.Zero);
            return fenetres;
        }

        public static bool Attendue(Exception e) { return e is ElementNotAvailableException || e is InvalidOperationException || e is COMException || e is TimeoutException || e is ArgumentException; }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Gauche, Haut, Droite, Bas; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h, uint lien);
        delegate bool VoirFenetre(IntPtr h, IntPtr inutile);
        [DllImport("user32.dll")] static extern bool EnumWindows(VoirFenetre voir, IntPtr inutile);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder nom, int taille);
    }

    /// <summary>Fait travailler le garant sur son propre fil : un Discord figé ne doit jamais ralentir la touche.</summary>
    class Verificateur
    {
        const int RelectureMs = 1000, RappelsMax = 8;

        readonly Garant garant;
        readonly BoutonDiscord bouton;
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        readonly EventWaitHandle reveil;
        readonly Thread fil;
        volatile bool voulu, regarder, arret, occupe;
        volatile int constat, fin, demande, dernierEtat = Inconnu;
        int traitee;
        const int Inconnu = 0, Ouvert = 1, Muet = 2;

        /// <param name="reveil">Signalé à chaque changement.</param>
        public Verificateur(IEnumerable<string> discord, EventWaitHandle reveil)
        {
            this.reveil = reveil;
            bouton = new BoutonDiscord(discord);
            garant = new Garant(bouton, Thread.Sleep, delegate { return voulu && traitee == demande; });
            fil = new Thread(Boucler) { IsBackground = true, Name = "Chut vérifie" };
        }

        public Constat Constat { get { return (Constat)constat; } }
        public Fin Fin { get { return (Fin)fin; } }

        volatile bool pageOuverte;

        /// <summary>La page des raccourcis de Discord était ouverte : c'est elle qui l'empêche de se couper.</summary>
        public bool PageOuverte { get { return pageOuverte; } private set { pageOuverte = value; } }

        /// <summary>La réouverture n'est pas encore vérifiée.</summary>
        public bool Occupe { get { return occupe; } }

        /// <summary>L'état du bouton au dernier regard : vrai muet, faux ouvert, null inconnu.</summary>
        public bool? DernierEtat { get { int e = dernierEtat; return e == Inconnu ? (bool?)null : e == Muet; } }

        public void Demarrer() { fil.Start(); }

        /// <summary>Relit le bouton. La première fois est la plus lente : autant la faire avant d'en avoir besoin.</summary>
        public void Regarder() { regarder = true; signal.Set(); }

        public void Couper()
        {
            constat = (int)Constat.EnAttente;
            demande++;
            occupe = voulu = true;
            signal.Set();
        }

        public void Rouvrir() { voulu = false; signal.Set(); }

        public void Arreter()
        {
            arret = true;
            Rouvrir();
            if (fil.IsAlive) fil.Join(4000);
        }

        void Boucler()
        {
            bool assure = false;
            int rappels = 0;

            while (true)
            {
                if (voulu && !assure)
                {
                    assure = true;
                    traitee = demande;
                    fin = (int)Fin.Rouvert;
                    var resultat = Constat.Illisible;
                    PageOuverte = false;
                    Essayer(delegate
                    {
                        resultat = garant.Assurer();
                        // Bouton figé, mais on sait que la touche est ignorée : autant le dire.
                        if (resultat != Constat.Coupe && bouton.PageRaccourcisOuverte())
                        {
                            PageOuverte = true;
                            resultat = Constat.PasCoupe;
                        }
                    });
                    if (traitee == demande) constat = (int)resultat;
                    reveil.Set();
                }
                else if (assure && (!voulu || traitee != demande))
                {
                    assure = false;
                    rappels = 0;
                    Rendre();
                    occupe = voulu;
                    reveil.Set();
                }
                else if (arret) return;
                else
                {
                    if (!voulu) occupe = false;
                    bool aSuivre = assure || fin != (int)Fin.Rouvert;
                    bool reveille = signal.WaitOne(aSuivre ? RelectureMs : Timeout.Infinite);
                    if (regarder) { regarder = false; Lire(); }
                    if (reveille) continue;

                    if (assure) Relire();
                    // On le rappelle quelques secondes, pas indéfiniment : c'est peut-être voulu.
                    else if (Lire() != true || ++rappels >= RappelsMax) fin = (int)Fin.Rouvert;
                    reveil.Set();
                }
            }
        }

        void Rendre()
        {
            var resultat = Fin.Rouvert;
            Essayer(delegate { resultat = garant.Rendre(); });
            fin = (int)resultat;
        }

        // Pendant la dictée, l'état peut changer : la personne se démute, ou Discord réagit enfin.
        void Relire()
        {
            bool? muet = Lire();
            if (muet == null) return;
            if (muet == false) constat = (int)Constat.PasCoupe;
            else constat = (int)Constat.Coupe;
        }

        bool? Lire()
        {
            bool? muet = null;
            Essayer(delegate { muet = bouton.Coupe(); });
            dernierEtat = muet == null ? Inconnu : muet.Value ? Muet : Ouvert;
            return muet;
        }

        // La vérification est un filet : si elle casse, la touche continue de faire son travail.
        static void Essayer(Action action)
        {
            try { action(); }
            catch (Exception e) { Journal.Ecrire("vérification de Discord impossible : " + e.Message); }
        }
    }
}
