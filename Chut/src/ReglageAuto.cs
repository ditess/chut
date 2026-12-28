// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Chut
{
    /// <summary>Menu : la liste fermée des actions, dont la valeur est l'action choisie. Choix : une ligne de cette liste ouverte.</summary>
    enum Nature { Bouton, Menu, Champ, Choix }

    /// <summary>Un élément de la page des raccourcis de Discord, tel que Windows le voit.</summary>
    class Element
    {
        public Nature Nature;
        public string Nom, Valeur;
        public double Haut, Bas;
        /// <summary>Pour un interrupteur : allumé ou éteint. Null pour les autres.</summary>
        public bool? Allume;
        public object Source;

        public double Milieu { get { return (Haut + Bas) / 2; } }
    }

    /// <summary>La page des raccourcis clavier de Discord.</summary>
    interface IPageDiscord
    {
        /// <summary>Demande à Discord d'ouvrir sa page. Faux : Discord n'est pas installé.</summary>
        bool Demander();
        /// <summary>Discord montre une vraie fenêtre, qu'on sache la lire ou non.</summary>
        bool Visible { get; }
        /// <summary>Ce que montre la page. Null : Discord n'a pas de fenêtre.</summary>
        IList<Element> Lire();
        /// <summary>Pour le journal, quand ça échoue : des nombres et des sortes de fenêtres, jamais un nom lu dans Discord.</summary>
        string Resume();
        bool Actionner(Element e);
        /// <summary>Le dernier recours, au clavier, quand la page n'a pas de croix.</summary>
        bool Fermer();
    }

    enum PasAuto { Ouvre, Ajoute, Enregistre, Verifie }

    enum Issue
    {
        Regle, DejaRegle,
        /// <summary>Réglé, mais les paramètres de Discord sont encore ouverts : il ignore ses raccourcis tant qu'ils le sont.</summary>
        RegleResteOuvert,
        DiscordAbsent, PageInconnue,
        /// <summary>La ligne est ajoutée, il reste à choisir l'action.</summary>
        AChoisir,
        /// <summary>L'action est choisie, il reste à enregistrer la touche.</summary>
        AEnregistrer,
        Annule
    }

    /// <summary>
    /// Règle Discord à la place de la personne, une fois qu'elle a accepté : ajoute « Appuyer-pour-rendre-muet » sur la touche de Chut.
    /// Ne clique que sur des boutons dont le nom est connu, et ne touche à aucun autre raccourci. Au moindre doute, rend la main au guide.
    /// </summary>
    class ReglageAuto
    {
        // Discord peut devoir démarrer, et se mettre à jour, avant de montrer sa page. Déjà ouvert, il répond vite ou pas du tout.
        const int DemarrageMs = 45000, OuvertureMs = 12000, RedemanderMs = 5000, ReponseMs = 4000, Pas = 150, EntreFrappesMs = 700, Frappes = 6;

        public static readonly string[] Ajouter = { "ajouter un raccourci clavier", "ajouter un raccourci", "add a keybind", "add keybind" };
        static readonly string[] Muet = { "appuyer pour rendre muet", "push to mute" };
        static readonly string[] Vide = { "non assigne", "unassigned" };
        static readonly string[] Libres = { "enregistrer le raccourci", "record keybind" };
        static readonly string[] Occupes = { "modifier", "edit keybind" };
        static readonly string[] Arrets = { "arreter l'enregistrement", "arreter la saisie", "stop recording" };
        public static readonly string[] Croix = { "fermer", "close" };
        static readonly string[] Voisins = { "maximiser", "agrandir", "restaurer", "maximize", "restore" };

        readonly IPageDiscord page;
        readonly string touche;
        readonly Action frapper;
        readonly Action<int> dormir;
        readonly Func<int> horloge;
        readonly Func<bool> annule;
        readonly Action<PasAuto> avance;

        class Ligne
        {
            public Element Action, Bouton, Interrupteur;
            public bool Muette, Vide, Libre, EnCours, Notre;
            public bool Active { get { return Interrupteur == null || Interrupteur.Allume == true; } }
        }

        /// <param name="frapper">Appuie brièvement sur la touche de Chut.</param>
        /// <param name="horloge">En millisecondes. Lire Discord peut prendre des secondes sur un PC lent : compter seulement les pauses ferait attendre des minutes.</param>
        public ReglageAuto(IPageDiscord page, string touche, Action frapper, Action<int> dormir, Func<int> horloge, Func<bool> annule, Action<PasAuto> avance)
        {
            this.page = page;
            this.touche = Simple(touche);
            this.frapper = frapper;
            this.dormir = dormir;
            this.horloge = horloge;
            this.annule = annule;
            this.avance = avance;
        }

        public Issue Faire()
        {
            avance(PasAuto.Ouvre);
            if (annule()) return Issue.Annule;
            if (!page.Demander()) return Issue.DiscordAbsent;
            int debut = horloge(), demandee = debut;
            int? vu = null;
            Element ajouter = null;
            while (!annule())
            {
                var lus = page.Lire();
                int t = horloge();
                if (vu == null && lus != null) vu = t;
                if ((ajouter = Trouver(lus, Ajouter)) != null) break;
                if (vu == null ? t - debut >= DemarrageMs : t - vu.Value >= OuvertureMs) return vu == null ? Issue.DiscordAbsent : Issue.PageInconnue;
                // Un Discord qui démarre oublie parfois la page demandée : on la redemande.
                if (t - demandee >= RedemanderMs) { demandee = t; page.Demander(); }
                dormir(Pas);
            }
            if (annule()) return Issue.Annule;

            Predicate<Ligne> reglee = delegate(Ligne l) { return l.Muette && l.Notre; };
            var prete = Derniere(reglee);
            if (prete != null && prete.Active) return Refermer(Issue.DejaRegle);
            if (prete == null)
            {
                avance(PasAuto.Ajoute);
                var fini = Preparer(ajouter);
                if (fini != null) return fini.Value;
                avance(PasAuto.Enregistre);
                if (!Enregistrer(reglee)) return annule() ? Issue.Annule : Issue.AEnregistrer;
            }

            avance(PasAuto.Verifie);
            prete = Derniere(reglee);
            if (prete != null && !prete.Active) page.Actionner(prete.Interrupteur);
            if (!Attendre(ReponseMs, delegate { var l = Derniere(reglee); return l != null && l.Active; })) return annule() ? Issue.Annule : Issue.PageInconnue;
            return Refermer(Issue.Regle);
        }

        // Amène une ligne « Appuyer-pour-rendre-muet » sans touche. Null si c'est fait, sinon la raison de s'arrêter.
        Issue? Preparer(Element ajouter)
        {
            Predicate<Ligne> muette = delegate(Ligne l) { return l.Muette && l.Libre; }, vide = delegate(Ligne l) { return l.Vide; };
            // Une ligne laissée en plan par un essai précédent : on la termine plutôt que d'en ajouter une autre.
            if (Derniere(muette) != null) return null;
            var ligne = Derniere(vide);
            if (ligne == null)
            {
                page.Actionner(ajouter);
                if (!Attendre(ReponseMs, delegate { return (ligne = Derniere(vide)) != null; })) return annule() ? Issue.Annule : Issue.PageInconnue;
            }
            Element choix = null;
            page.Actionner(ligne.Action);
            if (!Attendre(ReponseMs, delegate { return (choix = Choix()) != null; })) return annule() ? Issue.Annule : Issue.AChoisir;
            page.Actionner(choix);
            return Attendre(ReponseMs, delegate { return Derniere(muette) != null; }) ? (Issue?)null : annule() ? Issue.Annule : Issue.AChoisir;
        }

        bool Enregistrer(Predicate<Ligne> reglee)
        {
            for (int i = 0; i < Frappes; i++)
            {
                if (annule()) return false;
                var ligne = Derniere(delegate(Ligne l) { return l.Muette && (l.Libre || l.EnCours); });
                if (ligne != null && !ligne.EnCours) { page.Actionner(ligne.Bouton); dormir(Pas); }
                frapper();
                if (Attendre(EntreFrappesMs, delegate { return Derniere(reglee) != null; })) return true;
            }
            // Resté en écoute : la prochaine touche tapée par la personne deviendrait son raccourci.
            var ecoute = Derniere(delegate(Ligne l) { return l.EnCours; });
            if (ecoute != null) page.Actionner(ecoute.Bouton);
            return false;
        }

        Issue Refermer(Issue issue)
        {
            var croix = TrouverCroix(page.Lire());
            return (croix != null ? page.Actionner(croix) : page.Fermer()) && Attendre(ReponseMs, delegate { return Trouver(page.Lire(), Ajouter) == null; }) ? issue : Issue.RegleResteOuvert;
        }

        bool Attendre(int patienceMs, Func<bool> condition)
        {
            for (int debut = horloge(); ; dormir(Pas))
            {
                if (condition()) return true;
                if (horloge() - debut >= patienceMs || annule()) return false;
            }
        }

        // ---- Lecture de la page ----

        Element Choix()
        {
            foreach (var e in page.Lire() ?? new Element[0]) if (e.Nature == Nature.Choix && Array.IndexOf(Muet, Simple(e.Nom)) >= 0) return e;
            return null;
        }

        /// <summary>Le bouton « Ajouter un raccourci clavier » est là : c'est la bonne page.</summary>
        public static bool PageOuverte(IList<Element> lus) { return Trouver(lus, Ajouter) != null; }

        static Element Trouver(IList<Element> lus, string[] noms)
        {
            foreach (var e in lus ?? new Element[0]) if (e.Nature == Nature.Bouton && e.Allume == null && Array.IndexOf(noms, Simple(e.Nom)) >= 0) return e;
            return null;
        }

        Ligne Derniere(Predicate<Ligne> voulue)
        {
            var lignes = Lignes(page.Lire());
            for (int i = lignes.Count - 1; i >= 0; i--) if (voulue(lignes[i])) return lignes[i];
            return null;
        }

        // La fenêtre de Discord a sa propre croix, à côté de « Maximiser » : elle le cacherait en entier. On ne prend que celle de la page.
        static Element TrouverCroix(IList<Element> lus)
        {
            Element trouvee = null;
            foreach (var e in lus ?? new Element[0])
            {
                if (e.Nature != Nature.Bouton || Array.IndexOf(Croix, Simple(e.Nom)) < 0 || (trouvee != null && trouvee.Haut <= e.Haut)) continue;
                bool fenetre = false;
                foreach (var v in lus) if (Array.IndexOf(Voisins, Simple(v.Nom)) >= 0 && Math.Abs(v.Milieu - e.Milieu) < e.Bas - e.Haut) fenetre = true;
                if (!fenetre) trouvee = e;
            }
            return trouvee;
        }

        // Une ligne par bouton d'enregistrement ; le reste va à la ligne la plus proche.
        List<Ligne> Lignes(IList<Element> lus)
        {
            var lignes = new List<Ligne>();
            if (lus == null) return lignes;
            foreach (var e in lus)
            {
                if (e.Nature != Nature.Bouton || e.Allume != null) continue;
                string nom = Simple(e.Nom);
                bool libre = Commence(nom, Libres), enCours = Commence(nom, Arrets);
                if (libre || enCours || Commence(nom, Occupes)) lignes.Add(new Ligne { Bouton = e, Libre = libre, EnCours = enCours });
            }
            lignes.Sort(delegate(Ligne a, Ligne b) { return a.Bouton.Milieu.CompareTo(b.Bouton.Milieu); });
            foreach (var e in lus)
            {
                if (e.Nature == Nature.Choix) continue;
                Ligne proche = null;
                foreach (var l in lignes) if (proche == null || Math.Abs(l.Bouton.Milieu - e.Milieu) < Math.Abs(proche.Bouton.Milieu - e.Milieu)) proche = l;
                if (proche == null || proche.Bouton == e || Math.Abs(proche.Bouton.Milieu - e.Milieu) > 3 * (proche.Bouton.Bas - proche.Bouton.Haut)) continue;
                if (e.Allume != null) { proche.Interrupteur = e; continue; }
                if (e.Nature == Nature.Champ) { if (Simple(e.Valeur) == touche) proche.Notre = true; continue; }
                if (e.Nature != Nature.Menu) continue;
                proche.Action = e;
                proche.Muette = Array.IndexOf(Muet, Simple(e.Valeur)) >= 0;
                proche.Vide = Array.IndexOf(Vide, Simple(e.Valeur)) >= 0;
            }
            return lignes;
        }

        static bool Commence(string nom, string[] debuts) { return Array.Exists(debuts, delegate(string d) { return nom.StartsWith(d, StringComparison.Ordinal); }); }

        /// <summary>Sans accents, tirets ni majuscules : Discord change parfois ces détails.</summary>
        public static string Simple(string nom)
        {
            var b = new StringBuilder();
            foreach (char c in (nom ?? "").Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                bool blanc = char.IsWhiteSpace(c) || c == '-' || c == '\u2010' || c == '\u2011' || c == '\u2013';
                if (!blanc) b.Append(c == '\u2019' ? '\'' : char.ToLowerInvariant(c));
                else if (b.Length > 0 && b[b.Length - 1] != ' ') b.Append(' ');
            }
            return b.ToString().Trim();
        }
    }
}
