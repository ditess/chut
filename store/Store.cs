// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

// Ce qui change dans la version du Microsoft Store. Le Store installe, met à jour et enlève Chut lui-même :
// cette version ne contient donc ni installateur, ni téléchargement, ni accès à Internet.
namespace Chut
{
    enum EtapeMaj { JamaisCherche, Cherche, AJour, Prete, Installe, HorsLigne, Refusee, Ratee }

    class Annonce
    {
        public Version Version { get; private set; }
        public IList<string> Notes { get; private set; }
    }

    /// <summary>Ne fait rien : le Store s'en charge.</summary>
    class MiseAJour
    {
        public MiseAJour(Func<bool> calme) { }
        public static Version Actuelle { get { var v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }
        public EtapeMaj Etape { get { return EtapeMaj.JamaisCherche; } }
        public Annonce Annonce { get { return null; } }
        public string Invitation { get { return null; } }
        public DateTime? Verifiee { get { return null; } }
        public bool EnCours { get { return false; } }
        public void Demarrer() { }
        public void Arreter() { }
        public void Chercher() { }
        public void Installer() { }
        public void Rafraichir() { }
        public void Reporter() { }
    }

    static class Paquet
    {
        const int SansRedemarrage = 1 | 2 | 8; // ni après un plantage, ni après un blocage, ni au démarrage de Windows

        /// <summary>
        /// Là où le journal est vraiment écrit. Windows range les fichiers d'une appli du Store dans un dossier à part :
        /// on donne ce vrai chemin, sinon le Bloc-notes ne le trouverait pas.
        /// </summary>
        public static string Dossier
        {
            get
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                int taille = 256;
                var famille = new StringBuilder(taille);
                string dossier = GetCurrentPackageFamilyName(ref taille, famille) == 0
                    ? Path.Combine(local, @"Packages\" + famille + @"\LocalCache\Local\Chut")
                    : Path.Combine(local, "ChutStore" + Programme.Essai); // lancé hors du Store, pour les essais
                Directory.CreateDirectory(dossier);
                return dossier;
            }
        }

        /// <summary>Quand le Store met Chut à jour, Windows le ferme : on lui demande de le relancer juste après.</summary>
        public static void RelancerApresMiseAJour() { RegisterApplicationRestart("--demarrage", SansRedemarrage); }

        static string Ancien { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Chut\Chut.exe"); } }

        /// <summary>L'ancien Chut, téléchargé hors du Store, est encore installé.</summary>
        public static bool AncienPresent { get { return !PourCapture && File.Exists(Ancien); } }

        /// <summary>Les captures de la fiche montrent un PC où seul le Chut du Store est installé.</summary>
        public static bool PourCapture;

        /// <summary>Deux Chut en même temps se gêneraient : l'un relâcherait la touche de l'autre. L'ancien s'arrête.</summary>
        public static void ArreterAncien()
        {
            EventWaitHandle quitter;
            if (!EventWaitHandle.TryOpenExisting(@"Local\Chut" + Programme.Essai + ".Quitter", out quitter)) return;
            using (quitter) quitter.Set();
            Journal.Ecrire("un ancien Chut tournait : arrêté");
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetCurrentPackageFamilyName(ref int taille, StringBuilder famille);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int RegisterApplicationRestart(string options, int mode);
    }
}
