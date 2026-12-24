// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security;
using Microsoft.Win32;

namespace Chut
{
    /// <summary>Les préférences, gardées dans le registre de l'utilisateur. Illisibles, on prend les valeurs de départ.</summary>
    static class Reglages
    {
        public static Touche Touche
        {
            get { return Touche.Nommee(Lire("Touche") as string); }
            set { Ecrire("Touche", value.Nom); }
        }

        public static bool Pastille
        {
            get { return LireBool("Pastille", true); }
            set { Ecrire("Pastille", value ? 1 : 0); }
        }

        /// <summary>Le guide est allé jusqu'au bout : inutile de le remontrer après une mise à jour.</summary>
        public static bool DiscordRegle
        {
            get { return LireBool("DiscordRegle", false); }
            set { Ecrire("DiscordRegle", value ? 1 : 0); }
        }

        // Lu par le moteur à chaque passage : gardé en mémoire.
        static bool? casque;

        /// <summary>Couper aussi le casque : pendant la dictée, on n'entend plus Discord.</summary>
        public static bool Casque
        {
            get { if (casque == null) casque = LireBool("Casque", false); return casque.Value; }
            set { casque = value; Ecrire("Casque", value ? 1 : 0); }
        }

        /// <summary>Les sons de Discord coupés par Chut dans Windows, tant qu'il ne les a pas rendus.</summary>
        public static ICollection<string> SonsARendre
        {
            get { return Lire("SonsARendre") as string[] ?? new string[0]; }
            set { Ecrire("SonsARendre", value.Count == 0 ? null : new List<string>(value).ToArray()); }
        }

        public static bool MajAuto
        {
            get { return LireBool("MajAuto", true); }
            set { Ecrire("MajAuto", value ? 1 : 0); }
        }

        /// <summary>La version que Chut vient d'essayer d'installer, et combien de fois : « 4.2.0|1 ».</summary>
        public static string MajEssais
        {
            get { return Lire("MajEssais") as string ?? ""; }
            set { Ecrire("MajEssais", value); }
        }

        static bool LireBool(string nom, bool defaut)
        {
            var valeur = Lire(nom);
            return valeur is int ? (int)valeur != 0 : defaut;
        }

        // ---- Les applis cochées ou décochées à la main. Lues sans arrêt par le moteur : gardées en mémoire. ----

        static readonly object verrou = new object();
        static Dictionary<string, bool> applis;

        /// <summary>Vrai : cette appli coupe toujours Discord. Faux : jamais. Null : à Chut de décider.</summary>
        public static bool? Appli(string cle)
        {
            lock (verrou)
            {
                if (applis == null) applis = LireApplis();
                bool choix;
                return applis.TryGetValue(cle, out choix) ? choix : (bool?)null;
            }
        }

        public static void ChoisirAppli(string cle, bool? choix)
        {
            Appli(cle); // charge la liste
            lock (verrou) { if (choix == null) applis.Remove(cle); else applis[cle] = choix.Value; }
            Ecrire(CleApplis, cle, choix == null ? null : (object)(choix.Value ? 1 : 0));
        }

        public static List<string> ApplisChoisies()
        {
            Appli("");
            lock (verrou) return new List<string>(applis.Keys);
        }

        static Dictionary<string, bool> LireApplis()
        {
            var lues = new Dictionary<string, bool>();
            try
            {
                using (var cle = Registry.CurrentUser.OpenSubKey(CleApplis))
                    if (cle != null) foreach (var nom in cle.GetValueNames()) if (cle.GetValue(nom) is int) lues[nom] = (int)cle.GetValue(nom) != 0;
            }
            catch (Exception e) { if (!Attendue(e)) throw; }
            return lues;
        }

        static string Cle { get { return @"Software\Chut" + Programme.Essai; } }
        static string CleApplis { get { return Cle + @"\Applis"; } }

        static object Lire(string nom)
        {
            try { using (var cle = Registry.CurrentUser.OpenSubKey(Cle)) return cle == null ? null : cle.GetValue(nom); }
            catch (Exception e) { if (!Attendue(e)) throw; return null; }
        }

        static void Ecrire(string nom, object valeur) { Ecrire(Cle, nom, valeur); }

        static void Ecrire(string chemin, string nom, object valeur)
        {
            try { using (var cle = Registry.CurrentUser.CreateSubKey(chemin)) { if (valeur == null) cle.DeleteValue(nom, false); else cle.SetValue(nom, valeur); } }
            catch (Exception e) { if (!Attendue(e)) throw; Journal.Ecrire("réglage non enregistré : " + e.Message); }
        }

        static bool Attendue(Exception e) { return e is IOException || e is UnauthorizedAccessException || e is SecurityException; }
    }
}
