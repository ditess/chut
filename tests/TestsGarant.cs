// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using Chut;

/// Un Discord simulé : il réagit (ou non) à la touche, avec du retard, et son bouton peut être illisible.
class FauxDiscord : IBoutonMicro
{
    public bool ToucheMarche = true, Lisible = true, MuetManuel, ToucheCoincee;
    public int Retard = 100, Horloge = 10000;
    bool touche; int depuis;
    public void Touche(bool bas) { if (!bas && ToucheCoincee) return; touche = bas; depuis = Horloge; }
    public bool Muet { get { return MuetManuel || (ToucheMarche && (Horloge - depuis >= Retard ? touche : !touche)); } }
    public bool? Coupe() { return Lisible ? Muet : (bool?)null; }
}

static class TestsGarant
{
    static int echecs, total;
    static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }
    static FauxDiscord d; static Garant g; static bool voulu;
    static void Neuf() { d = new FauxDiscord(); voulu = true; g = new Garant(d, ms => d.Horloge += ms, () => voulu); }
    static Constat Dicter() { voulu = true; d.Touche(true); return g.Assurer(); }
    static Fin Finir() { voulu = false; d.Touche(false); var f = g.Rendre(); d.Horloge += 500; return f; }

    static int Main()
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);

        Neuf(); Verifie("la touche marche : confirmé", Dicter() == Constat.Coupe); Verifie("puis rouvert", Finir() == Fin.Rouvert && !d.Muet);
        Neuf(); d.ToucheMarche = false; int avant = d.Horloge; Verifie("raccourci manquant : on dit que ce n'est PAS coupé", Dicter() == Constat.PasCoupe && !d.Muet); Verifie("en moins d'une demi-seconde", d.Horloge - avant <= 480); Verifie("rien à signaler à la fin", Finir() == Fin.Rouvert);
        Verifie("Chut n'a plus aucun moyen de cliquer sur Discord", typeof(IBoutonMicro).GetMethods().Length == 1);
        Neuf(); d.Lisible = false; Verifie("bouton introuvable : on ne prétend rien", Dicter() == Constat.Illisible); Verifie("ni à la fin", Finir() == Fin.Rouvert);
        Neuf(); d.MuetManuel = true; Verifie("déjà muet à la main : confirmé", Dicter() == Constat.Coupe); Verifie("il reste muet après, sans fausse alerte", Finir() == Fin.Rouvert && d.Muet);
        Neuf(); Dicter(); d.MuetManuel = true; Verifie("la personne se mute pendant la dictée : on lui rappelle à la fin", Finir() == Fin.ResteCoupe);
        Neuf(); Dicter(); d.ToucheCoincee = true; Verifie("la touche ne remonte pas : signalé", Finir() == Fin.ResteCoupe);
        Neuf(); d.Retard = 600; Verifie("Discord très lent : pas de faux « coupé »", Dicter() == Constat.PasCoupe); Verifie("et rouvert à la fin", Finir() == Fin.Rouvert && !d.Muet);
        Neuf(); d.Retard = 300; int fin = d.Horloge + 120; d.Touche(true); g = new Garant(d, delegate(int ms) { d.Horloge += ms; if (d.Horloge >= fin) voulu = false; }, () => voulu); avant = d.Horloge; g.Assurer(); Verifie("dictée éclair : on n'insiste pas", d.Horloge - avant <= 160);

        Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs;
    }
}
