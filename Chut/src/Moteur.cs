// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace Chut
{
    enum Etat { Ouvert, Coupe, PasCoupe, ResteCoupe, EnPause, MicroIllisible }

    /// <summary>Une appli qui a utilisé le micro depuis le lancement, pour le menu.</summary>
    class AppliVue
    {
        public string Cle, Nom;
        /// <summary>Le choix de l'utilisateur : toujours, jamais, ou null pour automatique.</summary>
        public bool? Choix;
        /// <summary>Ce que donne le mode automatique en ce moment, en clair.</summary>
        public string Automatique;
    }

    /// <summary>Une dictée terminée ou en cours, pour la règle de l'accueil.</summary>
    class DicteePassee
    {
        public string Appli;
        public DateTime Debut;
        public TimeSpan Duree;
    }

    /// <summary>La boucle de fond : qui utilise un micro, décision, touche fantôme.</summary>
    class Moteur
    {
        // Au repos, Windows réveille la boucle dès qu'une appli ouvre un micro : la relecture lente n'est qu'un filet.
        const int IntervalleActifMs = 50, IntervalleReposMs = 1000;
        const int EchecsAvantAlerte = 3, RefusAvantAlerteMs = 300, VerificationMaxMs = 2000, ReouvertureMaxMs = 6000;

        readonly AutoResetEvent reveil = new AutoResetEvent(false);
        readonly ManualResetEvent arret = new ManualResetEvent(false);
        readonly SurveillantMicro micro;
        readonly Applis applis;
        readonly Verificateur verificateur;
        readonly Casque casque;
        // Partagés avec le menu : applis, noms et vues ne se touchent que sous le verrou « vues ».
        readonly Dictionary<string, string> noms = new Dictionary<string, string>();
        readonly Dictionary<string, string> vues = new Dictionary<string, string>(); // clé -> chemin
        readonly HashSet<string> choisies = new HashSet<string>(); // remises en automatique : leur ligne ne doit pas disparaître sous la souris
        readonly ToucheFantome fantome = new ToucheFantome(new ClavierWindows());
        readonly Decideur decideur = new Decideur();
        readonly Stopwatch horloge = Stopwatch.StartNew();
        readonly Thread boucle;
        volatile Touche touche;
        volatile bool discordEnVocal, frappeDiscrete;
        volatile int dictees, etatActuel;
        volatile string appliActuelle;
        readonly List<DicteePassee> historique = new List<DicteePassee>();
        volatile string raison = "";

        /// <summary>Nouvel état, et le nom de l'appli qui écoute s'il y en a une.</summary>
        public event Action<Etat, string> EtatChange;

        /// <summary>Une appli garde le micro ouvert, sans qu'on puisse savoir si c'est pour dicter : elle ne coupe plus Discord.</summary>
        public event Action<string> AppliEcartee;

        public Moteur(IEnumerable<string> seulement, IEnumerable<string> discord, Touche touche, long plafondMs)
        {
            this.touche = touche;
            NomsDiscord = new List<string>(discord).ToArray();
            applis = new Applis(Reglages.Appli, File.Exists, plafondMs);
            micro = new SurveillantMicro(seulement, discord, reveil);
            verificateur = new Verificateur(discord, reveil);
            casque = new Casque(discord);
            boucle = new Thread(Boucler) { IsBackground = true, Name = "Chut" };
        }

        /// <summary>Débuts de noms acceptés pour le programme Discord.</summary>
        public string[] NomsDiscord { get; private set; }

        /// <summary>Discord utilise un micro : on est dans un salon vocal ou un appel.</summary>
        public bool DiscordEnVocal { get { return discordEnVocal; } }

        public Etat EtatActuel { get { return (Etat)etatActuel; } }

        /// <summary>Ni dictée, ni coupure à défaire, ni jeu en plein écran : on peut redémarrer Chut sans que ça se remarque.</summary>
        public bool Calme { get { return (EtatActuel == Etat.Ouvert || EtatActuel == Etat.EnPause) && !verificateur.Occupe && !PleinEcran.EnCours(); } }

        /// <summary>L'appli qui dicte en ce moment, ou null.</summary>
        public string AppliActuelle { get { return appliActuelle; } }

        /// <summary>Les dictées de la dernière heure. Gardées en mémoire seulement, jamais écrites.</summary>
        public IList<DicteePassee> Historique()
        {
            lock (historique)
            {
                historique.RemoveAll(delegate(DicteePassee d) { return DateTime.Now - d.Debut > TimeSpan.FromHours(1); });
                return historique.ToArray();
            }
        }

        /// <summary>Nombre de vraies dictées pendant lesquelles Discord a été coupé.</summary>
        public int Dictees { get { return dictees; } }

        /// <summary>Ce que montre le vrai bouton micro de Discord pour la coupure en cours, ou la dernière.</summary>
        public Constat Constat { get { return verificateur.Constat; } }

        /// <summary>Le micro est coupé dans Discord : vrai, faux, ou null si on ne sait pas.</summary>
        public bool? BoutonMuet { get { return verificateur.DernierEtat; } }

        /// <summary>Demande une relecture du bouton, disponible peu après dans <see cref="BoutonMuet"/>.</summary>
        public void RegarderBouton() { verificateur.Regarder(); }

        volatile bool raccourciMuet;

        /// <summary>À la dernière dictée, Discord n'a pas réagi à la touche : son raccourci manque ou a changé.</summary>
        public bool RaccourciMuet { get { return raccourciMuet; } }

        /// <summary>Pourquoi Discord n'est pas coupé, quand l'état est PasCoupe.</summary>
        public string Raison { get { return raison; } }

        public Touche Touche
        {
            get { return touche; }
            set { touche = value; reveil.Set(); }
        }

        public bool Actif
        {
            get { lock (decideur) return decideur.Actif; }
            set { lock (decideur) decideur.Actif = value; reveil.Set(); }
        }

        /// <summary>Les applis vues avec un micro, par ordre alphabétique.</summary>
        public List<AppliVue> ApplisVues()
        {
            var liste = new List<AppliVue>();
            lock (vues)
                foreach (var v in vues) 
                    liste.Add(new AppliVue
                    {
                        Cle = v.Key,
                        Nom = noms[v.Key],
                        Choix = Reglages.Appli(v.Key),
                        Automatique = applis.Classer(v.Value) == Genre.Ignoree ? "ignorée" : applis.RaisonEcart(v.Value) != null ? "ignorée pour l'instant" : "coupe Discord"
                    });
            var autres = new HashSet<string>(Reglages.ApplisChoisies());
            lock (vues) autres.UnionWith(choisies);
            foreach (var cle in autres)
                if (!liste.Exists(delegate(AppliVue v) { return v.Cle == cle; })) liste.Add(new AppliVue { Cle = cle, Nom = cle, Choix = Reglages.Appli(cle) });
            liste.Sort(delegate(AppliVue x, AppliVue y) { return string.Compare(x.Nom, y.Nom, StringComparison.CurrentCultureIgnoreCase); });
            return liste;
        }

        /// <param name="choix">Vrai : toujours couper. Faux : jamais. Null : automatique.</param>
        public void ChoisirAppli(string cle, bool? choix)
        {
            Reglages.ChoisirAppli(cle, choix);
            lock (vues) { applis.Oublier(cle); choisies.Add(cle); }
            reveil.Set();
        }

        string NomLisible(string chemin)
        {
            if (chemin == null) return null;
            lock (vues) return noms[Applis.Cle(chemin)];
        }

        void Signaler(string chemin)
        {
            var signal = AppliEcartee;
            if (signal != null) signal(NomLisible(chemin));
        }

        void Noter(IList<Source> actives)
        {
            foreach (var s in actives)
            {
                string cle = Applis.Cle(s.Chemin);
                lock (vues)
                {
                    if (vues.ContainsKey(cle)) continue;
                    noms[cle] = LireNom(s.Chemin);
                    vues[cle] = s.Chemin;
                    if (applis.Classer(s.Chemin) == Genre.Ignoree) Journal.Ecrire(noms[cle] + " utilise le micro : ignoré");
                }
            }
        }

        // « Google Chrome » plutôt que « chrome » : la description inscrite dans le programme.
        static string LireNom(string chemin)
        {
            string nom = null;
            try { nom = FileVersionInfo.GetVersionInfo(chemin).FileDescription; }
            catch (Exception) { } // un nom d'affichage ne vaut pas une panne : on prend celui du fichier
            nom = nom == null ? "" : nom.Trim();
            if (nom == "" || nom == "Electron") nom = Path.GetFileNameWithoutExtension(chemin);
            return nom.Length > 32 ? nom.Substring(0, 31) + "…" : nom;
        }

        public void Demarrer()
        {
            verificateur.Demarrer();
            casque.Demarrer();
            boucle.Start();
        }

        /// <summary>Arrête la boucle, qui relâche la touche en sortant.</summary>
        public void Arreter()
        {
            arret.Set();
            // Un appel audio peut rester coincé dans Windows : on n'attend pas pour rouvrir le micro.
            if (boucle.IsAlive && !boucle.Join(2000)) RelacherDUrgence();
            verificateur.Arreter();
            casque.Arreter();
        }

        public void RelacherDUrgence()
        {
            fantome.RelacherDUrgence();
            casque.Arreter();
        }

        /// <summary>Test du guide : coupe Discord pendant quelques secondes.</summary>
        public void CouperPendant(int dureeMs) { Maintenir(dureeMs, false); }

        /// <summary>Enregistrement du raccourci : une frappe courte, sans rien afficher à l'écran.</summary>
        public void Frapper() { Maintenir(250, true); }

        void Maintenir(int dureeMs, bool discret)
        {
            frappeDiscrete = discret;
            lock (decideur) decideur.Maintenir(horloge.ElapsedMilliseconds, dureeMs);
            reveil.Set();
        }

        // « Coupé » seulement si le bouton de Discord le montre, ou à défaut si la touche est bien partie.
        Etat Juger(bool aVerifier, bool actif, int echecs, bool recue, bool refusee, long depuisMs, Etat precedent)
        {
            if (!aVerifier)
            {
                if (verificateur.Occupe && depuisMs < ReouvertureMaxMs) return precedent; // réouverture pas encore vérifiée
                if (verificateur.Fin != Fin.Rouvert) return Etat.ResteCoupe;
                return !actif ? Etat.EnPause : echecs >= EchecsAvantAlerte ? Etat.MicroIllisible : Etat.Ouvert;
            }
            var constat = verificateur.Constat;
            if (constat == Constat.EnAttente && depuisMs >= VerificationMaxMs) constat = Constat.Illisible;
            // Coupé puis rouvert en pleine dictée : ce n'est pas la touche, c'est quelqu'un.
            raison = refusee ? "une fenêtre administrateur bloque Chut" : precedent == Etat.Coupe ? "son micro a été rouvert" : precedent == Etat.PasCoupe ? raison : verificateur.PageOuverte ? "ferme ses paramètres" : "vérifie son raccourci " + touche.Nom;
            // Discord n'a pas bougé alors que la touche est bien partie : le guide est à refaire.
            if (constat == Constat.Coupe) raccourciMuet = false;
            else if (constat == Constat.PasCoupe && recue && precedent != Etat.Coupe && !verificateur.PageOuverte) raccourciMuet = true;
            switch (constat)
            {
                case Constat.Coupe: return Etat.Coupe;
                case Constat.PasCoupe: return Etat.PasCoupe;
                case Constat.Illisible: return recue ? Etat.Coupe : refusee ? Etat.PasCoupe : precedent;
                default: return precedent;
            }
        }

        bool ASuivre(string chemin) { lock (vues) return applis.ASuivre(chemin); }

        void Boucler()
        {
            var signaux = new WaitHandle[] { arret, reveil };
            Etat? precedent = null;
            string appli = null, appliPrecedente = null, dictee;
            bool etaitEnVocal = false, verifie = false, annoncee = false;
            int echecs = 0, attente;
            long refuseeDepuis = -1, verifieDepuis = 0;
            try
            {
                do
                {
                    dictee = null;
                    bool proche = false;
                    try
                    {
                        micro.Relever(horloge.ElapsedMilliseconds);
                        lock (vues) dictee = applis.Dictee(micro.Actives, horloge.ElapsedMilliseconds);
                        proche = micro.Connait(ASuivre);
                        echecs = 0;
                    }
                    catch (Exception e)
                    {
                        // Service audio redémarré, micro débranché : on repart de zéro au prochain passage.
                        if (++echecs == EchecsAvantAlerte) Journal.Ecrire("micros illisibles : " + e.Message);
                        micro.Reinitialiser();
                    }
                    discordEnVocal = micro.DiscordEcoute;

                    long maintenant = horloge.ElapsedMilliseconds;
                    bool couper, actif, enDictee;
                    lock (decideur)
                    {
                        couper = decideur.DoitCouper(dictee != null, micro.DiscordEcoute, maintenant);
                        actif = decideur.Actif;
                        enDictee = actif && decideur.EnDictee;
                    }
                    bool recue = fantome.Accorder(couper, touche);
                    casque.Voulu = couper && enDictee && Reglages.Casque;
                    if (!couper || recue) refuseeDepuis = -1;
                    else if (refuseeDepuis < 0) refuseeDepuis = maintenant;

                    // La touche d'abord, les noms et le journal ensuite : ils lisent le disque.
                    if (echecs == 0)
                    {
                        Noter(micro.Actives);
                        if (dictee != null) appli = NomLisible(dictee);
                        foreach (var chemin in applis.NouvellesEcartees)
                        {
                            Journal.Ecrire(NomLisible(chemin) + " " + applis.RaisonEcart(chemin) + " : ignoré");
                            if (annoncee) Signaler(chemin);
                        }
                        // On arrive en vocal pendant qu'une appli garde le micro : autant le savoir avant d'y dicter.
                        if (micro.DiscordEcoute && !etaitEnVocal) verificateur.Regarder();
                        if (micro.DiscordEcoute && !etaitEnVocal)
                            foreach (var s in micro.Actives)
                            {
                                string ecart = applis.RaisonEcart(s.Chemin);
                                if (ecart == null || ecart == Applis.EnPleinEcran || Reglages.Appli(Applis.Cle(s.Chemin)) != null) continue;
                                Journal.Ecrire("entrée en vocal, mais " + NomLisible(s.Chemin) + " garde le micro : y dicter ne coupera pas Discord");
                                Signaler(s.Chemin);
                            }
                        etaitEnVocal = micro.DiscordEcoute;
                    }
                    // Une frappe du guide ne se vérifie pas : elle sert à enregistrer le raccourci, pas à couper.
                    bool aVerifier = couper && (enDictee || !frappeDiscrete);
                    if (aVerifier != verifie)
                    {
                        verifie = aVerifier;
                        verifieDepuis = maintenant;
                        if (aVerifier) verificateur.Couper(); else verificateur.Rouvrir();
                    }

                    Etat etat = Juger(aVerifier, actif, echecs, recue, refuseeDepuis >= 0 && maintenant - refuseeDepuis >= RefusAvantAlerteMs, maintenant - verifieDepuis, precedent ?? Etat.Ouvert);
                    // Pendant que Discord se rouvre, on garde le nom affiché.
                    string appliAffichee = !aVerifier && etat == Etat.Coupe ? appliPrecedente : aVerifier && enDictee ? appli : null;
                    if (etat != precedent || (etat == Etat.Coupe && appliAffichee != appliPrecedente))
                    {
                        string qui = appliAffichee == null ? "Essai du guide" : appliAffichee + " écoute";
                        if (etat == Etat.Coupe)
                        {
                            if (enDictee && !annoncee)
                            {
                                annoncee = true;
                                dictees++;
                                lock (historique) historique.Add(new DicteePassee { Appli = appliAffichee, Debut = DateTime.Now });
                            }
                            Journal.Ecrire(qui + " : Discord coupé (" + (Constat == Constat.Coupe ? touche.Nom + ", vérifié en " + (maintenant - verifieDepuis) + " ms" : touche.Nom) + ")");
                        }
                        else if (etat == Etat.PasCoupe) Journal.Ecrire(qui + " : Discord n'est PAS coupé, " + raison);
                        else if (precedent == Etat.Coupe || precedent == Etat.PasCoupe)
                        {
                            if (annoncee) lock (historique) if (historique.Count > 0) historique[historique.Count - 1].Duree = DateTime.Now - historique[historique.Count - 1].Debut;
                            annoncee = false;
                            Journal.Ecrire(etat == Etat.ResteCoupe ? "fin de dictée : le micro de Discord est RESTÉ coupé" : "fin de dictée : Discord rouvert");
                        }
                        precedent = etat;
                        appliPrecedente = appliAffichee;
                        etatActuel = (int)etat;
                        appliActuelle = appliAffichee;
                        var suivi = EtatChange;
                        if (suivi != null) suivi(etat, appliAffichee);
                    }
                    attente = couper || proche ? IntervalleActifMs : IntervalleReposMs;
                }
                while (WaitHandle.WaitAny(signaux, attente) != 0);
            }
            finally
            {
                fantome.Accorder(false, touche);
                micro.Dispose();
            }
        }
    }
}
