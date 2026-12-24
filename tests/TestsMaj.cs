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
    Console.WriteLine(total + " tests, " + (echecs == 0 ? "tout passe" : echecs + " en échec")); return echecs; } } }
