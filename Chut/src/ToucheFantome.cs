// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Runtime.InteropServices;

namespace Chut
{
    /// <summary>Une touche que Chut sait maintenir. F24 n'existe pas sur les claviers actuels ; F12 si.</summary>
    public class Touche
    {
        public static readonly Touche F24 = new Touche("F24", 0x87, 0x76);
        public static readonly Touche F12 = new Touche("F12", 0x7B, 0x58);
        static readonly Touche F23 = new Touche("F23", 0x86, 0x6E); // réservée aux essais, pour ne pas croiser le Chut installé

        public readonly string Nom;
        public readonly ushort Code, Scan;

        Touche(string nom, ushort code, ushort scan) { Nom = nom; Code = code; Scan = scan; }

        public static Touche Nommee(string nom)
        {
            foreach (var t in new[] { F12, F23 }) if (string.Equals(nom, t.Nom, StringComparison.OrdinalIgnoreCase)) return t;
            return F24;
        }
    }

    interface IClavier
    {
        bool EstEnfoncee(Touche t);
        void Envoyer(Touche t, bool enfoncer);
    }

    /// <summary>Maintient la touche que Discord prend pour son « Appuyer-pour-rendre-muet ».</summary>
    class ToucheFantome
    {
        readonly IClavier clavier;
        Touche touche;
        bool tenue, confirmee, doute;

        public ToucheFantome(IClavier clavier) { this.clavier = clavier; }

        /// <summary>
        /// Aligne la touche sur l'état voulu, et dit si Discord la reçoit vraiment. Appelée en boucle.
        /// Quand une fenêtre administrateur est devant (ou l'écran verrouillé), Windows refuse les envois
        /// sans le dire et cache l'état des touches : on ne croit que ce qu'on relit, et on réessaie.
        /// </summary>
        public bool Accorder(bool enfoncee, Touche voulue)
        {
            if (voulue != touche)
            {
                if (tenue || doute) clavier.Envoyer(touche, false);
                touche = voulue;
                confirmee = doute = false;
                // Restée enfoncée après un arrêt forcé de Chut : on la relâche au premier passage.
                tenue = clavier.EstEnfoncee(touche);
            }
            bool bas = clavier.EstEnfoncee(touche);
            if (enfoncee)
            {
                if (!bas)
                {
                    clavier.Envoyer(touche, true);
                    tenue = true;
                    bas = clavier.EstEnfoncee(touche);
                }
                else if (doute) tenue = true; // c'est la nôtre, jamais relâchée la dernière fois
                if (bas) confirmee = true;
                return confirmee;
            }
            // On ne relâche que ce qu'on a enfoncé : F12 peut être tenue par toi.
            if (tenue || (doute && bas))
            {
                clavier.Envoyer(touche, false);
                tenue = false;
                // Pas vue enfoncée avant, ou toujours enfoncée après : le relâchement n'est peut-être pas passé.
                doute = !bas || clavier.EstEnfoncee(touche);
            }
            confirmee = false;
            return false;
        }

        /// <summary>Dernier recours quand la boucle ne répond plus ou que le programme s'arrête sur une erreur.</summary>
        public void RelacherDUrgence()
        {
            if (touche != null && (tenue || doute)) clavier.Envoyer(touche, false);
        }
    }

    /// <summary>Le vrai clavier de Windows.</summary>
    class ClavierWindows : IClavier
    {
        const uint Clavier = 1, Relachement = 2;

        public bool EstEnfoncee(Touche t) { return (GetAsyncKeyState(t.Code) & 0x8000) != 0; }

        public void Envoyer(Touche t, bool enfoncer) { Envoyer(t.Code, t.Scan, enfoncer); }

        /// <summary>Un appui bref sur une touche ordinaire.</summary>
        public static void Frapper(ushort code, ushort scan)
        {
            Envoyer(code, scan, true);
            Envoyer(code, scan, false);
        }

        static void Envoyer(ushort code, ushort scan, bool enfoncer)
        {
            var e = new INPUT { type = Clavier };
            e.u.ki = new KEYBDINPUT { wVk = code, wScan = scan, dwFlags = enfoncer ? 0 : Relachement };
            SendInput(1, new[] { e }, Marshal.SizeOf(typeof(INPUT)));
        }

        [StructLayout(LayoutKind.Sequential)]
        struct INPUT { public uint type; public UNION u; }

        [StructLayout(LayoutKind.Explicit)]
        struct UNION
        {
            // La variante souris n'est là que pour donner la bonne taille à la structure.
            [FieldOffset(0)] public MOUSEINPUT mi;
            [FieldOffset(0)] public KEYBDINPUT ki;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }

        [StructLayout(LayoutKind.Sequential)]
        struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }

        [DllImport("user32.dll", SetLastError = true)]
        static extern uint SendInput(uint n, INPUT[] entrees, int taille);
        [DllImport("user32.dll")]
        static extern short GetAsyncKeyState(int touche);
    }
}
