// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace Chut
{
    enum EtapeMaj { JamaisCherche, Cherche, AJour, Prete, Installe, HorsLigne, Refusee, Ratee }

    /// <summary>
    /// Cherche une nouvelle version, la vérifie et l'installe. Chaque version est signée par une clé qui ne quitte pas
    /// le PC de son auteur : une version modifiée en route, ou déposée par quelqu'un d'autre, est refusée.
    /// Rien n'est envoyé : Chut télécharge seulement deux fichiers publics.
    /// </summary>
    class MiseAJour
    {
        const string AdresseOfficielle = "https://raw.githubusercontent.com/ditess/chut/main/";
        const string ClePublique = "<RSAKeyValue><Modulus>3IQpGsZPbIVfKzQfhzVgNuGQQTLdQXoGOqmmof6PMSMHbC5uF7b8uQA9KWGTZLF38tHFNFRZqDsJOyIleiY8w4GmuZMdsq++1H/o20smjReE5+2aB9HO1z4VLFrjjCEBQryoY9nzHjhny5F2uEtuOKiirZiikGDLW7yWidzx+dO+QC1EwkoVRdCzt3Q5C4PIRZuujpQLKQXa3PaGKTg6ls39sG444Oqo8PSx5DD8l7gpIVt1F9Iq8TPevYXRbnQBGFTeLbZPrDsjXsI6tXUiDeND0kfEXoDTRxKEOUZWG42IqXZgp8oTvKXBJN1FTPA072axOAadl+rvECSgQr2+WIVXqXsZyWPfGV6Az3u8w6hlE0Vg91ZgvkEHM2ghaSfFiXcUzGI5zgsS4RE2ztXdqfEpL05QKJ6j/jhUbDV61DYVrntRldMpbCLchXVbKcUJRTPn6zdnY1ZL+/6KJxGxfeR2G29uw7ZXlzpUeqgDJoi1k37owgBHf2W7flnmAD9V</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

        const int PremiereFoisMs = 20000, EntreDeuxMs = 3600 * 1000, ApresEchecMs = 5 * 60 * 1000, FraicheurMs = 2 * 60 * 1000, AttenteCalmeMs = 15000, ReseauMs = 15000;
        const int AnnonceMax = 8 * 1024, ArchiveMax = 5 * 1024 * 1024, DeplieMax = 20 * 1024 * 1024, FichiersMax = 200, EssaisMax = 3;

        readonly Func<bool> calme;
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        readonly Thread fil;
        readonly string adresse, dossier;
        volatile int etape;
        volatile bool demandee, installerVite, arret, reportee;
        volatile Annonce annonce;
        volatile string invitation;
        long verifieeA;

        /// <param name="calme">Vrai si installer maintenant ne gênerait pas : ni dictée, ni jeu, ni fenêtre de Chut sous les yeux.</param>
        public MiseAJour(Func<bool> calme)
        {
            this.calme = calme;
            // Les essais cherchent sur leur propre PC, avec la même exigence de signature.
            adresse = Programme.Essai == "" ? AdresseOfficielle : Environment.GetEnvironmentVariable("CHUT_MAJ") ?? "";
            dossier = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "maj");
            fil = new Thread(Boucler) { IsBackground = true, Name = "Chut mises à jour", Priority = ThreadPriority.BelowNormal };
        }

        public static Version Actuelle { get { return Trois(Assembly.GetExecutingAssembly().GetName().Version); } }

        public EtapeMaj Etape { get { return (EtapeMaj)etape; } }

        /// <summary>La nouvelle version trouvée, ou null.</summary>
        public Annonce Annonce { get { return annonce; } }

        /// <summary>Le lien Discord reçu avec la dernière annonce, ou null. Il remplace celui inscrit dans Chut, qui a pu mourir depuis.</summary>
        public string Invitation { get { return invitation; } }

        /// <summary>Heure de la dernière recherche réussie, ou null.</summary>
        public DateTime? Verifiee { get { long t = Interlocked.Read(ref verifieeA); return t == 0 ? (DateTime?)null : new DateTime(t); } }

        /// <summary>L'installation est lancée : l'installateur va demander à Chut de s'arrêter.</summary>
        public bool EnCours { get { return Etape == EtapeMaj.Installe; } }

        public void Demarrer() { if (adresse != "") fil.Start(); }
        public void Arreter() { arret = true; signal.Set(); }

        /// <summary>Cherche tout de suite.</summary>
        public void Chercher() { demandee = true; signal.Set(); }

        /// <summary>La fenêtre s'ouvre : on y montre un état frais, sauf si la personne a choisi de chercher elle-même.</summary>
        public void Rafraichir()
        {
            var vu = Verifiee;
            if (Reglages.MajAuto && Etape != EtapeMaj.Prete && Etape != EtapeMaj.Installe && (vu == null || (DateTime.Now - vu.Value).TotalMilliseconds > FraicheurMs)) Chercher();
        }

        /// <summary>Installe tout de suite la version trouvée, sans attendre un moment calme.</summary>
        public void Installer() { installerVite = true; signal.Set(); }

        /// <summary>Une dictée vient de commencer : l'installation est à refaire plus tard, ce n'est pas un échec.</summary>
        public void Reporter() { reportee = true; }

        void Boucler()
        {
            // Laisse Windows et Discord démarrer d'abord.
            signal.WaitOne(Programme.Essai == "" ? PremiereFoisMs : 500);
            Nettoyer();
            if (Essais(Actuelle) > 0) Reglages.MajEssais = null;
            byte[] archive = null;
            while (!arret)
            {
                if (demandee || (archive == null && Reglages.MajAuto))
                {
                    demandee = false;
                    archive = Trouver();
                }
                if (archive != null && !arret && (installerVite || (Reglages.MajAuto && calme())))
                {
                    bool visible = installerVite;
                    installerVite = false;
                    if (Lancer(archive, visible)) return;
                    if (reportee) etape = (int)EtapeMaj.Prete; else archive = null;
                }
                installerVite = false;
                if (!arret && !demandee) signal.WaitOne(archive != null ? (Programme.Essai == "" ? AttenteCalmeMs : 300) : Etape == EtapeMaj.HorsLigne ? (Programme.Essai == "" ? ApresEchecMs : 1500) : EntreDeuxMs);
            }
        }

        // Télécharge et vérifie la nouvelle version. Null s'il n'y en a pas, ou si elle est refusée.
        byte[] Trouver()
        {
            etape = (int)EtapeMaj.Cherche;
            try
            {
                var a = Annonce.Lire(Telecharger(adresse + "version.txt", AnnonceMax), ClePublique);
                invitation = a.Discord;
                if (a.Version <= Actuelle) { annonce = null; return Fini(EtapeMaj.AJour, null); }
                if (Essais(a.Version) >= EssaisMax) { annonce = a; return Fini(EtapeMaj.Ratee, null); }
                var archive = Telecharger(adresse + "versions/Chut-" + a.Version + ".zip", ArchiveMax);
                a.Verifier(archive);
                annonce = a;
                Journal.Ecrire("version " + a.Version + " téléchargée, signature vérifiée");
                return Fini(EtapeMaj.Prete, archive);
            }
            // Pas de connexion, ou pas encore de version publiée : on réessaiera plus tard, sans déranger.
            catch (WebException) { return Fini(EtapeMaj.HorsLigne, null); }
            catch (IOException) { return Fini(EtapeMaj.HorsLigne, null); }
            catch (Exception e)
            {
                Journal.Ecrire("mise à jour refusée : " + e.Message);
                return Fini(EtapeMaj.Refusee, null);
            }
        }

        byte[] Fini(EtapeMaj e, byte[] archive)
        {
            if (e != EtapeMaj.HorsLigne) Interlocked.Exchange(ref verifieeA, DateTime.Now.Ticks);
            etape = (int)e;
            return archive;
        }

        static byte[] Telecharger(string adresse, int max)
        {
            // TLS 1.2, que .NET Framework 4 ne propose pas de lui-même.
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            var demande = (HttpWebRequest)WebRequest.Create(adresse);
            demande.UserAgent = "Chut";
            demande.Timeout = demande.ReadWriteTimeout = ReseauMs;
            demande.CachePolicy = new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
            using (var reponse = demande.GetResponse())
            using (var flux = reponse.GetResponseStream())
                return ToutLire(flux, max);
        }

        static byte[] ToutLire(Stream flux, int max)
        {
            var tampon = new byte[16384];
            using (var sortie = new MemoryStream())
            {
                for (int lu; (lu = flux.Read(tampon, 0, tampon.Length)) > 0; )
                {
                    if (sortie.Length + lu > max) throw new InvalidDataException("fichier trop gros");
                    sortie.Write(tampon, 0, lu);
                }
                return sortie.ToArray();
            }
        }

        // L'installateur de la nouvelle version la fabrique à côté, puis remplace celle-ci. S'il échoue, celle-ci reste.
        bool Lancer(byte[] archive, bool visible)
        {
            var version = annonce.Version;
            Reglages.MajEssais = version + "|" + (Essais(version) + 1);
            reportee = false;
            etape = (int)EtapeMaj.Installe;
            try
            {
                Nettoyer();
                Deplier(archive, dossier);
                Journal.Ecrire("installation de la version " + version);
                string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe"), installateur = Path.Combine(dossier, @"Chut\Installer.cmd");
                using (var p = Process.Start(new ProcessStartInfo(cmd, "/d /c \"\"" + installateur + "\" --discret " + (visible ? "--reglages" : "--maj") + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = dossier }))
                {
                    // Réussie, l'installateur nous arrête avant de finir : arriver au bout veut dire que ça a raté.
                    while (!p.WaitForExit(200)) if (arret) return true;
                    if (arret) return true;
                    if (reportee)
                    {
                        Reglages.MajEssais = version + "|" + (Essais(version) - 1);
                        Journal.Ecrire("installation reportée : une dictée est en cours");
                        return false;
                    }
                    Journal.Ecrire("installation ratée (code " + p.ExitCode + ") : l'ancienne version reste en place");
                }
            }
            catch (Exception e) { Journal.Ecrire("installation impossible : " + e.Message); }
            etape = (int)EtapeMaj.Ratee;
            return false;
        }

        public static void Deplier(byte[] archive, string dossier)
        {
            string racine = Path.GetFullPath(dossier) + Path.DirectorySeparatorChar;
            long total = 0;
            using (var zip = new ZipArchive(new MemoryStream(archive), ZipArchiveMode.Read))
            {
                if (zip.Entries.Count > FichiersMax) throw new InvalidDataException("trop de fichiers");
                foreach (var e in zip.Entries)
                {
                    if (e.FullName.EndsWith("/", StringComparison.Ordinal)) continue;
                    string cible = Path.GetFullPath(Path.Combine(dossier, e.FullName));
                    if (!cible.StartsWith(racine, StringComparison.OrdinalIgnoreCase)) throw new InvalidDataException("chemin interdit : " + e.FullName);
                    Directory.CreateDirectory(Path.GetDirectoryName(cible));
                    using (var flux = e.Open())
                    {
                        var contenu = ToutLire(flux, DeplieMax);
                        if ((total += contenu.Length) > DeplieMax) throw new InvalidDataException("archive trop grosse");
                        File.WriteAllBytes(cible, contenu);
                    }
                }
            }
        }

        void Nettoyer()
        {
            try { if (Directory.Exists(dossier)) Directory.Delete(dossier, true); }
            catch (IOException) { } // encore ouvert par l'installateur : au prochain passage
            catch (UnauthorizedAccessException) { }
        }

        static int Essais(Version version)
        {
            var morceaux = Reglages.MajEssais.Split('|');
            int n;
            return morceaux.Length == 2 && morceaux[0] == version.ToString() && int.TryParse(morceaux[1], out n) ? n : 0;
        }

        public static Version Trois(Version v) { return new Version(v.Major, v.Minor, Math.Max(0, v.Build)); }
    }

    /// <summary>Le petit fichier signé qui décrit la dernière version.</summary>
    class Annonce
    {
        const string LigneSignature = "signature=";

        public Version Version { get; private set; }
        public IList<string> Notes { get; private set; }

        /// <summary>L'invitation vers le serveur, ou null si l'annonce n'en donne pas de valable.</summary>
        public string Discord { get; private set; }
        string empreinte;

        /// <summary>Lit une annonce et vérifie sa signature. Lève une exception si quoi que ce soit cloche.</summary>
        public static Annonce Lire(byte[] octets, string clePublique)
        {
            string texte = Encoding.UTF8.GetString(octets).Replace("\r", "");
            int coupure = texte.LastIndexOf("\n" + LigneSignature, StringComparison.Ordinal);
            if (coupure < 0) throw new InvalidDataException("annonce sans signature");
            string signe = texte.Substring(0, coupure + 1);
            byte[] signature = Convert.FromBase64String(texte.Substring(coupure + 1 + LigneSignature.Length).Trim());
            using (var rsa = new RSACryptoServiceProvider { PersistKeyInCsp = false })
            {
                rsa.FromXmlString(clePublique);
                if (!rsa.VerifyData(Encoding.UTF8.GetBytes(signe), "SHA256", signature)) throw new CryptographicException("signature invalide");
            }

            // Tout ce qui suit est signé.
            var a = new Annonce { Notes = new List<string>() };
            foreach (var ligne in signe.Split('\n'))
            {
                int egal = ligne.IndexOf('=');
                if (egal < 0) continue;
                string nom = ligne.Substring(0, egal), valeur = ligne.Substring(egal + 1);
                if (nom == "version") a.Version = MiseAJour.Trois(new Version(valeur));
                else if (nom == "sha256") a.empreinte = valeur;
                else if (nom == "note") a.Notes.Add(valeur);
                // Même signée, une ligne ne doit pouvoir ouvrir qu'une invitation Discord.
                else if (nom == "discord" && Regex.IsMatch(valeur, @"\Ahttps://discord\.gg/[A-Za-z0-9-]{2,64}\z")) a.Discord = valeur;
            }
            if (a.Version == null || a.empreinte == null) throw new InvalidDataException("annonce incomplète");
            return a;
        }

        /// <summary>Lève une exception si l'archive n'est pas exactement celle de l'annonce.</summary>
        public void Verifier(byte[] archive)
        {
            using (var sha = SHA256.Create())
                if (!string.Equals(BitConverter.ToString(sha.ComputeHash(archive)).Replace("-", ""), empreinte, StringComparison.OrdinalIgnoreCase)) throw new CryptographicException("archive différente de celle annoncée");
        }
    }
}
