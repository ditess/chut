// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using Chut;

/// Un clavier simulé. Fenêtre administrateur devant : Windows refuse les envois ET cache l'état des touches.
class FauxClavier : IClavier
{
    public bool Reelle, Admin;
    public string Derniere = "";
    public bool EstEnfoncee(Touche t) { return !Admin && Reelle; }
    public void Envoyer(Touche t, bool enfoncer) { if (Admin) return; Reelle = enfoncer; Derniere = t.Nom + (enfoncer ? " bas" : " haut"); }
}

static class TestsTouche
{
    static int echecs = 0, total = 0;
    static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }

    static int Main()
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        var c = new FauxClavier(); var f = new ToucheFantome(c); Func<bool, bool> passe = b => f.Accorder(b, Touche.F12);
        Action neuf = delegate { c = new FauxClavier(); f = new ToucheFantome(c); passe(false); };

        neuf(); Verifie("coupure confirmée", passe(true) && c.Reelle);
        passe(false); Verifie("puis relâchée", !c.Reelle);

        neuf(); c.Admin = true; Verifie("fenêtre admin devant : on ne prétend pas avoir coupé", !passe(true));
        c.Admin = false; Verifie("fenêtre admin fermée : coupé au passage suivant", passe(true) && c.Reelle);

        neuf(); passe(true); c.Admin = true; Verifie("fenêtre admin ouverte après la coupure : toujours coupé", passe(true) && passe(true));

        neuf(); passe(true); c.Admin = true; passe(false); passe(false); c.Admin = false; passe(false);
        Verifie("dictée finie sous une fenêtre admin : relâchée dès que possible", !c.Reelle);

        neuf(); passe(true); c.Admin = true; passe(false); c.Admin = false; passe(true); passe(false);
        Verifie("touche restée coincée puis nouvelle dictée : relâchée à la fin", !c.Reelle);

        neuf(); c.Reelle = true; passe(false); passe(false); Verifie("F12 tenue par la personne : on n'y touche pas", c.Reelle);

        c = new FauxClavier { Reelle = true }; f = new ToucheFantome(c); passe(false); Verifie("touche coincée par un arrêt forcé : relâchée au lancement", !c.Reelle);

        neuf(); passe(true); f.Accorder(false, Touche.F24); Verifie("changement de touche en pleine coupure : l'ancienne est relâchée", c.Derniere == "F12 haut");

        neuf(); passe(true); f.RelacherDUrgence(); Verifie("arrêt d'urgence : relâchée", !c.Reelle);

        Console.WriteLine(echecs == 0 ? total + " tests, tout passe" : echecs + " échec(s) sur " + total);
        return echecs == 0 ? 0 : 1;
    }
}
