// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Chut")]
[assembly: AssemblyProduct("Chut")]
[assembly: AssemblyCompany("ditess")]
[assembly: AssemblyDescription("Coupe ton micro Discord pendant que tu dictes dans une autre appli")]
[assembly: AssemblyCopyright("© 2026 ditess. Tous droits réservés.")]
[assembly: AssemblyVersion("4.4.1.0")]

namespace Chut
{
    static class Programme
    {
        /// <summary>Vide en temps normal. Les essais y mettent un nom, pour ne pas toucher au Chut installé.</summary>
        public static readonly string Essai = Environment.GetEnvironmentVariable("CHUT_ESSAI") ?? "";

        [STAThread]
        static void Main(string[] args)
        {
            try { Lancer(args); }
            catch (UnauthorizedAccessException)
            {
                // Un Chut lancé en administrateur refuse de nous parler.
                if (Array.IndexOf(args, "--quitter") < 0)
                    MessageBox.Show("Chut tourne déjà en administrateur. Quitte-le (clic droit sur son icône près de l'horloge), puis relance-le normalement.", "Chut");
            }
        }

        static void Lancer(string[] args)
        {
#if STORE
            string nom = @"Local\ChutStore" + Essai;
#else
            if (Installation.Demandee(args)) { Installation.Executer(args); return; }
            string nom = @"Local\Chut" + Essai;
#endif
            bool auDemarrage = Array.IndexOf(args, "--demarrage") >= 0;
            bool premier;
            using (var instance = new Mutex(true, nom + ".Instance", out premier))
            using (var quitter = new EventWaitHandle(false, EventResetMode.AutoReset, nom + ".Quitter"))
            using (var reglages = new EventWaitHandle(false, EventResetMode.AutoReset, nom + ".Reglages"))
            {
                bool demandeArret = Array.IndexOf(args, "--quitter") >= 0;
                if (!premier)
                {
                    if (auDemarrage) return;
                    // Déjà lancé : on lui passe la demande. Relancer Chut rouvre donc le guide.
                    (demandeArret ? quitter : reglages).Set();
                    if (demandeArret) try { instance.WaitOne(5000); } catch (AbandonedMutexException) { }
                    return;
                }
                if (demandeArret) return;

                Moteur moteur = null;
#if STORE
                Journal.Ouvrir(Path.Combine(Paquet.Dossier, "journal.txt"));
                Paquet.ArreterAncien();
                Paquet.RelancerApresMiseAJour();
                // Ouvert depuis le menu Démarrer : on montre la fenêtre. Seul le démarrage de Windows est discret.
                bool ouvrir = !auDemarrage;
#else
                Installation.InscrireSiEnPlace();
                Journal.Ouvrir(Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), "journal.txt"));
                bool ouvrir = Array.IndexOf(args, "--installe") >= 0 || Array.IndexOf(args, "--reglages") >= 0;
#endif
                // Une erreur d'affichage est notée et n'arrête pas Chut ; une erreur grave est notée avant l'arrêt.
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { Journal.Ecrire("erreur : " + e.Exception); };
                AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e) 
                {
                    if (moteur != null) moteur.RelacherDUrgence();
                    Journal.Ecrire("arrêt sur erreur : " + e.ExceptionObject);
                };
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                // --touche, --ecouter, --discord et --plafond ne servent qu'aux essais.
                string touche = Option(args, "--touche"), seulement = Option(args, "--ecouter");
                moteur = new Moteur(seulement == null ? null : seulement.Split(','), (Option(args, "--discord") ?? "discord,vesktop").Split(','), touche == null ? Reglages.Touche : Touche.Nommee(touche), long.Parse(Option(args, "--plafond") ?? "300000"));
                using (var appli = new Icone(moteur, quitter, reglages))
                {
                    Journal.Ecrire("Chut " + Assembly.GetExecutingAssembly().GetName().Version.ToString(3) + " démarre, touche " + moteur.Touche.Nom);
                    if (ouvrir) appli.Ouvrir();
                    if (Array.IndexOf(args, "--maj") >= 0) appli.DireAJour();
                    Application.Run(appli);
                }
                GC.KeepAlive(instance);
            }
        }

        static string Option(string[] args, string nom)
        {
            int i = Array.IndexOf(args, nom);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }

    /// <summary>L'icône près de l'horloge, son menu et la pastille.</summary>
    class Icone : ApplicationContext
    {
        readonly Moteur moteur;
        readonly NotifyIcon icone = new NotifyIcon();
        readonly Control filUI = new Control();
        readonly Pastille pastille = new Pastille();
        readonly Icon ouvert, coupe, bloque, gris;
        readonly ToolStripMenuItem titre, pause;
        readonly RegisteredWaitHandle attenteQuitter, attenteReglages;
        readonly Vitrine vitrine;
        readonly MiseAJour maj;
        Etat etat = Etat.Ouvert;
        string ecartee;
        bool ferme;

        public Icone(Moteur moteur, WaitHandle quitter, WaitHandle reglages)
        {
            this.moteur = moteur;
            int taille = SystemInformation.SmallIconSize.Width;
            ouvert = EnIcone(Dessin.Visage(taille, Theme.Lavande, Theme.Fond, false));
            coupe = EnIcone(Dessin.Visage(taille, Theme.Magenta, Color.White, true));
            bloque = EnIcone(Dessin.Visage(taille, Theme.Jaune, Theme.Fond, false));
            gris = EnIcone(Dessin.Visage(taille, Theme.TexteEfface, Theme.Fond, true));

            maj = new MiseAJour(delegate { return moteur.Calme && !vitrine.Regardee; });
            vitrine = new Vitrine(moteur, maj, delegate
            {
                SurUI(delegate { if (!ferme) icone.ShowBalloonTip(5000, "Chut reste actif", "Son icône est près de l'horloge, parfois rangée sous la flèche ^. Double-clique dessus pour rouvrir la fenêtre.", ToolTipIcon.None); });
            });
            filUI.CreateControl();
            var poignee = filUI.Handle; // force la création : BeginInvoke en a besoin
            icone.ContextMenuStrip = CreerMenu(Ouvrir, delegate { moteur.Actif = !moteur.Actif; }, delegate { Quitter("menu"); }, out titre, out pause);
            icone.DoubleClick += delegate { Ouvrir(); };
            Afficher(Etat.Ouvert, null);
            icone.Visible = true;

            SystemEvents.SessionEnding += FinDeSession;
            attenteQuitter = ThreadPool.RegisterWaitForSingleObject(quitter, delegate { SurUI(QuitterSiPossible); }, null, -1, false);
            attenteReglages = ThreadPool.RegisterWaitForSingleObject(reglages, delegate { SurUI(Ouvrir); }, null, -1, false);
            moteur.EtatChange += delegate(Etat e, string appli) { SurUI(delegate { Afficher(e, appli); }); };
            moteur.AppliEcartee += delegate(string appli) { SurUI(delegate { SignalerEcart(appli); }); };
            moteur.Demarrer();
            maj.Demarrer();
        }

        public static ContextMenuStrip CreerMenu(Action ouvrir, Action basculer, Action quitter, out ToolStripMenuItem titre, out ToolStripMenuItem pause)
        {
            var menu = new ContextMenuStrip { Renderer = new RenduMenuSombre(), Font = new Font("Segoe UI", 10f), BackColor = Theme.Fond, ShowImageMargin = false };
            titre = new ToolStripMenuItem("Prêt") { Enabled = false };
            pause = new ToolStripMenuItem("Mettre en pause", null, delegate { basculer(); });
            menu.Items.Add(titre);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Ouvrir Chut", null, delegate { ouvrir(); });
            menu.Items.Add(pause);
            menu.Items.Add("Quitter", null, delegate { quitter(); });
            foreach (ToolStripItem ligne in menu.Items) if (!(ligne is ToolStripSeparator)) ligne.Padding = new Padding(0, 5, 0, 5);
            return menu;
        }

        void SurUI(Action action)
        {
            try { filUI.BeginInvoke(action); }
            catch (InvalidOperationException) { } // l'appli est en train de se fermer
        }

        void Afficher(Etat nouveau, string appli)
        {
            var avant = etat;
            etat = nouveau;
            icone.Icon = etat == Etat.Ouvert ? ouvert : etat == Etat.Coupe ? coupe : etat == Etat.PasCoupe || etat == Etat.ResteCoupe ? bloque : gris;
            titre.Text = etat == Etat.Ouvert ? "Prêt"
                : etat == Etat.Coupe ? "Discord coupé"
                : etat == Etat.PasCoupe ? "Discord n'est PAS coupé"
                : etat == Etat.ResteCoupe ? "Discord est resté coupé"
                : etat == Etat.EnPause ? "En pause"
                : "Windows ne donne pas l'état du micro";
            icone.Text = "Chut : " + titre.Text;

            string gardien = ecartee;
            if (etat != Etat.Coupe) ecartee = null;
            pause.Text = etat == Etat.EnPause ? "Reprendre" : "Mettre en pause";
            if (!Reglages.Pastille) { pastille.Cacher(); return; }
            if (etat == Etat.Coupe) pastille.Montrer("Discord coupé", appli, Ton.Coupe, 0);
            else if (etat == Etat.PasCoupe) pastille.Montrer("Discord n'est pas coupé", moteur.Raison, Ton.Alerte, 0);
            else if (etat == Etat.ResteCoupe) pastille.Montrer("Ton micro Discord est resté coupé", "vérifie-le", Ton.Alerte, 8000);
            else if (avant == Etat.Coupe && gardien != null) pastille.Montrer("Discord rouvert", gardien + " garde le micro ouvert", Ton.Alerte, 6000);
            else if (avant == Etat.Coupe) pastille.Montrer("Discord rouvert", null, Ton.Ouvert, 1300);
            else pastille.Cacher();
        }

        void SignalerEcart(string appli)
        {
            if (etat == Etat.Coupe) ecartee = appli; // dit à la réouverture, qui suit juste après
            else if (Reglages.Pastille) pastille.Montrer(appli + " garde le micro ouvert", "y dicter ne coupera pas Discord", Ton.Alerte, 6000);
        }

        /// <summary>L'accueil, ou le guide tant que Discord n'est pas réglé.</summary>
        public void Ouvrir()
        {
            if (Reglages.DiscordRegle) vitrine.MontrerAccueil(); else vitrine.MontrerGuide();
        }

        /// <summary>Juste après une mise à jour faite toute seule : un mot, sans rien ouvrir.</summary>
        public void DireAJour()
        {
            if (Reglages.Pastille) pastille.Montrer("Chut est à jour", "version " + MiseAJour.Actuelle, Ton.Ouvert, 3500);
        }

        // Une mise à jour ne doit pas rouvrir le micro au milieu d'une phrase : elle attendra le prochain moment calme.
        void QuitterSiPossible()
        {
            if (ferme) return;
            if (maj.EnCours && !moteur.Calme) maj.Reporter(); else Quitter("installateur");
        }

        void FinDeSession(object s, SessionEndingEventArgs e) { Journal.Ecrire("fermeture de Windows"); }

        void Quitter(string origine)
        {
            Journal.Ecrire("Chut s'arrête (" + origine + ")");
            ExitThread();
        }

        protected override void ExitThreadCore()
        {
            if (!ferme)
            {
                ferme = true;
                SystemEvents.SessionEnding -= FinDeSession;
                attenteQuitter.Unregister(null);
                attenteReglages.Unregister(null);
                maj.Arreter();
                moteur.Arreter();
                vitrine.Fermer();
                pastille.Dispose();
                icone.Visible = false;
                icone.Dispose();
            }
            base.ExitThreadCore();
        }

        static Icon EnIcone(Bitmap image) { using (image) return Icon.FromHandle(image.GetHicon()); }
    }
}
