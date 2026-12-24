// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

namespace Chut
{
    /// <summary>Décide si Discord doit être coupé, sans rien savoir du son ni du clavier.</summary>
    public class Decideur
    {
        /// <summary>Marge après la dictée, pour ne pas laisser passer le dernier mot.</summary>
        public const int DelaiReouvertureMs = 300;

        public bool Actif = true;

        bool engage;
        long couperJusqua = long.MinValue;
        long maintenuJusqua = long.MinValue;

        /// <summary>Une vraie dictée est en cours, ou vient de finir : ce n'est pas un test du guide.</summary>
        public bool EnDictee { get { return engage; } }

        /// <summary>Coupe pendant une durée fixe, même en pause (boutons du guide).</summary>
        public void Maintenir(long maintenant, int dureeMs)
        {
            maintenuJusqua = maintenant + dureeMs;
        }

        public bool DoitCouper(bool dictee, bool discordEcoute, long maintenant)
        {
            // Hors vocal, il n'y a rien à couper : la touche n'est pas envoyée aux autres applis.
            // Une fois engagé, on le reste jusqu'à la réouverture, même si Discord lâche le micro.
            if (dictee && discordEcoute) engage = true;
            else if (!dictee && maintenant >= couperJusqua) engage = false;

            if (dictee && engage) couperJusqua = maintenant + DelaiReouvertureMs;
            return maintenant < maintenuJusqua || (Actif && maintenant < couperJusqua);
        }
    }
}
