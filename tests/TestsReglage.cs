// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;

namespace Chut
{
    /// Une page des raccourcis simulée : des lignes, un menu d'actions, un enregistrement qui attrape la touche.
    class FaussePage : IPageDiscord
    {
        public class Ligne { public string Action, Cle = ""; public bool Active = true; }

        public List<Ligne> Lignes = new List<Ligne>();
        public bool Absent, Anglais, Perimee, SansMenu, Sourd, SansCroix, CroixAbsente;
        public int OuvreApres = 2, Lectures, Clics, Horloge, LectureMs;
        public bool Ouverte;
        Ligne menu, enregistre;

        string T(string fr, string en) { return Anglais ? en : fr; }
        public bool Demander() { return !Absent; }
        public bool Visible { get { return !Absent; } }
        public string Resume() { return "fausse page"; }

        public void Frapper(string touche) { if (enregistre != null && !Sourd) { enregistre.Cle = touche; enregistre = null; } }

        public IList<Element> Lire()
        {
            Horloge += LectureMs;
            if (Absent) return null;
            if (++Lectures >= OuvreApres && OuvreApres > 0 && Lectures == OuvreApres) Ouverte = true;
            var l = new List<Element>();
            if (!Ouverte) { l.Add(E(T("Rendre muet", "Mute"), 900, false)); return l; }
            if (Perimee) { l.Add(E("Tout nouveau bouton", 40, null)); return l; }
            l.Add(E(T("Ajouter un raccourci clavier", "Add a Keybind"), 40, null));
            for (int i = 0; i < Lignes.Count; i++)
            {
                var x = Lignes[i]; double y = 120 + i * 123;
                l.Add(new Element { Nature = Nature.Menu, Nom = T("Action du raccourci clavier", "Keybind Action"), Valeur = x.Action, Haut = y + 19, Bas = y + 20 });
                l.Add(new Element { Nature = Nature.Champ, Nom = T("Aucun raccourci clavier", "No Keybind Set"), Valeur = x.Cle, Haut = y, Bas = y + 40 });
                l.Add(E(enregistre == x ? T("Arrêter l'enregistrement", "Stop Recording") : x.Cle == "" ? T("Enregistrer le raccourci clavier", "Record Keybind") : T("Modifier le raccourci clavier", "Edit Keybind"), y, null));
                l.Add(E(T("Supprimer le raccourci clavier", "Delete Keybind"), y, null));
                l.Add(E((x.Active ? T("Désactiver le raccourci clavier ", "Disable keybind ") : T("Activer le raccourci clavier ", "Enable keybind ")) + x.Action, y + 19, x.Active));
            }
            if (menu != null && !SansMenu) foreach (var a in new[] { T("Non assigné", "Unassigned"), T("Appuyer-pour-parler (Normal)", "Push to Talk (Normal)"), T("Appuyer-pour-rendre-muet", "Push to Mute"), T("Rendre muet", "Toggle Mute") }) l.Add(new Element { Nature = Nature.Choix, Nom = a, Haut = 500, Bas = 530 });
            foreach (var b in new[] { T("Minimiser", "Minimize"), T("Maximiser", "Maximize"), T("Fermer", "Close") }) l.Add(E(b, 0, null)); // ceux de la fenêtre entière : un clic dessus cacherait Discord
            if (!SansCroix) l.Add(E(T("Fermer", "Close"), 60, null));
            return l;
        }

        public bool Fermer() { if (CroixAbsente) return false; Ouverte = false; return true; }

        static Element E(string nom, double haut, bool? allume) { return new Element { Nature = Nature.Bouton, Nom = nom, Haut = haut, Bas = haut + 40, Allume = allume }; }
        Ligne A(Element e) { Ligne pres = null; double d = 1e9; for (int i = 0; i < Lignes.Count; i++) { double v = Math.Abs(120 + i * 123 - e.Haut); if (v < d) { d = v; pres = Lignes[i]; } } return pres; }

        public bool Actionner(Element e)
        {
            Clics++;
            if (e.Nature == Nature.Choix) { menu.Action = e.Nom; menu = null; return true; }
            if (e.Nom == T("Fermer", "Close") && e.Haut > 50) { if (!CroixAbsente) Ouverte = false; }
            else if (e.Nom == T("Ajouter un raccourci clavier", "Add a Keybind")) Lignes.Add(new Ligne { Action = T("Non assigné", "Unassigned") });
            else if (e.Allume != null) A(e).Active = !A(e).Active;
            else if (e.Nature == Nature.Menu) menu = A(e);
            else if (e.Nom == T("Enregistrer le raccourci clavier", "Record Keybind") || e.Nom == T("Modifier le raccourci clavier", "Edit Keybind")) enregistre = A(e);
            else if (e.Nom == T("Arrêter l'enregistrement", "Stop Recording")) enregistre = null;
            else throw new Exception("clic imprévu : " + e.Nom);
            return true;
        }
    }

    static class TestsReglage
    {
        static int echecs, total;
        static FaussePage p; static bool annule; static List<PasAuto> pas;
        static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }
        static FaussePage Neuve() { annule = false; return p = new FaussePage(); }
        static Issue Faire() { pas = new List<PasAuto>(); return new ReglageAuto(p, "F24", delegate { p.Frapper("F24"); }, delegate(int ms) { p.Horloge += ms; }, delegate { return p.Horloge; }, delegate { return annule; }, pas.Add).Faire(); }
        static bool Bon(int i) { return p.Lignes[i].Action.Contains("muet") || p.Lignes[i].Action == "Push to Mute" ? p.Lignes[i].Cle == "F24" && p.Lignes[i].Active : false; }

        static int Main()
        {
            Console.OutputEncoding = new System.Text.UTF8Encoding(false);

            Neuve(); Verifie("page vide : tout se règle", Faire() == Issue.Regle && p.Lignes.Count == 1 && Bon(0)); Verifie("la page est refermée", !p.Ouverte); Verifie("les étapes sont annoncées dans l'ordre", string.Join(",", pas) == "Ouvre,Ajoute,Enregistre,Verifie");
            Neuve().Anglais = true; Verifie("Discord en anglais", Faire() == Issue.Regle && Bon(0));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Activer le partage d'écran", Cle = "ALT + F9" }); Verifie("les autres raccourcis ne bougent pas", Faire() == Issue.Regle && p.Lignes.Count == 2 && p.Lignes[0].Cle == "ALT + F9" && p.Lignes[0].Active && Bon(1));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Appuyer-pour-rendre-muet", Cle = "F24" }); Verifie("déjà réglé : rien à faire", Faire() == Issue.DejaRegle && p.Lignes.Count == 1 && p.Clics == 1 && !p.Ouverte);
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Appuyer-pour-rendre-muet", Cle = "F24", Active = false }); Verifie("réglé mais désactivé : il est réactivé", Faire() == Issue.Regle && p.Lignes.Count == 1 && Bon(0));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Appuyer-pour-rendre-muet", Cle = "F8" }); Verifie("une autre touche à toi : gardée, la nôtre s'ajoute", Faire() == Issue.Regle && p.Lignes.Count == 2 && p.Lignes[0].Cle == "F8" && Bon(1));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Non assigné" }); Verifie("une ligne vide d'un essai raté : on la reprend", Faire() == Issue.Regle && p.Lignes.Count == 1 && Bon(0));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Appuyer-pour-rendre-muet" }); Verifie("action choisie mais sans touche : on la termine", Faire() == Issue.Regle && p.Lignes.Count == 1 && Bon(0));
            Neuve(); p.Lignes.Add(new FaussePage.Ligne { Action = "Rendre muet", Cle = "F24" }); Verifie("F24 prise par une autre action : on ne prétend pas que c'est déjà réglé", Faire() == Issue.Regle && Bon(1));

            Neuve().Absent = true; Verifie("Discord pas installé : on le dit", Faire() == Issue.DiscordAbsent);
            Neuve().OuvreApres = 0; Verifie("la page ne s'ouvre pas : on rend la main", Faire() == Issue.PageInconnue && p.Clics == 0); Verifie("en moins d'une minute", p.Horloge <= 60000);
            Neuve().OuvreApres = 0; p.LectureMs = 2000; Verifie("PC lent, page jamais reconnue : en moins d'une minute aussi", Faire() == Issue.PageInconnue && p.Horloge <= 60000);
            Neuve().Perimee = true; Verifie("page changée par Discord : aucun clic au hasard", Faire() == Issue.PageInconnue && p.Clics == 0);
            Neuve().SansMenu = true; Verifie("l'action est introuvable : la personne finit à l'étape 2", Faire() == Issue.AChoisir);
            Neuve().Sourd = true; Verifie("Discord n'attrape pas la touche : la personne finit à l'étape 3", Faire() == Issue.AEnregistrer);
            Neuve().SansCroix = true; Verifie("pas de croix sur la page : fermée au clavier, jamais par la croix de la fenêtre", Faire() == Issue.Regle && !p.Ouverte);
            Neuve().CroixAbsente = true; Verifie("réglé, mais la page reste ouverte : on le dit", Faire() == Issue.RegleResteOuvert && Bon(0));
            Neuve(); annule = true; Verifie("annulé : aucun clic", Faire() == Issue.Annule && p.Clics == 0);

            Verifie("noms comparés sans accents, tirets ni majuscules", ReglageAuto.Simple("Appuyer-pour-rendre-muet") == ReglageAuto.Simple("APPUYER\u00a0POUR RENDRE MUET") && ReglageAuto.Simple("Non assigné") == "non assigne");

            Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs;
        }
    }
}
