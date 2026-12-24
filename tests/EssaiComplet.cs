// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Essai de bout en bout. Un faux Claude ouvre vraiment le micro, et on note quand la touche est
// enfoncée puis relâchée en lisant le clavier comme Discord : Raw Input, en arrière-plan.
// Usage : EssaiComplet.exe <Chut.exe> <FauxClaude.exe> <FauxDiscord.exe> <F12|F24> <complet|endurance|partout>
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

class Oreille : NativeWindow
{
    [StructLayout(LayoutKind.Sequential)] struct RID { public ushort page, usage; public int options; public IntPtr h; }
    [DllImport("user32.dll", SetLastError = true)] static extern bool RegisterRawInputDevices(RID[] d, int n, int taille);
    [DllImport("user32.dll")] static extern int GetRawInputData(IntPtr h, int cmd, byte[] d, ref int taille, int entete);
    public readonly List<KeyValuePair<long, bool>> Evenements = new List<KeyValuePair<long, bool>>();
    readonly Stopwatch horloge; readonly int code;
    public Oreille(Stopwatch horloge, int code)
    {
        this.horloge = horloge; this.code = code;
        CreateHandle(new CreateParams());
        if (!RegisterRawInputDevices(new[] { new RID { page = 1, usage = 6, options = 0x100, h = Handle } }, 1, Marshal.SizeOf(typeof(RID)))) throw new Exception("Raw Input refusé");
    }
    protected override void WndProc(ref Message m)
    {
        if (m.Msg == 0xFF)
        {
            int entete = 8 + 2 * IntPtr.Size, taille = 256;
            var d = new byte[256];
            if (GetRawInputData(m.LParam, 0x10000003, d, ref taille, entete) > 0 && BitConverter.ToUInt16(d, entete + 6) == code)
                Evenements.Add(new KeyValuePair<long, bool>(horloge.ElapsedMilliseconds, (BitConverter.ToUInt16(d, entete + 2) & 1) == 0));
        }
        base.WndProc(ref m);
    }
}

static class EssaiComplet
{
    static readonly Stopwatch horloge = Stopwatch.StartNew();
    static Oreille oreille;
    static List<KeyValuePair<long, bool>> ev;
    static string chutExe, claudeExe, discordExe, touche, options;
    static int echecs;
    static int Code { get { return touche == "F12" ? 0x7B : touche == "F23" ? 0x86 : 0x87; } }
    static readonly List<long> debuts = new List<long>();
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, int options, IntPtr extra);

    static void Attendre(int ms) { long fin = horloge.ElapsedMilliseconds + ms; while (horloge.ElapsedMilliseconds < fin) { Application.DoEvents(); Thread.Sleep(1); } }
    static Process Lancer(string exe, string args) { return Process.Start(new ProcessStartInfo(exe, args) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true }); }
    static void Arreter(Process p) { if (!p.HasExited) p.Kill(); p.WaitForExit(); }
    static void Verifie(string nom, bool ok, string detail) { if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom + (detail == "" ? "" : "  [" + detail + "]")); }
    static string Trace(long t0) { var s = ""; foreach (var e in ev) s += (e.Value ? "bas " : "haut ") + (e.Key - t0) + ", "; return s == "" ? "rien" : s.TrimEnd(' ', ','); }
    static string Nom(string exe) { return System.IO.Path.GetFileNameWithoutExtension(exe); }

    /// Lance un faux programme et attend qu'il tienne vraiment le micro. Rend l'instant exact du début.
    static Process Micro(string exe, string secondes, out long debut)
    {
        var p = Lancer(exe, secondes);
        string ligne = p.StandardOutput.ReadLine();
        long ecoule = (DateTime.Now.Ticks - long.Parse(ligne.Substring(6))) / TimeSpan.TicksPerMillisecond;
        debut = horloge.ElapsedMilliseconds - ecoule;
        ThreadPool.QueueUserWorkItem(delegate
        {
            string l; // vide la sortie, et note les débuts de dictée suivants
            while ((l = p.StandardOutput.ReadLine()) != null)
                if (l.StartsWith("DEBUT ")) debuts.Add(horloge.ElapsedMilliseconds - (DateTime.Now.Ticks - long.Parse(l.Substring(6))) / TimeSpan.TicksPerMillisecond);
        });
        return p;
    }
    static void Finir(Process p) { while (!p.HasExited) Attendre(5); }
    static bool UnePaire { get { return ev.Count == 2 && ev[0].Value && !ev[1].Value; } }

    [STAThread]
    static int Main(string[] a)
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        chutExe = a[0]; claudeExe = a[1]; discordExe = a[2]; touche = a[3];
        Environment.SetEnvironmentVariable("CHUT_ESSAI", "Essai" + a[4]);
        options = "--touche " + touche + " --ecouter " + Nom(claudeExe) + " --discord " + Nom(discordExe);
        if (a[4] == "partout") options = "--touche " + touche + " --plafond 2500 --ecouter FauxDicteur,FauxJeu,obs64,superwhisper --discord " + Nom(discordExe);
        options += " " + Environment.GetEnvironmentVariable("CHUT_OPTIONS"); // la version du Store ouvre sa fenêtre sans --demarrage
        oreille = new Oreille(horloge, Code);
        ev = oreille.Evenements;
        var chut = Lancer(chutExe, options);
        Attendre(1500);
        try { if (a[4] == "complet") Complet(chut); else if (a[4] == "partout") Partout(); else Endurance(chut); }
        finally { if (!chut.HasExited) { Lancer(chutExe, "--quitter").WaitForExit(6000); Arreter(chut); } }
        Console.WriteLine(a[4] + " " + touche + " : " + (echecs == 0 ? "réussi" : echecs + " échec(s)"));
        return echecs == 0 ? 0 : 1;
    }

    static void Complet(Process chut)
    {
        long t0, fin; Process claude, discord;
        byte code = (byte)Code, scan = (byte)(touche == "F12" ? 0x58 : touche == "F23" ? 0x6E : 0x76);
        Verifie("au repos : rien", ev.Count == 0, "");

        keybd_event(code, scan, 0, IntPtr.Zero); Attendre(400); keybd_event(code, scan, 2, IntPtr.Zero); Attendre(200);
        Verifie("touche tenue par la personne : Chut n'y touche pas", UnePaire && ev[1].Key - ev[0].Key > 350, "");

        ev.Clear(); claude = Micro(claudeExe, "1", out t0); Finir(claude); Attendre(500);
        Verifie("dictée hors vocal : aucune touche envoyée", ev.Count == 0, Trace(t0));

        ev.Clear(); claude = Micro(claudeExe, "2.5", out t0); Attendre(700); long rejoint; discord = Micro(discordExe, "60", out rejoint);
        Finir(claude); Attendre(500);
        Verifie("vocal rejoint en pleine dictée : coupé", UnePaire && ev[0].Key >= rejoint - 5, "coupé " + (ev.Count > 0 ? ev[0].Key - rejoint : -1) + " ms après");

        ev.Clear(); claude = Micro(claudeExe, "1.5", out t0); Finir(claude); fin = horloge.ElapsedMilliseconds; Attendre(600);
        Verifie("dictée en vocal : coupé, puis rouvert après la fin", UnePaire && ev[1].Key >= fin - 60, "coupé en " + (ev.Count > 0 ? ev[0].Key - t0 : -1) + " ms, rouvert " + (ev.Count > 1 ? ev[1].Key - fin : -1) + " ms après");

        ev.Clear(); keybd_event(code, scan, 0, IntPtr.Zero); Attendre(400); keybd_event(code, scan, 2, IntPtr.Zero); Attendre(200);
        Verifie("touche tenue par la personne après une dictée : Chut n'y touche pas", UnePaire && ev[1].Key - ev[0].Key > 350, "");

        ev.Clear(); debuts.Clear(); claude = Micro(claudeExe, "0.6 1.5", out t0); Finir(claude); Attendre(500);
        Verifie("deux dictées depuis le même Claude : coupé les deux fois", ev.Count == 4 && debuts.Count == 1, "2e coupure en " + (ev.Count > 2 && debuts.Count > 0 ? ev[2].Key - debuts[0] : -1) + " ms");

        ev.Clear(); claude = Micro(claudeExe, "10", out t0); Attendre(500); Arreter(claude); Attendre(700);
        Verifie("Claude plante en pleine dictée : rouvert", UnePaire, Trace(t0));

        ev.Clear(); claude = Micro(claudeExe, "2", out t0); Attendre(400); Arreter(discord); Finir(claude); Attendre(500);
        Verifie("Discord se ferme en pleine dictée : la touche est relâchée à la fin", UnePaire, Trace(t0));

        discord = Micro(discordExe, "30", out t0); Attendre(300);
        ev.Clear(); claude = Micro(claudeExe, "3", out t0); Attendre(500);
        Lancer(chutExe, "--quitter").WaitForExit(); Attendre(150);
        Verifie("on quitte Chut en pleine dictée : rouvert", UnePaire, Trace(t0));
        Verifie("Chut est bien fermé", chut.WaitForExit(2000), "");
        Arreter(claude);

        // Arrêt forcé en pleine dictée : la touche reste enfoncée, le lancement suivant doit la relâcher.
        chut = Lancer(chutExe, options); Attendre(1200);
        claude = Micro(claudeExe, "10", out t0); Attendre(400); chut.Kill(); chut.WaitForExit(); Arreter(claude); Attendre(100);
        ev.Clear(); chut = Lancer(chutExe, options); Attendre(1200);
        Verifie("Chut tué de force : la touche coincée est relâchée au lancement suivant", ev.Count == 1 && !ev[0].Value, Trace(horloge.ElapsedMilliseconds));
        Lancer(chutExe, "--quitter").WaitForExit(); chut.WaitForExit(2000);
        Arreter(discord);
    }

    /// Plusieurs applis : dictée inconnue, jeu dans un dossier Steam, enregistreur, micro tenu trop longtemps.
    static void Partout()
    {
        long t0; string dossier = System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(claudeExe));
        Func<string, string> copie = delegate(string relatif) { string c = System.IO.Path.Combine(dossier, relatif); System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(c)); System.IO.File.Copy(claudeExe, c, true); return c; };
        string dicteur = copie("FauxDicteur.exe"), jeu = copie(@"steamapps\common\FauxJeu\FauxJeu.exe"), obs = copie("obs64.exe");
        var discord = Micro(discordExe, "60", out t0); Attendre(300);

        ev.Clear(); var p = Micro(dicteur, "1", out t0); Finir(p); Attendre(500);
        Verifie("appli de dictée quelconque : coupé puis rouvert", UnePaire, Trace(t0));

        ev.Clear(); p = Micro(jeu, "1.2", out t0); Finir(p); p = Micro(obs, "1.2", out t0); Finir(p); Attendre(400);
        Verifie("jeu Steam puis OBS : Discord reste ouvert", ev.Count == 0, Trace(t0));

        ev.Clear(); var partie = Micro(jeu, "20", out t0); Attendre(500); p = Micro(dicteur, "1", out t0); Finir(p); Attendre(500);
        Verifie("dictée pendant une partie : coupé puis rouvert", UnePaire, Trace(t0)); Arreter(partie);

        ev.Clear(); p = Micro(dicteur, "3.5", out t0); Finir(p); Attendre(300);
        Verifie("inconnue qui garde le micro : rouvert au plafond, sans recouper", UnePaire && ev[1].Key - t0 > 2400 && ev[1].Key - t0 < 3100, Trace(t0));
        ev.Clear(); p = Micro(dicteur, "0.8", out t0); Finir(p); Attendre(400);
        Verifie("cette inconnue reste ignorée ensuite", ev.Count == 0, Trace(t0));

        // Une appli de dictée connue dépasse le plafond hors vocal, puis on rejoint Discord.
        string connue = copie("superwhisper.exe"), journal = System.IO.Path.Combine(dossier, "journal.txt");
        Arreter(discord); Attendre(1200); ev.Clear(); p = Micro(connue, "5.5", out t0); Attendre(3200); discord = Micro(discordExe, "60", out t0); Attendre(1300);
        Verifie("entrée en vocal alors qu'une appli garde le micro : averti, pas coupé", ev.Count == 0 && System.IO.File.ReadAllText(journal).Contains("entrée en vocal, mais superwhisper garde le micro"), Trace(t0));
        Finir(p); Attendre(300); ev.Clear(); p = Micro(connue, "0.8", out t0); Finir(p); Attendre(400);
        Verifie("elle rend le micro puis redicte : coupé de nouveau", UnePaire, Trace(t0));
        Arreter(discord);
    }

    static void Endurance(Process chut)
    {
        long t0; var discord = Micro(discordExe, "120", out t0); Attendre(300); ev.Clear();
        chut.Refresh(); int h0 = 0; long m0 = 0; var retards = new List<long>();
        for (int i = 0; i < 40; i++)
        {
            int avant = ev.Count;
            var claude = Micro(claudeExe, "0.1", out t0); Finir(claude); Attendre(340);
            if (ev.Count > avant) retards.Add(ev[avant].Key - t0);
            if (ev.Count != avant + 2) { var l = ""; for (int k = avant; k < ev.Count; k++) l += (ev[k].Value ? "bas " : "haut ") + (ev[k].Key - t0) + ", "; Console.WriteLine("  dictée " + (i + 1) + " anormale à " + DateTime.Now.ToString("HH:mm:ss.fff") + " : " + l); }
            if (i == 9) { chut.Refresh(); h0 = chut.HandleCount; m0 = chut.PrivateMemorySize64; }
        }
        Attendre(400); chut.Refresh(); retards.Sort();
        Verifie("40 dictées d'affilée : 40 coupures, 40 réouvertures", ev.Count == 80 && !ev[79].Value, ev.Count + " événements");
        Verifie("pas de fuite", chut.HandleCount - h0 < 40 && chut.PrivateMemorySize64 - m0 < 6 * 1024 * 1024, "handles " + h0 + " -> " + chut.HandleCount + ", mémoire " + m0 / 1048576 + " -> " + chut.PrivateMemorySize64 / 1048576 + " Mo");
        if (retards.Count > 0) Console.WriteLine("  coupure : médiane " + retards[retards.Count / 2] + " ms, pire " + retards[retards.Count - 1] + " ms");
        Arreter(discord);
    }
}
