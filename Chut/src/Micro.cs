// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace Chut
{
    /// <summary>
    /// Demande à Windows quelles applis utilisent un micro en ce moment.
    /// N'ouvre jamais le micro : aucun son n'est lu ni enregistré.
    /// </summary>
    class SurveillantMicro : IAudioSessionNotification, IDisposable
    {
        const int Capture = 1, PeripheriqueActif = 1, SessionActive = 1, SessionExpiree = 2, ToutContexte = 23;
        const long RelectureSessionsMs = 1000, RelecturePeripheriquesMs = 3000;

        class Suivie
        {
            public IAudioSessionControl2 Session;
            public string Chemin;
            public uint Pid;
        }

        readonly HashSet<string> seulement;
        readonly string[] discord;
        readonly EventWaitHandle reveil;
        readonly List<IAudioSessionManager2> micros = new List<IAudioSessionManager2>();
        readonly List<Suivie> sessions = new List<Suivie>();
        readonly List<Suivie> sessionsDiscord = new List<Suivie>();
        readonly List<Source> actives = new List<Source>();
        string peripheriques = "";
        long prochainsPeripheriques = long.MinValue, prochainesSessions = long.MinValue;
        volatile bool sessionCreee;

        /// <param name="seulement">Pour les essais : les seuls programmes à regarder. Null les regarde tous.</param>
        /// <param name="discord">Débuts de noms acceptés pour Discord (Discord, DiscordPTB, DiscordCanary…).</param>
        /// <param name="reveil">Signalé dès qu'une appli ouvre un micro.</param>
        public SurveillantMicro(IEnumerable<string> seulement, IEnumerable<string> discord, EventWaitHandle reveil)
        {
            this.seulement = seulement == null ? null : new HashSet<string>(seulement, StringComparer.OrdinalIgnoreCase);
            this.discord = new List<string>(discord).ToArray();
            this.reveil = reveil;
        }

        /// <summary>Les applis qui utilisent un micro au dernier relevé, sans Discord.</summary>
        public IList<Source> Actives { get { return actives; } }
        public bool DiscordEcoute { get; private set; }

        /// <summary>Une de ces applis a une session micro, même fermée : elle peut la rouvrir sans prévenir.</summary>
        public bool Connait(Func<string, bool> appli)
        {
            foreach (var s in sessions) if (appli(s.Chemin)) return true;
            return false;
        }

        public void Relever(long maintenant)
        {
            if (maintenant >= prochainsPeripheriques)
            {
                RelirePeripheriques();
                prochainsPeripheriques = maintenant + RelecturePeripheriquesMs;
            }
            if (sessionCreee || maintenant >= prochainesSessions)
            {
                sessionCreee = false;
                RelireSessions();
                prochainesSessions = maintenant + RelectureSessionsMs;
            }
            actives.Clear();
            foreach (var s in sessions) if (Active(s)) actives.Add(new Source { Chemin = s.Chemin, PleinEcran = PleinEcran.EstOccupePar(s.Pid) });
            DiscordEcoute = false;
            foreach (var s in sessionsDiscord) if (Active(s)) DiscordEcoute = true;
        }

        /// <summary>Repart de zéro : service audio redémarré, micro débranché…</summary>
        public void Reinitialiser()
        {
            actives.Clear();
            DiscordEcoute = false;
            OublierSessions();
            foreach (var micro in micros)
            {
                try { micro.UnregisterSessionNotification(this); } catch (Exception) { } // déjà mort, rien à désabonner
                Marshal.ReleaseComObject(micro);
            }
            micros.Clear();
            peripheriques = "";
            prochainsPeripheriques = prochainesSessions = long.MinValue;
        }

        public void Dispose() { Reinitialiser(); }

        // Appelée par Windows sur un de ses fils : on se contente de réveiller la boucle.
        int IAudioSessionNotification.OnSessionCreated(IntPtr session)
        {
            sessionCreee = true;
            reveil.Set();
            return 0;
        }

        void RelirePeripheriques()
        {
            var trouves = new List<IMMDevice>();
            var noms = new StringBuilder();
            var enumerateur = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDeviceCollection liste = null;
            try
            {
                Verifie(enumerateur.EnumAudioEndpoints(Capture, PeripheriqueActif, out liste));
                int n;
                Verifie(liste.GetCount(out n));
                for (int i = 0; i < n; i++)
                {
                    IMMDevice appareil;
                    string id;
                    if (liste.Item(i, out appareil) != 0) continue;
                    trouves.Add(appareil);
                    if (appareil.GetId(out id) == 0) noms.Append(id).Append('|');
                }
                if (noms.ToString() == peripheriques) return;

                Reinitialiser();
                bool complet = true;
                foreach (var appareil in trouves)
                {
                    object o;
                    var iid = typeof(IAudioSessionManager2).GUID;
                    if (appareil.Activate(ref iid, ToutContexte, IntPtr.Zero, out o) != 0) { complet = false; continue; }
                    var micro = (IAudioSessionManager2)o;
                    micros.Add(micro);
                    // Sans abonnement, la relecture chaque seconde suffit : l'échec n'est pas grave.
                    micro.RegisterSessionNotification(this);
                }
                // Un micro pas encore prêt (Bluetooth, service audio qui redémarre) : liste oubliée, on réessaiera.
                peripheriques = complet ? noms.ToString() : "";
            }
            finally
            {
                foreach (var appareil in trouves) Marshal.ReleaseComObject(appareil);
                if (liste != null) Marshal.ReleaseComObject(liste);
                Marshal.ReleaseComObject(enumerateur);
            }
        }

        void RelireSessions()
        {
            OublierSessions();
            int muets = 0;
            foreach (var micro in micros)
            {
                IAudioSessionEnumerator liste;
                int hr = micro.GetSessionEnumerator(out liste);
                if (hr != 0)
                {
                    // Un micro en panne ne doit pas empêcher de surveiller les autres.
                    if (++muets == micros.Count) Verifie(hr);
                    continue;
                }
                try
                {
                    int n;
                    if (liste.GetCount(out n) != 0) continue;
                    for (int i = 0; i < n; i++)
                    {
                        object o;
                        if (liste.GetSession(i, out o) != 0) continue;
                        if (!Suivre((IAudioSessionControl2)o)) Marshal.ReleaseComObject(o);
                    }
                }
                finally { Marshal.ReleaseComObject(liste); }
            }
        }

        bool Suivre(IAudioSessionControl2 session)
        {
            int etat;
            uint pid;
            if (session.GetState(out etat) != 0 || etat == SessionExpiree) return false;
            // Pas de test sur 0 : Windows renvoie un code positif pour les sessions partagées.
            if (session.GetProcessId(out pid) < 0) return false;
            string chemin = CheminDuProcessus(pid), nom = Path.GetFileNameWithoutExtension(chemin);
            if (chemin == "") return false;
            var suivie = new Suivie { Session = session, Chemin = chemin, Pid = pid };
            foreach (var debut in discord)
                if (nom.StartsWith(debut, StringComparison.OrdinalIgnoreCase)) { sessionsDiscord.Add(suivie); return true; }
            if (seulement != null && !seulement.Contains(nom)) return false;
            sessions.Add(suivie);
            return true;
        }

        static bool Active(Suivie s)
        {
            int etat;
            return s.Session.GetState(out etat) == 0 && etat == SessionActive;
        }

        void OublierSessions()
        {
            foreach (var s in sessions) Marshal.ReleaseComObject(s.Session);
            foreach (var s in sessionsDiscord) Marshal.ReleaseComObject(s.Session);
            sessions.Clear();
            sessionsDiscord.Clear();
        }

        public static string CheminDuProcessus(uint pid)
        {
            const uint LectureLimitee = 0x1000;
            IntPtr h = OpenProcess(LectureLimitee, false, pid);
            if (h == IntPtr.Zero) return "";
            try
            {
                var chemin = new StringBuilder(1024);
                int taille = chemin.Capacity;
                return QueryFullProcessImageName(h, 0, chemin, ref taille) ? chemin.ToString() : "";
            }
            finally { CloseHandle(h); }
        }

        static void Verifie(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }

        [DllImport("kernel32.dll", SetLastError = true)]
        static extern IntPtr OpenProcess(uint acces, bool heriter, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern bool QueryFullProcessImageName(IntPtr h, int options, StringBuilder chemin, ref int taille);
        [DllImport("kernel32.dll")]
        static extern bool CloseHandle(IntPtr h);
    }

    /// <summary>Repère un programme qui remplit tout un écran, sans barre de titre : presque toujours un jeu.</summary>
    static class PleinEcran
    {
        const int Style = -16, BarreDeTitre = 0x00C00000, EcranLePlusProche = 2;

        /// <summary>N'importe quel programme en plein écran, sauf le bureau de Windows.</summary>
        public static bool EnCours()
        {
            uint devant, bureau;
            GetWindowThreadProcessId(GetForegroundWindow(), out devant);
            GetWindowThreadProcessId(GetShellWindow(), out bureau);
            return devant != 0 && devant != bureau && EstOccupePar(devant);
        }

        public static bool EstOccupePar(uint pid)
        {
            IntPtr fenetre = GetForegroundWindow();
            uint devant;
            GetWindowThreadProcessId(fenetre, out devant);
            if (fenetre == IntPtr.Zero || devant != pid || (GetWindowLong(fenetre, Style) & BarreDeTitre) == BarreDeTitre) return false;
            RECT f;
            var ecran = new MONITORINFO { Taille = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (!GetWindowRect(fenetre, out f) || !GetMonitorInfo(MonitorFromWindow(fenetre, EcranLePlusProche), ref ecran)) return false;
            return f.Gauche <= ecran.Ecran.Gauche && f.Haut <= ecran.Ecran.Haut && f.Droite >= ecran.Ecran.Droite && f.Bas >= ecran.Ecran.Bas;
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Gauche, Haut, Droite, Bas; }
        [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int Taille; public RECT Ecran, Travail; public int Options; }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern IntPtr GetShellWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern IntPtr MonitorFromWindow(IntPtr h, int options);
        [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr h, ref MONITORINFO infos);
    }

    // Interfaces audio de Windows. Les méthodes "NonUtilisee" gardent la place des fonctions
    // qui précèdent dans l'interface : ne pas les retirer ni les réordonner.

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int sens, int etats, out IMMDeviceCollection liste);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceCollection
    {
        [PreserveSig] int GetCount(out int n);
        [PreserveSig] int Item(int i, out IMMDevice appareil);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice
    {
        [PreserveSig] int Activate(ref Guid iid, int contexte, IntPtr parametres, [MarshalAs(UnmanagedType.IUnknown)] out object o);
        [PreserveSig] int NonUtilisee1();
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionManager2
    {
        [PreserveSig] int NonUtilisee1();
        [PreserveSig] int NonUtilisee2();
        [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator sessions);
        [PreserveSig] int RegisterSessionNotification(IAudioSessionNotification abonne);
        [PreserveSig] int UnregisterSessionNotification(IAudioSessionNotification abonne);
    }

    [ComImport, Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionNotification
    {
        [PreserveSig] int OnSessionCreated(IntPtr session);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionEnumerator
    {
        [PreserveSig] int GetCount(out int n);
        [PreserveSig] int GetSession(int i, [MarshalAs(UnmanagedType.IUnknown)] out object session);
    }

    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioSessionControl2
    {
        [PreserveSig] int GetState(out int etat);
        [PreserveSig] int NonUtilisee1();
        [PreserveSig] int NonUtilisee2();
        [PreserveSig] int NonUtilisee3();
        [PreserveSig] int NonUtilisee4();
        [PreserveSig] int NonUtilisee5();
        [PreserveSig] int NonUtilisee6();
        [PreserveSig] int NonUtilisee7();
        [PreserveSig] int NonUtilisee8();
        [PreserveSig] int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetProcessId(out uint pid);
    }
}
