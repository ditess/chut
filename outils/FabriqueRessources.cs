// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Range les polices dans un paquet que WPF sait lire depuis le programme (pack://application).
using System.IO; using System.Resources;
static class FabriqueRessources { static void Main(string[] a) { using (var w = new ResourceWriter(a[0])) for (int i = 1; i < a.Length; i++) w.AddResource("polices/" + Path.GetFileName(a[i]).ToLowerInvariant(), new MemoryStream(File.ReadAllBytes(a[i])), true); } }
