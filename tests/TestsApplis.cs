// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Linq;
using Chut;

static class TestsApplis
{
    const long Plafond = 300000;
    static int echecs = 0, total = 0;
    static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }

    static readonly Dictionary<string, bool> choix = new Dictionary<string, bool>();
    static readonly HashSet<string> fichiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    static Applis Neuf() { choix.Clear(); fichiers.Clear(); var a = new Applis(c => choix.ContainsKey(c) ? choix[c] : (bool?)null, fichiers.Contains, Plafond); a.Dictee(new Source[0], 0); return a; }
    static Source[] S(params string[] chemins) { return chemins.Select(c => new Source { Chemin = c }).ToArray(); }

    const string Claude = @"C:\Program Files\WindowsApps\Claude_19.39161.7.0_x64__pzs8sxrjxfjjc\app\claude.exe", Chrome = @"C:\Program Files\Google\Chrome\Application\chrome.exe",
        Wispr = @"C:\Users\x\AppData\Local\WisprFlow\Wispr Flow.exe", Windows = @"C:\Windows\SystemApps\MicrosoftWindows.Client.CBS_cw5n1h2txyewy\TextInputHost.exe", Mystere = @"D:\Outils\Mystere.exe";

    static int Main()
    {
        Console.OutputEncoding = new System.Text.UTF8Encoding(false);
        var a = Neuf();
        foreach (var c in new[] { Claude, Chrome, Wispr, Windows, Mystere, @"C:\Users\x\AppData\Local\Programs\cursor\Cursor.exe", @"C:\Program Files\WindowsApps\OpenAI.ChatGPT_1.0_x64\app\ChatGPT.exe", @"C:\Program Files\WindowsApps\WhatsApp_2\WhatsApp.exe" })
            Verifie("coupe Discord : " + Applis.Cle(c), a.Dictee(S(c), 1000) == c);

        // Les vrais jeux et enregistreurs trouvés sur le PC qui a servi à écrire Chut.
        foreach (var c in new[] { @"C:\Riot Games\VALORANT\live\ShooterGame\Binaries\Win64\VALORANT-Win64-Shipping.exe", @"D:\SteamLibrary\steamapps\common\Counter-Strike Global Offensive\game\bin\win64\cs2.exe",
            @"C:\Program Files (x86)\Overwatch\_retail_\Overwatch.exe", @"C:\Program Files (x86)\Call of Duty\_beta_\cod26-cod.exe", @"C:\Users\x\AppData\Local\Ubisoft\r6s\RainbowSix.exe", @"D:\Jeux\PioneerGame\Binaries\Win64\PioneerGame.exe",
            @"C:\XboxGames\Rematch\Content\Runtime-WinGDK-Shipping.exe", @"C:\Users\x\AppData\Local\Roblox\Versions\version-1\RobloxPlayerBeta.exe", @"C:\Riot Games\Riot Client\RiotClientServices.exe", @"C:\Program Files (x86)\Steam\steam.exe",
            @"C:\Program Files\Streamlabs\app.asar.unpacked\node_modules\obs-studio-node\obs64.exe", @"C:\Users\x\AppData\Local\StreamingVideoProvider\ScreenRec_app\screenrec.exe", @"C:\Users\x\AppData\Local\Medal\app-4\Medal.exe",
            @"C:\Program Files\NVIDIA Corporation\NVIDIA App\NVIDIA Overlay.exe", @"C:\Program Files\LGHUB\lghub_agent.exe", @"C:\Users\x\AppData\Roaming\Zoom\bin\Zoom.exe", @"C:\Program Files\WindowsApps\MSTeams_24\ms-teams.exe",
            @"C:\Program Files\TeamSpeak 3 Client\ts3client_win64.exe", @"C:\Windows\ImmersiveControlPanel\SystemSettings.exe", @"C:\Windows\System32\svchost.exe", @"C:\Users\x\AppData\Local\Bloxstrap\Versions\version-1\RobloxPlayerBeta.exe", @"C:\Program Files\WindowsApps\ROBLOX\Windows10Universal.exe",
            @"C:\Program Files (x86)\Overwolf\OverwolfBrowser.exe", @"C:\Program Files\AMD\CNext\CNext\AMDRSServ.exe", @"C:\Program Files\Elgato\WaveLink\WaveLink.exe", "" })
            Verifie("ignoré : " + (c == "" ? "programme illisible" : Applis.Cle(c)), a.Dictee(S(c), 1000) == null && !a.ASuivre(c));

        a = Neuf(); fichiers.Add(@"D:\Jeux\Petit\UnityPlayer.dll"); Verifie("jeu Unity inconnu : ignoré", a.Dictee(S(@"D:\Jeux\Petit\Petit.exe"), 1000) == null);
        a = Neuf(); fichiers.Add(@"D:\Jeux\Autre\steam_api64.dll"); Verifie("jeu Steam hors de Steam : ignoré", a.Dictee(S(@"D:\Jeux\Autre\Autre.exe"), 1000) == null);
        a = Neuf(); Verifie("appli inconnue en plein écran : prise pour un jeu", a.Dictee(new[] { new Source { Chemin = Mystere, PleinEcran = true } }, 1000) == null);
        a = Neuf(); Verifie("navigateur en plein écran : coupe quand même", a.Dictee(new[] { new Source { Chemin = Chrome, PleinEcran = true } }, 1000) == Chrome);
        a = Neuf(); a.Dictee(new[] { new Source { Chemin = Mystere, PleinEcran = true } }, 1000); Verifie("alt-tab hors du jeu : toujours ignoré", a.Dictee(S(Mystere), 2000) == null);

        a = Neuf(); Verifie("jeu et dictée en même temps : la dictée coupe", a.Dictee(S(@"C:\Riot Games\VALORANT\VALORANT.exe", Claude), 1000) == Claude);

        a = Neuf(); a.Dictee(S(Mystere), 1000);
        Verifie("appli inconnue juste sous le plafond : coupé", a.Dictee(S(Mystere), 1000 + Plafond - 1) == Mystere && a.NouvellesEcartees.Count == 0);
        Verifie("appli inconnue au plafond : rouvert, et signalé", a.Dictee(S(Mystere), 1000 + Plafond) == null && a.NouvellesEcartees.Count == 1 && a.RaisonEcart(Mystere) == Applis.EnContinu);
        Verifie("signalé une seule fois", a.Dictee(S(Mystere), 1050 + Plafond) == null && a.NouvellesEcartees.Count == 0 && !a.ASuivre(Mystere));
        a.Dictee(S(), 2000 + Plafond); Verifie("jeu inconnu qui rouvre le micro à la partie suivante : reste ignoré", a.Dictee(S(Mystere), 3000 + Plafond) == null);
        a.Oublier(Applis.Cle(Mystere)); Verifie("remise sur Automatique dans le menu : une nouvelle chance", a.Dictee(S(Mystere), 4000 + Plafond) == Mystere);

        a = Neuf(); a.Dictee(S(Chrome), 1000); Verifie("appel de plus de 5 min dans Chrome : rouvert", a.Dictee(S(Chrome), 1000 + Plafond) == null);
        a.Dictee(S(), 2000 + Plafond); Verifie("Chrome a rendu le micro : la dictée suivante coupe", a.Dictee(S(Chrome), 3000 + Plafond) == Chrome);
        a = Neuf(); Verifie("chaque écart a une raison : plein écran", a.Dictee(new[] { new Source { Chemin = Mystere, PleinEcran = true } }, 1000) == null && a.RaisonEcart(Mystere) == Applis.EnPleinEcran && a.NouvellesEcartees.Count == 1);

        string tresLong = @"C:\" + new string('a', 200) + @"\" + new string('b', 200) + @"\Outil.exe";
        a = Neuf(); Verifie("chemin de plus de 260 caractères : pas de panne", a.Dictee(S(tresLong), 1000) == tresLong);

        a = Neuf(); a.Dictee(S(Claude), 1000); Verifie("Claude : pas de plafond", a.Dictee(S(Claude), 1000 + 10 * Plafond) == Claude);

        a = new Applis(c => null, c => false, Plafond);
        Verifie("micro déjà tenu au lancement de Chut par une inconnue : ignoré", a.Dictee(S(Mystere), 0) == null);
        a = new Applis(c => null, c => false, Plafond); Verifie("mais Claude au lancement : coupé", a.Dictee(S(Claude), 0) == Claude);

        a = new Applis(c => null, c => false, Plafond); Verifie("et une dictée dans Chrome en cours au lancement : coupé aussi", a.Dictee(S(Chrome), 0) == Chrome);

        a = Neuf(); choix["chrome"] = false; Verifie("décochée dans le menu : ignorée", a.Dictee(S(Chrome), 1000) == null);
        a = Neuf(); choix["obs64"] = true; Verifie("cochée dans le menu : coupe, même un enregistreur, sans plafond", a.Dictee(S(@"C:\OBS\obs64.exe"), 1000) != null && a.Dictee(S(@"C:\OBS\obs64.exe"), 9 * Plafond) != null);
        a = Neuf(); a.Dictee(S(Mystere), 1000); a.Dictee(S(Mystere), 1000 + Plafond); choix["mystere"] = true; Verifie("écartée puis cochée : coupe de nouveau", a.Dictee(S(Mystere), 1100 + Plafond) == Mystere);

        Console.WriteLine(echecs == 0 ? total + " tests, tout passe" : echecs + " échec(s) sur " + total);
        return echecs == 0 ? 0 : 1;
    }
}
