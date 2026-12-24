// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using Chut;

static class TestsDecideur
{
    const int Delai = Decideur.DelaiReouvertureMs;
    static int echecs = 0, total = 0;

    static void Verifie(string nom, bool attendu, bool obtenu)
    {
        total++;
        if (attendu != obtenu) echecs++;
        Console.WriteLine((attendu == obtenu ? "  ok     " : "  ECHEC  ") + nom);
    }

    static int Main()
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        const bool dicte = true, vocal = true;

        var d = new Decideur();
        Verifie("au repos : ouvert", false, d.DoitCouper(!dicte, vocal, 0));

        d = new Decideur();
        Verifie("dictée en vocal : coupé tout de suite", true, d.DoitCouper(dicte, vocal, 1000));

        d = new Decideur();
        Verifie("dictée hors vocal : aucune touche envoyée", false, d.DoitCouper(dicte, !vocal, 1000));

        d = new Decideur();
        d.DoitCouper(dicte, !vocal, 1000);
        Verifie("je rejoins un vocal en pleine dictée : coupé", true, d.DoitCouper(dicte, vocal, 2000));

        d = new Decideur();
        d.DoitCouper(dicte, vocal, 1000);
        Verifie("Discord lâche le micro une fois coupé : ça reste coupé", true, d.DoitCouper(dicte, !vocal, 5000));

        d = new Decideur();
        d.DoitCouper(dicte, vocal, 1000);
        Verifie("fin de dictée : encore coupé juste après", true, d.DoitCouper(!dicte, vocal, 1000 + Delai - 1));
        Verifie("fin de dictée : rouvert après le délai", false, d.DoitCouper(!dicte, vocal, 1000 + Delai));

        d = new Decideur();
        d.DoitCouper(dicte, vocal, 1000);
        d.DoitCouper(!dicte, !vocal, 1100);
        Verifie("reprise rapide alors que Discord a lâché le micro : coupé", true, d.DoitCouper(dicte, !vocal, 1200));
        Verifie("reprise rapide : le délai repart de la dernière écoute", true, d.DoitCouper(!dicte, !vocal, 1200 + Delai - 1));

        d = new Decideur();
        d.DoitCouper(dicte, vocal, 1000);
        d.DoitCouper(!dicte, !vocal, 9000);
        Verifie("dictée suivante hors vocal : rien ne reste de la précédente", false, d.DoitCouper(dicte, !vocal, 9100));

        d = new Decideur { Actif = false };
        Verifie("en pause : jamais coupé", false, d.DoitCouper(dicte, vocal, 1000));

        d = new Decideur();
        d.DoitCouper(dicte, vocal, 1000);
        d.Actif = false;
        Verifie("mise en pause pendant une dictée : rouvert tout de suite", false, d.DoitCouper(dicte, vocal, 1010));

        d = new Decideur { Actif = false };
        d.Maintenir(1000, 3000);
        Verifie("bouton de test : coupé même en pause et hors vocal", true, d.DoitCouper(!dicte, !vocal, 3999));
        Verifie("bouton de test : se termine tout seul", false, d.DoitCouper(!dicte, !vocal, 4000));

        Console.WriteLine(echecs == 0 ? total + " tests, tout passe" : echecs + " échec(s) sur " + total);
        return echecs == 0 ? 0 : 1;
    }
}
