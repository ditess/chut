// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.IO;

namespace Chut
{
    enum Genre { Dictee, Inconnue, Ignoree }

    /// <summary>Une appli qui utilise un micro en ce moment.</summary>
    class Source
    {
        public string Chemin;
        public bool PleinEcran;
    }

    /// <summary>
    /// Décide quelle appli compte comme une saisie vocale. Tout compte, sauf ce qui garde le micro
    /// ouvert en continu (jeux, enregistreurs, appels) : sinon Discord resterait coupé des heures.
    /// </summary>
    class Applis
    {
        // Une étoile à la fin : tous les programmes dont le nom commence ainsi.
        static readonly string[] nomsIgnores =
        {
            // Enregistrement et diffusion
            "obs32", "obs64", "streamlabs*", "medal*", "screenrec*", "xsplit*", "bandicam*", "bdcam*", "sharex", "snippingtool", "gamebar*", "bcastdvr*", "overwolf*",
            // Pilotes, effets et réglages du son
            "nvidia*", "nvcontainer", "nvsphelper64", "rtk*", "realtek*", "lghub*", "steelseries*", "sonar*", "razer*", "icue*", "voicemeeter*", "voicemod*", "krisp*", "wavelink*", "elgato*", "amdrsserv", "radeonsoftware", "audiodg", "svchost", "systemsettings",
            // Appels et salons vocaux
            "zoom*", "teams*", "ms-teams*", "slack*", "skype*", "ts3client*", "teamspeak*", "mumble*",
            // Lanceurs de jeux
            "steam*", "riotclient*", "battle.net*", "epicgameslauncher*", "eadesktop*", "ubisoftconnect*", "upc",
            // Roblox, sous tous ses lanceurs
            "roblox*", "windows10universal",
        };

        static readonly string[] dossiersDeJeux =
        {
            @"\steamapps\", @"\riot games\", @"\epic games\", @"\xboxgames\", @"\ea games\", @"\ubisoft\", @"\rockstar games\", @"\roblox\", @"\overwatch\", @"\call of duty\", @"\_retail_\",
            @"\binaries\win64\", @"\binaries\wingdk\", // tous les jeux Unreal Engine
        };

        // Présents à côté du programme, ils trahissent un jeu.
        static readonly string[] fichiersDeJeux = { "UnityPlayer.dll", "steam_api64.dll", "steam_api.dll", "MicrosoftGame.config" };

        // On y dicte pour de vrai, même en plein écran ou après un long appel : jamais écartées pour de bon.
        static readonly HashSet<string> familieres = new HashSet<string>
        {
            "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "arc", "zen", "comet", "msedgewebview2",
            "chatgpt", "codex", "copilot", "perplexity", "cursor", "code", "windsurf", "wispr flow", "superwhisper", "textinputhost", "speechruntime", "voiceaccess",
            "whatsapp", "whatsapp.root", "telegram", "notion", "obsidian", "winword", "onenote", "outlook", "olk",
        };

        public const string EnContinu = "garde le micro ouvert en continu", EnPleinEcran = "est en plein écran, sans doute un jeu", DejaActive = "utilisait déjà le micro au lancement de Chut";

        readonly Func<string, bool?> preference;
        readonly Func<string, bool> existe;
        readonly long plafondMs;
        readonly Dictionary<string, Genre> genres = new Dictionary<string, Genre>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, long> actifDepuis = new Dictionary<string, long>();
        readonly Dictionary<string, string> ecartees = new Dictionary<string, string>(); // clé -> raison
        bool premierPassage = true;

        /// <param name="preference">Choix de l'utilisateur pour une appli : vrai coupe, faux ignore, null laisse Chut décider.</param>
        /// <param name="existe">Dit si un fichier existe.</param>
        /// <param name="plafondMs">Au-delà, une appli inconnue garde le micro ouvert en continu : ce n'est pas une dictée.</param>
        public Applis(Func<string, bool?> preference, Func<string, bool> existe, long plafondMs)
        {
            this.preference = preference;
            this.existe = existe;
            this.plafondMs = plafondMs;
        }

        /// <summary>Les applis que le dernier appel à <see cref="Dictee"/> vient d'écarter.</summary>
        public readonly List<string> NouvellesEcartees = new List<string>();

        /// <summary>Pourquoi cette appli est écartée pour l'instant, ou null.</summary>
        public string RaisonEcart(string chemin)
        {
            string raison;
            return ecartees.TryGetValue(Cle(chemin), out raison) ? raison : null;
        }

        /// <summary>L'utilisateur vient de changer son choix : on repart de zéro pour cette appli.</summary>
        public void Oublier(string cle)
        {
            ecartees.Remove(cle);
            actifDepuis.Remove(cle);
        }

        void Ecarter(string chemin, string raison)
        {
            if (ecartees.ContainsKey(Cle(chemin))) return;
            ecartees[Cle(chemin)] = raison;
            NouvellesEcartees.Add(chemin);
        }

        /// <summary>Le nom du programme en minuscules : il ne change pas quand l'appli se met à jour.</summary>
        public static string Cle(string chemin) { return Path.GetFileNameWithoutExtension(chemin).ToLowerInvariant(); }

        public Genre Classer(string chemin)
        {
            if (chemin == "") return Genre.Ignoree;
            var choix = preference(Cle(chemin));
            if (choix != null) return choix.Value ? Genre.Dictee : Genre.Ignoree;
            Genre genre;
            if (!genres.TryGetValue(chemin, out genre)) genres[chemin] = genre = Deviner(chemin);
            return genre;
        }

        Genre Deviner(string chemin)
        {
            string nom = Cle(chemin), minuscules = chemin.ToLowerInvariant();
            if (nom == "claude") return Genre.Dictee;
            foreach (var n in nomsIgnores)
                if (n.EndsWith("*") ? nom.StartsWith(n.TrimEnd('*'), StringComparison.Ordinal) : nom == n) return Genre.Ignoree;
            if (nom.EndsWith("-shipping", StringComparison.Ordinal)) return Genre.Ignoree;
            foreach (var d in dossiersDeJeux)
                if (minuscules.Contains(d)) return Genre.Ignoree;
            string dossier = chemin.Substring(0, chemin.LastIndexOf('\\') + 1); // Path refuse les chemins de plus de 260 caractères
            foreach (var f in fichiersDeJeux)
                if (existe(dossier + f)) return Genre.Ignoree;
            return Genre.Inconnue;
        }

        /// <summary>Parmi les applis qui utilisent un micro, celle qui dicte, ou null. À appeler à chaque relevé.</summary>
        public string Dictee(IList<Source> actives, long maintenant)
        {
            NouvellesEcartees.Clear();
            var presentes = new HashSet<string>();
            foreach (var s in actives) presentes.Add(Cle(s.Chemin));
            foreach (var cle in new List<string>(actifDepuis.Keys))
            {
                if (presentes.Contains(cle)) continue;
                actifDepuis.Remove(cle);
                // Un jeu inconnu rouvre le micro à chaque partie : lui reste écarté jusqu'à la fermeture de Chut.
                if (familieres.Contains(cle)) ecartees.Remove(cle);
            }

            string dictee = null;
            foreach (var s in actives)
            {
                string cle = Cle(s.Chemin);
                bool nouvelle = !actifDepuis.ContainsKey(cle);
                if (nouvelle) actifDepuis[cle] = maintenant;

                var genre = Classer(s.Chemin);
                if (genre == Genre.Ignoree) continue;
                if (genre == Genre.Inconnue)
                {
                    if (nouvelle && premierPassage && !familieres.Contains(cle)) Ecarter(s.Chemin, DejaActive);
                    else if (s.PleinEcran && !familieres.Contains(cle)) Ecarter(s.Chemin, EnPleinEcran);
                    else if (maintenant - actifDepuis[cle] >= plafondMs) Ecarter(s.Chemin, EnContinu);
                    if (ecartees.ContainsKey(cle)) continue;
                }
                if (dictee == null) dictee = s.Chemin;
            }
            premierPassage = false;
            return dictee;
        }

        /// <summary>Faux si cette appli ne peut pas lancer de dictée en ce moment : inutile de la surveiller de près.</summary>
        public bool ASuivre(string chemin) { return Classer(chemin) != Genre.Ignoree && !ecartees.ContainsKey(Cle(chemin)); }
    }
}
