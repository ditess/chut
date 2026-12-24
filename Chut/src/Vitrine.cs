// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Threading;
using System.Windows.Threading;

namespace Chut
{
    /// <summary>
    /// Les fenêtres, sur leur propre fil. Rien n'est chargé tant qu'on n'ouvre rien : au quotidien, Chut reste léger.
    /// </summary>
    class Vitrine
    {
        readonly Moteur moteur;
        readonly MiseAJour maj;
        readonly Action refermee;
        readonly object verrou = new object();
        Dispatcher fil;
        volatile Accueil accueil;
        volatile Guide guide;

        /// <param name="refermee">Appelé, sur le fil des fenêtres, quand la dernière vient d'être fermée.</param>
        public Vitrine(Moteur moteur, MiseAJour maj, Action refermee)
        {
            this.maj = maj;
            this.moteur = moteur;
            this.refermee = refermee;
        }

        const int OublieeMs = 5 * 60 * 1000;
        volatile bool devant;
        volatile int quitteeA;

        /// <summary>
        /// Quelqu'un se sert d'une fenêtre de Chut, ou s'en servait il y a peu. Ouverte mais oubliée derrière
        /// un jeu, elle ne doit pas empêcher Chut de se mettre à jour.
        /// </summary>
        public bool Regardee { get { return guide != null || (accueil != null && (devant || unchecked(Environment.TickCount - quitteeA) < OublieeMs)); } }

        public void MontrerAccueil() { Sur(OuvrirAccueil); }
        public void MontrerGuide() { Sur(OuvrirGuide); }

        public void Fermer()
        {
            lock (verrou) if (fil != null) fil.InvokeShutdown();
        }

        void OuvrirAccueil()
        {
            if (accueil == null)
            {
                accueil = new Accueil(moteur, OuvrirGuide, maj);
                quitteeA = Environment.TickCount;
                accueil.Activated += delegate { devant = true; };
                accueil.Deactivated += delegate { devant = false; quitteeA = Environment.TickCount; };
                accueil.Closed += delegate { accueil = null; devant = false; Prevenir(); };
                accueil.Show();
                if (maj != null) maj.Rafraichir();
            }
            Devant(accueil);
        }

        void OuvrirGuide()
        {
            if (guide == null)
            {
                guide = new Guide(moteur, OuvrirAccueil);
                guide.Closed += delegate { guide = null; Prevenir(); };
                guide.Show();
            }
            Devant(guide);
        }

        static void Devant(System.Windows.Window f)
        {
            if (f.WindowState == System.Windows.WindowState.Minimized) f.WindowState = System.Windows.WindowState.Normal;
            f.Activate();
        }

        void Prevenir()
        {
            if (accueil != null || guide != null) return;
            refermee();
            // Plus rien à l'écran : la mémoire des fenêtres est rendue à Windows, pour le jeu en cours par exemple.
            var menage = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            menage.Tick += delegate
            {
                menage.Stop();
                if (accueil != null || guide != null) return;
                GC.Collect();
                GC.WaitForPendingFinalizers();
                SetProcessWorkingSetSize(new IntPtr(-1), new IntPtr(-1), new IntPtr(-1));
            };
            menage.Start();
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        static extern bool SetProcessWorkingSetSize(IntPtr processus, IntPtr mini, IntPtr maxi);

        void Sur(Action action)
        {
            lock (verrou)
            {
                if (fil == null)
                {
                    var pret = new ManualResetEvent(false);
                    var t = new Thread(delegate()
                    {
                        fil = Dispatcher.CurrentDispatcher;
                        // Une erreur d'affichage ne doit pas arrêter la coupure du micro.
                        fil.UnhandledException += delegate(object s, DispatcherUnhandledExceptionEventArgs e) { Journal.Ecrire("erreur d'affichage : " + e.Exception); e.Handled = true; };
                        pret.Set();
                        Dispatcher.Run();
                    }) { IsBackground = true, Name = "Chut fenêtres" };
                    t.SetApartmentState(ApartmentState.STA);
                    t.Start();
                    pret.WaitOne();
                }
                fil.BeginInvoke(action);
            }
        }
    }
}
