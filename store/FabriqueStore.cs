// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

// Dessine toutes les icônes et images du Store à partir de la mascotte. Usage : FabriqueStore.exe <dossier des icônes> <dossier de la fiche>
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace Chut
{
    static class FabriqueStore
    {
        static readonly int[] echelles = { 100, 125, 150, 200, 400 };

        static void Main(string[] a)
        {
            Directory.CreateDirectory(a[0]);
            Directory.CreateDirectory(a[1]);
            foreach (int e in echelles)
            {
                Dessiner(a[0], "StoreLogo.scale-" + e, 50, 50, e, 0.86, false);
                Dessiner(a[0], "Square44x44Logo.scale-" + e, 44, 44, e, 0.86, false);
                Dessiner(a[0], "Square150x150Logo.scale-" + e, 150, 150, e, 0.50, false);
                Dessiner(a[0], "Wide310x150Logo.scale-" + e, 310, 150, e, 0.50, false);
            }
            foreach (int t in new[] { 16, 24, 32, 48, 256 })
                foreach (string forme in new[] { "", "_altform-unplated", "_altform-lightunplated" })
                    Dessiner(a[0], "Square44x44Logo.targetsize-" + t + forme, t, t, 100, 0.94, false);
            Dessiner(a[1], "logo-1080", 1080, 1080, 100, 0.52, true);
            Dessiner(a[1], "affiche-1440x2160", 1440, 2160, 100, 0.52, true);
        }

        /// <param name="part">Place de la mascotte dans le plus petit côté.</param>
        static void Dessiner(string dossier, string nom, int large, int haut, int echelle, double part, bool fond)
        {
            int l = (int)Math.Ceiling(large * echelle / 100.0), h = (int)Math.Ceiling(haut * echelle / 100.0), cote = (int)Math.Round(Math.Min(l, h) * part);
            using (var image = new Bitmap(l, h, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(image))
                {
                    if (fond) using (var degrade = new LinearGradientBrush(new Rectangle(0, 0, l, h), Color.FromArgb(0x13, 0x13, 0x13), Color.FromArgb(0x23, 0x23, 0x25), 90f)) g.FillRectangle(degrade, 0, 0, l, h);
                    using (var logo = Dessin.Logo(cote)) g.DrawImage(logo, (l - cote) / 2, (h - cote) / 2, cote, cote);
                }
                image.Save(Path.Combine(dossier, nom + ".png"), ImageFormat.Png);
            }
        }
    }
}
