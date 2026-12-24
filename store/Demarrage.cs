// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Lancé par Windows à l'ouverture de session. Une tâche de démarrage du Store ne peut pas passer d'option :
// ce petit programme le fait, pour que Chut démarre sans ouvrir sa fenêtre.
using System.Diagnostics;
using System.IO;
using System.Reflection;

[assembly: AssemblyTitle("Chut, au démarrage")]
[assembly: AssemblyProduct("Chut")]
[assembly: AssemblyCompany("ditess")]
[assembly: AssemblyCopyright("© 2026 ditess. Tous droits réservés.")]

static class Demarrage
{
    static void Main()
    {
        string dossier = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        using (Process.Start(new ProcessStartInfo(Path.Combine(dossier, "Chut.exe"), "--demarrage") { UseShellExecute = false, WorkingDirectory = dossier })) { }
    }
}
