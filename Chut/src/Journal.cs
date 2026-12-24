// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.IO;
using System.Text;

namespace Chut
{
    /// <summary>
    /// Un petit fichier texte à côté du programme, pour comprendre ce qui s'est passé.
    /// Il ne contient que des heures et des états : jamais de son, de texte dicté ni de nom de salon.
    /// </summary>
    static class Journal
    {
        const int TailleMax = 64 * 1024;
        static readonly object verrou = new object();
        static string chemin;

        public static string Chemin { get { return chemin; } }

        public static void Ouvrir(string fichier)
        {
            chemin = fichier;
            Essayer(delegate
            {
                var info = new FileInfo(fichier);
                if (!info.Exists || info.Length <= TailleMax) return;
                // Trop gros : on garde la moitié la plus récente, à partir d'une ligne entière.
                string texte = File.ReadAllText(fichier, Encoding.UTF8);
                texte = texte.Substring(texte.Length / 2);
                File.WriteAllText(fichier, texte.Substring(texte.IndexOf('\n') + 1), Encoding.UTF8);
            });
        }

        public static void Ecrire(string evenement)
        {
            if (chemin == null) return;
            Essayer(delegate { File.AppendAllText(chemin, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + evenement + "\r\n", Encoding.UTF8); });
        }

        // Le journal est un confort : un disque plein ou un fichier verrouillé ne doit rien bloquer.
        static void Essayer(Action action)
        {
            lock (verrou)
            {
                try { action(); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
