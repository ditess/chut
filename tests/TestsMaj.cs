// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// La signature des mises à jour : une seule lettre changée, et Chut refuse. Usage : TestsMaj.exe <version.txt signé> <Chut-x.zip> <cle-publique.xml> <dossier d'essai>
using System; using System.IO; using System.IO.Compression; using System.Security.Cryptography; using System.Text;
namespace Chut { static class TestsMaj {
  static int echecs, total; static void Verifie(string nom, bool ok) { total++; if (!ok) echecs++; Console.WriteLine((ok ? "  ok     " : "  ECHEC  ") + nom); }
  static bool Refuse(Action a) { try { a(); return false; } catch (Exception) { return true; } }
  static int Main(string[] a) { Console.OutputEncoding = new UTF8Encoding(false);
    byte[] annonce = File.ReadAllBytes(a[0]), zip = File.ReadAllBytes(a[1]); string cle = File.ReadAllText(a[2]), texte = Encoding.UTF8.GetString(annonce);
    var lue = Annonce.Lire(annonce, cle); Verifie("annonce signée : acceptée, version " + lue.Version, lue.Version >= new Version(4, 1, 0)); lue.Verifier(zip); Verifie("archive conforme : acceptée", true);
    Verifie("fins de ligne Windows : acceptée quand même", !Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes(texte.Replace("\n", "\r\n")), cle)));
    Verifie("numéro de version trafiqué : refusé", Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes(texte.Replace("version=", "version=9")), cle)));
    Verifie("empreinte trafiquée : refusée", Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes(texte.Replace("sha256=", "sha256=0")), cle)));
    Verifie("ligne ajoutée au début : refusée", Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes("version=9.9.9\n" + texte), cle)));
    var apres = Encoding.UTF8.GetBytes(texte.TrimEnd('\n') + "\nversion=9.9.9\n"); Verifie("ligne ajoutée après la signature : refusée ou ignorée", Refuse(() => { if (Annonce.Lire(apres, cle).Version == new Version(9, 9, 9)) return; throw new Exception(); }));
    Verifie("sans signature : refusée", Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes(texte.Substring(0, texte.LastIndexOf("signature="))), cle)));
    using (var autre = new RSACryptoServiceProvider(2048) { PersistKeyInCsp = false }) { string corps = texte.Substring(0, texte.LastIndexOf("signature=")); var faux = corps + "signature=" + Convert.ToBase64String(autre.SignData(Encoding.UTF8.GetBytes(corps), "SHA256")) + "\n"; Verifie("signée par quelqu'un d'autre : refusée", Refuse(() => Annonce.Lire(Encoding.UTF8.GetBytes(faux), cle))); }
    var abime = (byte[])zip.Clone(); abime[abime.Length / 2] ^= 1; Verifie("un seul bit changé dans l'archive : refusée", Refuse(() => lue.Verifier(abime)));
    if (Directory.Exists(a[3])) Directory.Delete(a[3], true); MiseAJour.Deplier(zip, a[3]); Verifie("archive dépliée : installateur et sources présents", File.Exists(Path.Combine(a[3], @"Chut\Installer.cmd")) && File.Exists(Path.Combine(a[3], @"Chut\src\Programme.cs")));
    foreach (var piege in new[] { "../dehors.txt", @"..\dehors.txt", "C:/Windows/Temp/dehors.txt" }) { var m = new MemoryStream(); using (var z = new ZipArchive(m, ZipArchiveMode.Create, true)) using (var f = new StreamWriter(z.CreateEntry(piege).Open())) f.Write("x"); Verifie("archive qui veut écrire dehors (" + piege + ") : refusée", Refuse(() => MiseAJour.Deplier(m.ToArray(), a[3]))); }
    // Le lien Discord voyage dans l'annonce signée : il se change sans nouvelle version. Tout autre lien est ignoré, sans bloquer la mise à jour.
    Verifie("lien Discord de la version : lu", lue.Discord != null && lue.Discord.StartsWith("https://discord.gg/", StringComparison.Ordinal));
    using (var mienne = new RSACryptoServiceProvider(2048) { PersistKeyInCsp = false }) {
      Func<string, Annonce> avec = delegate(string lien) { string corps = "version=4.4.1\nsha256=00\n" + (lien == null ? "" : "discord=" + lien + "\n") + "note=x\n"; return Annonce.Lire(Encoding.UTF8.GetBytes(corps + "signature=" + Convert.ToBase64String(mienne.SignData(Encoding.UTF8.GetBytes(corps), "SHA256")) + "\n"), mienne.ToXmlString(false)); };
      Verifie("annonce sans lien, comme avant la 4.4.1 : acceptée", avec(null).Discord == null && avec(null).Version == new Version(4, 4, 1));
      Verifie("nouveau lien : pris", avec("https://discord.gg/abc-DEF9").Discord == "https://discord.gg/abc-DEF9");
      foreach (var mauvais in new[] { "", "http://discord.gg/abc", "https://discord.gg/", "https://discord.gg.exemple.com/abc", "https://exemple.com/discord.gg/abc", "https://discord.gg/abc?x=1", "https://discord.gg/abc def", "ms-settings:appsfeatures", @"C:\Windows\System32\calc.exe" }) Verifie("faux lien « " + mauvais + " » : ignoré", avec(mauvais).Discord == null && avec(mauvais).Notes.Count == 1);
    }
    // Avec CHUT_ESSAI et CHUT_MAJ : la recherche complète, sur un serveur de ce PC qui annonce la même version.
    if (Programme.Essai != "") { var maj = new MiseAJour(delegate { return false; }); Verifie("avant la recherche : pas de lien reçu", maj.Invitation == null); maj.Demarrer(); for (int i = 0; i < 100 && maj.Etape != EtapeMaj.AJour; i++) System.Threading.Thread.Sleep(100); Verifie("recherche faite : à jour, lien reçu", maj.Etape == EtapeMaj.AJour && maj.Invitation == lue.Discord); maj.Arreter(); }
    Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
