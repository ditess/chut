// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;

namespace Chut
{
    /// <summary>Le bouton micro de Discord, tel que Windows le voit.</summary>
    interface IBoutonMicro
    {
        /// <summary>Vrai : muet. Faux : ouvert. Null : on ne sait pas (bouton introuvable, ou affichage figé).</summary>
        bool? Coupe();
    }

    /// <summary>Ce qu'on a vu après avoir voulu couper Discord.</summary>
    enum Constat { EnAttente, Coupe, PasCoupe, Illisible }

    /// <summary>Ce qu'on a vu après avoir voulu le rouvrir.</summary>
    enum Fin
    {
        Rouvert,
        /// <summary>Toujours muet alors qu'il était ouvert avant la dictée.</summary>
        ResteCoupe
    }

    /// <summary>
    /// Vérifie que Discord s'est vraiment coupé, puis vraiment rouvert. Regarde, sans jamais cliquer :
    /// un clic, même envoyé par l'accessibilité de Windows, fait passer la fenêtre de Discord devant toutes les autres.
    /// </summary>
    class Garant
    {
        const int Pas = 40, PatienceToucheMs = 400, PatienceRelachementMs = 1000;

        readonly IBoutonMicro bouton;
        readonly Action<int> dormir;
        readonly Func<bool> voulu;
        bool ouvertAvant;

        /// <param name="voulu">Faux dès que la dictée est finie : inutile d'insister.</param>
        public Garant(IBoutonMicro bouton, Action<int> dormir, Func<bool> voulu)
        {
            this.bouton = bouton;
            this.dormir = dormir;
            this.voulu = voulu;
        }

        /// <summary>À appeler une fois la touche enfoncée.</summary>
        public Constat Assurer()
        {
            // Lu juste après l'appui, avant que Discord ait pu réagir : c'est l'état d'avant la dictée.
            ouvertAvant = bouton.Coupe() == false;
            bool? coupe = Attendre(true, PatienceToucheMs, voulu);
            return coupe == null ? Constat.Illisible : coupe.Value ? Constat.Coupe : Constat.PasCoupe;
        }

        /// <summary>À appeler une fois la touche relâchée.</summary>
        public Fin Rendre()
        {
            // Déjà muet avant la dictée, ou état inconnu : rien à dire.
            return ouvertAvant && Attendre(false, PatienceRelachementMs, delegate { return true; }) == true ? Fin.ResteCoupe : Fin.Rouvert;
        }

        bool? Attendre(bool attendu, int patienceMs, Func<bool> continuer)
        {
            bool? lu = bouton.Coupe();
            for (int t = 0; t < patienceMs && lu != attendu && continuer(); t += Pas)
            {
                dormir(Pas);
                lu = bouton.Coupe();
            }
            return lu;
        }
    }
}
