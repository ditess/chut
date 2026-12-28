// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Automation;

namespace Chut
{
    /// <summary>
    /// La vraie page des raccourcis, lue et actionnée par l'accessibilité de Windows, comme le ferait un lecteur d'écran.
    /// Ne sert que pendant le réglage accepté par la personne. Ne lit que les boutons, les menus et les champs des paramètres, jamais les salons ni les messages.
    /// </summary>
    class PageDiscord : IPageDiscord
    {
        readonly string[] discord;
        readonly Func<bool> ouvrir;
        // Écrits comme Discord les montre : c'est Windows qui compare.
        static readonly string[] Actions = { "Appuyer-pour-rendre-muet", "Push to Mute" };
        IntPtr fenetre, pageDe;
        AutomationElement page;

        /// <param name="discord">Débuts de noms acceptés pour le programme Discord.</param>
        /// <param name="ouvrir">Ouvre la page. Faux si Discord n'est pas installé.</param>
        public PageDiscord(IEnumerable<string> discord, Func<bool> ouvrir)
        {
            this.discord = new List<string>(discord).ToArray();
            this.ouvrir = ouvrir;
        }

        public bool Demander() { return ouvrir(); }

        public bool Visible { get { return BoutonDiscord.Grandes(discord).Count > 0; } }

        public string Resume()
        {
            var vues = new List<string>();
            foreach (var f in BoutonDiscord.Grandes(discord))
            {
                int boutons = 0, raccourcis = 0;
                try
                {
                    var infos = new CacheRequest();
                    infos.Add(AutomationElement.NameProperty);
                    using (infos.Activate())
                        foreach (AutomationElement e in AutomationElement.FromHandle(f).FindAll(TreeScope.Descendants, De(ControlType.Button)))
                        {
                            boutons++;
                            string nom = ReglageAuto.Simple(e.Cached.Name);
                            if (nom.Contains("raccourci") || nom.Contains("keybind")) raccourcis++;
                        }
                }
                catch (Exception e) { if (!BoutonDiscord.Attendue(e)) throw; }
                vues.Add(BoutonDiscord.Classe(f) + ", " + boutons + " boutons dont " + raccourcis + " de raccourci");
            }
            return vues.Count == 0 ? "aucune fenêtre" : string.Join(" ; ", vues.ToArray());
        }

        public IList<Element> Lire()
        {
            var fenetres = BoutonDiscord.Grandes(discord);
            foreach (var f in fenetres)
            {
                try
                {
                    var lus = LirePage(f);
                    if (lus == null) continue;
                    fenetre = f;
                    return lus;
                }
                catch (Exception e) { if (!BoutonDiscord.Attendue(e)) throw; page = null; } // en train de changer : on relira
            }
            return fenetres.Count == 0 ? null : new Element[0];
        }

        // Null si cette fenêtre ne montre pas la page. Discord laisse ses salons et ses amis lisibles derrière ses paramètres : on ne lit que ceux-ci.
        List<Element> LirePage(IntPtr f)
        {
            for (int essai = 0; essai < 2; essai++)
            {
                if (page == null || pageDe != f)
                {
                    pageDe = f;
                    var ajouter = AutomationElement.FromHandle(f).FindFirst(TreeScope.Descendants, Nomme(ControlType.Button, ReglageAuto.Ajouter));
                    if (ajouter == null) { page = null; return null; }
                    page = Cadre(ajouter);
                }
                var lus = new List<Element>();
                Ajouter(page, lus, Nature.Bouton, De(ControlType.Button));
                if (!ReglageAuto.PageOuverte(lus)) { page = null; continue; } // refermée, ou redessinée ailleurs
                Ajouter(page, lus, Nature.Menu, De(ControlType.ComboBox));
                Ajouter(page, lus, Nature.Champ, De(ControlType.Edit));
                // La liste ouverte peut être dessinée hors du cadre : on n'y cherche que l'action voulue.
                Ajouter(AutomationElement.FromHandle(f), lus, Nature.Choix, new OrCondition(Nomme(ControlType.ListItem, Actions), Nomme(ControlType.MenuItem, Actions)));
                return lus;
            }
            return null;
        }

        // Le plus petit cadre autour du bouton « Ajouter » qui a aussi une croix : la fenêtre des paramètres.
        static AutomationElement Cadre(AutomationElement ajouter)
        {
            var croix = Nomme(ControlType.Button, ReglageAuto.Croix);
            var cadre = ajouter;
            for (int i = 0; i < 60; i++)
            {
                var parent = TreeWalker.ControlViewWalker.GetParent(cadre);
                if (parent == null || parent == AutomationElement.RootElement) break;
                cadre = parent;
                if (cadre.FindFirst(TreeScope.Descendants, croix) != null) break;
            }
            return cadre;
        }

        static Condition Nomme(ControlType type, string[] noms)
        {
            var l = new List<Condition>();
            foreach (var n in noms) l.Add(new PropertyCondition(AutomationElement.NameProperty, n, PropertyConditionFlags.IgnoreCase));
            return new AndCondition(De(type), new OrCondition(l.ToArray()));
        }

        static Condition De(ControlType type) { return new PropertyCondition(AutomationElement.ControlTypeProperty, type); }

        static void Ajouter(AutomationElement racine, List<Element> lus, Nature nature, Condition condition)
        {
            var infos = new CacheRequest();
            infos.Add(AutomationElement.NameProperty);
            infos.Add(AutomationElement.BoundingRectangleProperty);
            infos.Add(AutomationElement.IsTogglePatternAvailableProperty);
            infos.Add(TogglePattern.ToggleStateProperty);
            infos.Add(ValuePattern.ValueProperty);
            using (infos.Activate())
                foreach (AutomationElement e in racine.FindAll(TreeScope.Descendants, condition))
                {
                    var r = e.Cached.BoundingRectangle;
                    var bascule = nature == Nature.Bouton && true.Equals(e.GetCachedPropertyValue(AutomationElement.IsTogglePatternAvailableProperty));
                    lus.Add(new Element
                    {
                        Nature = nature,
                        Nom = e.Cached.Name,
                        Valeur = nature == Nature.Bouton && bascule ? null : e.GetCachedPropertyValue(ValuePattern.ValueProperty) as string,
                        Haut = r.IsEmpty ? -1e6 : r.Top,
                        Bas = r.IsEmpty ? -1e6 : r.Bottom,
                        Allume = bascule ? ToggleState.On.Equals(e.GetCachedPropertyValue(TogglePattern.ToggleStateProperty)) : (bool?)null,
                        Source = e
                    });
                }
        }

        public bool Actionner(Element element)
        {
            var e = (AutomationElement)element.Source;
            try
            {
                object p;
                if (e.TryGetCurrentPattern(ScrollItemPattern.Pattern, out p)) ((ScrollItemPattern)p).ScrollIntoView();
                if (element.Nature == Nature.Menu && e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out p)) ((ExpandCollapsePattern)p).Expand();
                else if (e.TryGetCurrentPattern(InvokePattern.Pattern, out p)) ((InvokePattern)p).Invoke();
                else if (e.TryGetCurrentPattern(TogglePattern.Pattern, out p)) ((TogglePattern)p).Toggle();
                else if (e.TryGetCurrentPattern(ExpandCollapsePattern.Pattern, out p)) ((ExpandCollapsePattern)p).Expand();
                else if (e.TryGetCurrentPattern(SelectionItemPattern.Pattern, out p)) ((SelectionItemPattern)p).Select();
                else return false;
                return true;
            }
            catch (Exception x) { if (!BoutonDiscord.Attendue(x)) throw; return false; }
        }

        // Échap ferme les paramètres de Discord. Seulement s'il est devant : ailleurs, la touche partirait dans une autre appli.
        public bool Fermer()
        {
            const ushort Echap = 0x1B, ScanEchap = 1;
            if (fenetre == IntPtr.Zero) return false;
            if (GetForegroundWindow() != fenetre) { SetForegroundWindow(fenetre); System.Threading.Thread.Sleep(150); }
            if (GetForegroundWindow() != fenetre) return false;
            ClavierWindows.Frapper(Echap, ScanEchap);
            return true;
        }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
    }
}
