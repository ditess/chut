// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace Chut
{
    /// <summary>
    /// Pose Chut sur le PC, et l'enlève. Le même programme sert d'installateur : il se recopie à sa place.
    /// Toujours dans le profil de la personne, donc jamais de droits administrateur.
    /// </summary>
    static class Installation
    {
        public const string Site = "https://github.com/ditess/chut";
        const int EssaisMax = 15;

        static readonly string moi = Assembly.GetExecutingAssembly().Location;
        static readonly string dossier = Path.Combine(Variable("LOCALAPPDATA", Environment.SpecialFolder.LocalApplicationData), "Chut");
        static readonly string menus = Path.Combine(Variable("APPDATA", Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Start Menu\Programs");
        static readonly string raccourciMenu = Path.Combine(menus, "Chut.lnk"), raccourciDemarrage = Path.Combine(menus, @"Startup\Chut.lnk");
        static readonly string cleWindows = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Chut" + Programme.Essai;

        static string Exe { get { return Path.Combine(dossier, "Chut.exe"); } }

        /// <summary>Ce programme est le Chut installé, pas l'installateur téléchargé.</summary>
        static bool EnPlace { get { return string.Equals(moi, Exe, StringComparison.OrdinalIgnoreCase); } }

        // Les mêmes dossiers que les fichiers .cmd, et que les essais détournent.
        static string Variable(string nom, Environment.SpecialFolder dossier)
        {
            string v = Environment.GetEnvironmentVariable(nom);
            return string.IsNullOrEmpty(v) ? Environment.GetFolderPath(dossier) : v;
        }

        /// <summary>La version installée, ou null.</summary>
        public static Version Presente
        {
            get
            {
                if (!File.Exists(Exe)) return null;
                var v = FileVersionInfo.GetVersionInfo(Exe);
                return new Version(v.FileMajorPart, v.FileMinorPart, v.FileBuildPart);
            }
        }

        public static bool AuDemarrage { get { return File.Exists(raccourciDemarrage); } }

        /// <summary>Lancé pour installer (le fichier s'appelle Installer…) ou pour désinstaller, et non pour couper Discord.</summary>
        public static bool Demandee(string[] args)
        {
            return Array.IndexOf(args, "--desinstaller") >= 0 || (!EnPlace && Path.GetFileName(moi).StartsWith("Installer", StringComparison.OrdinalIgnoreCase));
        }

        public static void Executer(string[] args)
        {
            bool enlever = Array.IndexOf(args, "--desinstaller") >= 0;
            if (Array.IndexOf(args, "--silencieux") >= 0)
            {
                try
                {
                    if (enlever) { Desinstaller(); FinirDEffacer(); }
                    else { Installer(Presente == null || AuDemarrage); Lancer(""); }
                }
                catch (Exception e)
                {
                    Console.Error.WriteLine(e.Message);
                    Environment.ExitCode = 1;
                }
                return;
            }
            bool seul;
            using (var unique = new Mutex(true, @"Local\ChutInstallateur" + Programme.Essai, out seul))
            {
                if (!seul) return; // une fenêtre d'installation est déjà ouverte
                var fenetre = new FenetreInstallation(enlever);
                fenetre.Closed += delegate { fenetre.Dispatcher.InvokeShutdown(); };
                fenetre.Show();
                fenetre.Activate();
                System.Windows.Threading.Dispatcher.Run();
                if (fenetre.Parti) FinirDEffacer();
                GC.KeepAlive(unique);
            }
        }

        // ---- Installer ----

        /// <summary>Lève une exception au message lisible si ça rate. L'ancienne version reste alors en place.</summary>
        public static void Installer(bool auDemarrage)
        {
            Directory.CreateDirectory(dossier);
            string neuf = Exe + ".neuf";
            // Lu puis réécrit, pas copié : une copie garderait la marque « vient d'Internet », et Windows redemanderait à chaque démarrage.
            File.WriteAllBytes(neuf, File.ReadAllBytes(moi));
            try
            {
                Arreter();
                Remplacer(neuf);
            }
            catch { Effacer(neuf); throw; }
            Raccourci(raccourciMenu, "--reglages");
            if (auDemarrage) Raccourci(raccourciDemarrage, ""); else Effacer(raccourciDemarrage);
            Inscrire();
        }

        static void Remplacer(string neuf)
        {
            for (int essai = 1; ; essai++)
            {
                try
                {
                    if (File.Exists(Exe)) File.Delete(Exe);
                    File.Move(neuf, Exe);
                    return;
                }
                catch (Exception e)
                {
                    if (!(e is IOException || e is UnauthorizedAccessException)) throw;
                    if (essai == EssaisMax) throw new IOException("Un ancien Chut est encore ouvert. Fais un clic droit sur sa bulle près de l'horloge, Quitter, puis réessaie.");
                    Thread.Sleep(200);
                }
            }
        }

        static void Arreter()
        {
            if (!File.Exists(Exe)) return;
            using (var p = Process.Start(new ProcessStartInfo(Exe, "--quitter") { UseShellExecute = false, WorkingDirectory = dossier })) p.WaitForExit(8000);
        }

        public static void Lancer(string options)
        {
            using (Process.Start(new ProcessStartInfo(Exe, options) { UseShellExecute = false, WorkingDirectory = dossier })) { }
        }

        /// <summary>Fait apparaître Chut dans les applications installées de Windows, avec sa vraie version même après une mise à jour.</summary>
        public static void Inscrire()
        {
            string version = MiseAJour.Actuelle.ToString(), retirer = "\"" + Exe + "\" --desinstaller";
            using (var cle = Registry.CurrentUser.CreateSubKey(cleWindows))
            {
                if (cle.GetValue("DisplayVersion") as string == version && cle.GetValue("UninstallString") as string == retirer) return;
                cle.SetValue("DisplayName", "Chut");
                cle.SetValue("DisplayVersion", version);
                cle.SetValue("Publisher", "ditess");
                cle.SetValue("DisplayIcon", Exe);
                cle.SetValue("InstallLocation", dossier);
                cle.SetValue("UninstallString", retirer);
                cle.SetValue("QuietUninstallString", retirer + " --silencieux");
                cle.SetValue("URLInfoAbout", Site);
                cle.SetValue("EstimatedSize", (int)(new FileInfo(moi).Length / 1024));
                cle.SetValue("NoModify", 1);
                cle.SetValue("NoRepair", 1);
            }
        }

        /// <summary>Au lancement du Chut installé, quelle que soit la façon dont il est arrivé là.</summary>
        public static void InscrireSiEnPlace()
        {
            if (!EnPlace) return;
            try { Inscrire(); }
            catch (Exception e) { if (!(e is IOException || e is UnauthorizedAccessException || e is SecurityException)) throw; }
        }

        // ---- Désinstaller ----

        /// <summary>Enlève tout, sauf le programme lui-même s'il est en train de tourner : voir <see cref="FinirDEffacer"/>.</summary>
        public static void Desinstaller()
        {
            Arreter();
            Effacer(raccourciDemarrage);
            Effacer(raccourciMenu);
            Registry.CurrentUser.DeleteSubKeyTree(@"Software\Chut" + Programme.Essai, false);
            Registry.CurrentUser.DeleteSubKeyTree(cleWindows, false);
            // Seulement nos fichiers, jamais un dossier entier choisi par un autre.
            Effacer(Path.Combine(dossier, "journal.txt"));
            string maj = Path.Combine(dossier, "maj");
            if (Directory.Exists(maj)) Directory.Delete(maj, true);
            if (EnPlace) return;
            Effacer(Exe);
            if (Directory.Exists(dossier) && Directory.GetFileSystemEntries(dossier).Length == 0) Directory.Delete(dossier);
        }

        /// <summary>Un programme ne peut pas s'effacer lui-même : Windows s'en charge deux secondes après sa fermeture.</summary>
        static void FinirDEffacer()
        {
            if (!EnPlace) return;
            string sys = Environment.SystemDirectory;
            string ordre = "\"" + Path.Combine(sys, "ping.exe") + "\" -n 3 127.0.0.1 >nul & del \"" + Exe + "\" & rmdir \"" + dossier + "\"";
            using (Process.Start(new ProcessStartInfo(Path.Combine(sys, "cmd.exe"), "/d /c \"" + ordre + "\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = sys })) { }
        }

        static void Effacer(string fichier) { if (File.Exists(fichier)) File.Delete(fichier); }

        // ---- Les raccourcis de Windows ----

        static void Raccourci(string fichier, string options)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(fichier));
            var lien = (IShellLink)new ShellLink();
            try
            {
                lien.SetPath(Exe);
                lien.SetArguments(options);
                lien.SetWorkingDirectory(dossier);
                lien.SetDescription("Coupe ton micro Discord pendant que tu dictes");
                ((System.Runtime.InteropServices.ComTypes.IPersistFile)lien).Save(fichier, true);
            }
            finally { Marshal.ReleaseComObject(lien); }
        }

        [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
        class ShellLink { }

        // L'ordre des fonctions est celui de Windows : ne pas en retirer.
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLink
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder fichier, int max, IntPtr infos, int options);
            void GetIDList(out IntPtr liste);
            void SetIDList(IntPtr liste);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder texte, int max);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string texte);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder dossier, int max);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string dossier);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder options, int max);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string options);
            void GetHotkey(out short touche);
            void SetHotkey(short touche);
            void GetShowCmd(out int mode);
            void SetShowCmd(int mode);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder icone, int max, out int numero);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string icone, int numero);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string chemin, int reserve);
            void Resolve(IntPtr fenetre, int options);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string fichier);
        }
    }
}
