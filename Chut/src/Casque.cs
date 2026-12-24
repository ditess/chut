// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace Chut
{
    /// <summary>
    /// Coupe le son de Discord dans le mélangeur de volume de Windows, le temps d'une dictée. Discord n'en sait rien :
    /// ni raccourci à régler, ni fenêtre à toucher. Windows retient ce réglage d'un lancement à l'autre : on note donc
    /// tout ce qu'on coupe, pour le rendre même après un arrêt forcé.
    /// </summary>
    class Casque
    {
        const int Rendu = 0, PeripheriqueActif = 1, ToutContexte = 23;
        const int PendantMs = 500, ReparationMs = 3000;

        readonly string[] discord;
        readonly AutoResetEvent signal = new AutoResetEvent(false);
        readonly Thread fil;
        readonly HashSet<string> aRendre; // les sessions coupées par nous, et pas encore rendues
        readonly HashSet<string> vues = new HashSet<string>(); // déjà traitées pendant cette dictée : si la personne remet le son, on n'insiste pas
        readonly HashSet<string> pasANous = new HashSet<string>(); // déjà coupées par la personne avant la dictée
        readonly Dictionary<string, bool> rendues = new Dictionary<string, bool>(); // au dernier passage : session -> tout a été rendu
        volatile bool voulu, arret;

        /// <param name="discord">Débuts de noms acceptés pour le programme Discord.</param>
        public Casque(IEnumerable<string> discord)
        {
            this.discord = new List<string>(discord).ToArray();
            aRendre = new HashSet<string>(Reglages.SonsARendre);
            fil = new Thread(Boucler) { IsBackground = true, Name = "Chut casque" };
        }

        public void Demarrer() { fil.Start(); }

        /// <summary>Vrai : Discord ne doit plus s'entendre.</summary>
        public bool Voulu
        {
            set { if (value == voulu) return; voulu = value; signal.Set(); }
        }

        public void Arreter()
        {
            voulu = false;
            arret = true;
            signal.Set();
            if (fil.IsAlive) fil.Join(2000);
        }

        void Boucler()
        {
            while (true)
            {
                bool couper = voulu;
                try
                {
                    if (couper || aRendre.Count > 0) Passer(couper);
                    if (!couper) { vues.Clear(); pasANous.Clear(); }
                }
                // Le casque est un confort : s'il casse, le micro continue de se couper. On réessaie au passage suivant.
                catch (Exception e) { Journal.Ecrire("son de Discord inaccessible : " + e.Message); }
                if (arret) return;
                signal.WaitOne(voulu ? PendantMs : aRendre.Count > 0 ? ReparationMs : Timeout.Infinite);
            }
        }

        void Passer(bool couper)
        {
            rendues.Clear();
            var enumerateur = (IMMDeviceEnumerator)new MMDeviceEnumerator();
            IMMDeviceCollection sorties = null;
            try
            {
                int n;
                Verifie(enumerateur.EnumAudioEndpoints(Rendu, PeripheriqueActif, out sorties));
                Verifie(sorties.GetCount(out n));
                for (int i = 0; i < n; i++)
                {
                    IMMDevice sortie;
                    if (sorties.Item(i, out sortie) != 0) continue;
                    try { PasserSortie(sortie, couper); } finally { Marshal.ReleaseComObject(sortie); }
                }
            }
            finally
            {
                if (sorties != null) Marshal.ReleaseComObject(sorties);
                Marshal.ReleaseComObject(enumerateur);
            }

            // Discord joue plusieurs sons à la fois, sous le même nom : on n'oublie ce nom qu'une fois tous rendus.
            bool change = false;
            foreach (var r in rendues) if (r.Value) change |= aRendre.Remove(r.Key);
            if (change) Reglages.SonsARendre = aRendre;
        }

        void PasserSortie(IMMDevice sortie, bool couper)
        {
            object o;
            var iid = typeof(IAudioSessionManager2).GUID;
            if (sortie.Activate(ref iid, ToutContexte, IntPtr.Zero, out o) != 0) return;
            IAudioSessionEnumerator sessions = null;
            try
            {
                int n;
                if (((IAudioSessionManager2)o).GetSessionEnumerator(out sessions) != 0 || sessions.GetCount(out n) != 0) return;
                for (int i = 0; i < n; i++)
                {
                    object session;
                    if (sessions.GetSession(i, out session) != 0) continue;
                    try { PasserSession((IAudioSessionControl2)session, couper); } finally { Marshal.ReleaseComObject(session); }
                }
            }
            finally
            {
                if (sessions != null) Marshal.ReleaseComObject(sessions);
                Marshal.ReleaseComObject(o);
            }
        }

        void PasserSession(IAudioSessionControl2 session, bool couper)
        {
            uint pid;
            string id, unique;
            bool muette;
            if (session.GetProcessId(out pid) < 0 || !EstDiscord(pid) || session.GetSessionIdentifier(out id) != 0 || session.GetSessionInstanceIdentifier(out unique) != 0) return;
            var volume = (ISimpleAudioVolume)session;
            var personne = Guid.Empty;
            if (volume.GetMute(out muette) != 0) return;
            if (couper)
            {
                if (!vues.Add(unique)) return;
                if (muette) { pasANous.Add(unique); return; }
                aRendre.Add(id);
                Reglages.SonsARendre = aRendre; // noté avant de couper : si tout s'arrête juste après, on saura la rendre
                volume.SetMute(true, ref personne);
            }
            else if (aRendre.Contains(id))
            {
                bool fait = !muette || pasANous.Contains(unique) || volume.SetMute(false, ref personne) == 0, avant;
                rendues[id] = fait && (!rendues.TryGetValue(id, out avant) || avant);
            }
        }

        bool EstDiscord(uint pid)
        {
            string nom = Path.GetFileNameWithoutExtension(SurveillantMicro.CheminDuProcessus(pid));
            foreach (var debut in discord) if (nom.StartsWith(debut, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        static void Verifie(int hr) { if (hr < 0) Marshal.ThrowExceptionForHR(hr); }
    }

    [ComImport, Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface ISimpleAudioVolume
    {
        [PreserveSig] int NonUtilisee1();
        [PreserveSig] int NonUtilisee2();
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool muet, ref Guid auteur);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool muet);
    }
}
