// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Fabrique chut.ico à partir du dessin vectoriel du programme.
using System.Collections.Generic; using System.Drawing; using System.Drawing.Imaging; using System.IO;
namespace Chut { static class FabriqueIcone {
  static void Main(string[] a) {
    int[] tailles = { 16, 20, 24, 32, 40, 48, 64, 256 }; var images = new List<byte[]>();
    foreach (int t in tailles) using (var b = Dessin.Logo(t)) images.Add(t == 256 ? Png(b) : Bmp(b));
    using (var w = new BinaryWriter(File.Create(a[0]))) {
      w.Write((short)0); w.Write((short)1); w.Write((short)tailles.Length); int decalage = 6 + 16 * tailles.Length;
      for (int i = 0; i < tailles.Length; i++) { byte t = (byte)(tailles[i] == 256 ? 0 : tailles[i]); w.Write(t); w.Write(t); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(images[i].Length); w.Write(decalage); decalage += images[i].Length; }
      foreach (var i in images) w.Write(i); } }
  static byte[] Png(Bitmap b) { using (var m = new MemoryStream()) { b.Save(m, ImageFormat.Png); return m.ToArray(); } }
  static byte[] Bmp(Bitmap b) { int n = b.Width, masque = (n + 31) / 32 * 4 * n; using (var m = new MemoryStream()) using (var w = new BinaryWriter(m)) {
      w.Write(40); w.Write(n); w.Write(n * 2); w.Write((short)1); w.Write((short)32); w.Write(0); w.Write(n * n * 4 + masque); w.Write(0); w.Write(0); w.Write(0); w.Write(0);
      for (int y = n - 1; y >= 0; y--) for (int x = 0; x < n; x++) { var c = b.GetPixel(x, y); w.Write(c.B); w.Write(c.G); w.Write(c.R); w.Write(c.A); }
      w.Write(new byte[masque]); return m.ToArray(); } }
} }
