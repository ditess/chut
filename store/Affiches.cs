// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.


// Les images de la fiche du Store. Chacune est un carreau géant du ruban : sa couleur, son motif, et une vraie capture de Chut.
// Usage : Affiches.exe <dossier des captures> <dossier de sortie>
using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;

namespace Chut
{
    static class Affiches
    {
        const int L = 2560, H = 1440, Marge = 130;
        static string captures, sortie;
        static readonly Geometry[] motifs = (Geometry[])typeof(Ruban).GetMethod("Motifs", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        static readonly Color encre = Encre.Fond, blanc = Colors.White;

        [STAThread]
        static void Main(string[] a)
        {
            new Application(); // sans elle, WPF ne sait pas lire la police rangée dans le programme
            captures = a[0];
            sortie = a[1];
            Directory.CreateDirectory(sortie);
            const int Egaliseur = 0, Bulle = 2, Ondes = 3, Etoile = 5, Guillemets = 7, Damier = 9;

            Faire("1-discord-se-tait", Encre.Bleu, Bulle, 0.12, blanc, new[] { "Tu dictes,", "Discord", "se tait." }, "Tu parles à une autre appli ? Ton micro Discord se coupe tout seul.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "2-discord-coupe", 990, 240, 1440);
                Pastille(dc, "pastille-coupe", 1190, 128, 1.0);
            });
            Faire("2-il-se-rouvre", Encre.Magenta, Egaliseur, 0.14, blanc, new[] { "Tu finis,", "il se", "rouvre." }, "Tu n’as rien à faire. Quand le ruban s’allume, on t’entend de nouveau.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "1-discord-t-entend", 990, 240, 1440);
                Pastille(dc, "pastille-rouvert", 1190, 128, 1.0);
            });
            Faire("3-micro-ou-casque", Encre.Jaune, Ondes, 0, encre, new[] { "Micro seul,", "ou casque", "aussi." }, "Continue d’écouter tes amis, ou coupe leur son le temps de dicter. C’est toi qui choisis.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "2-casque", 990, 150, 1440);
                Loupe(dc, "2-casque-zoom", new Int32Rect(455, 178, 800, 272), 1290, 910, 1190);
            });
            Faire("4-appli-par-appli", Encre.Vert, Damier, 0, encre, new[] { "Tu décides", "appli", "par appli." }, "Automatique, Toujours ou Jamais. Les jeux et les appels sont ignorés d’office.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "3-tes-applis", 990, 250, 1440);
            });
            Faire("5-un-guide", Encre.Orange, Etoile, 0.115, encre, new[] { "Réglé", "en quatre", "étapes." }, "Un guide te montre où cliquer dans Discord. À faire une seule fois.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "guide-1", 1040, 180, 660);
                Fenetre(dc, "guide-2", 1770, 230, 660);
            });
            Faire("6-rien-n-est-enregistre", Encre.Lavande, Guillemets, 0.14, encre, new[] { "Ta voix", "reste", "à toi." }, "Chut n’écoute et n’enregistre jamais rien. Il ne se connecte pas à Internet.", delegate(DrawingContext dc)
            {
                Fenetre(dc, "4-reglages", 990, 250, 1440);
            });
        }

        /// <param name="gauche">Le vide à gauche du motif, pour l'aligner sur le texte.</param>
        static void Faire(string nom, Color fond, int motif, double gauche, Color texte, string[] titre, string phrase, Action<DrawingContext> capture)
        {
            var dessin = new DrawingVisual();
            using (var dc = dessin.RenderOpen())
            {
                dc.DrawRectangle(Encre.Pinceau(fond), null, new Rect(0, 0, L, H));
                // Le motif du carreau, ton sur ton, entier : on doit le reconnaître.
                dc.PushTransform(new MatrixTransform(330, 0, 0, 330, Marge - 330 * gauche, 1030));
                dc.DrawGeometry(Encre.Pinceau(Encre.Melange(fond, texte == blanc ? Colors.White : Colors.Black, texte == blanc ? 0.13 : 0.085)), null, motifs[motif]);
                dc.Pop();

                double y = 356;
                foreach (var ligne in titre)
                {
                    var t = Texte(ligne.ToUpper(CultureInfo.GetCultureInfo("fr-FR")), 118, FontWeights.Medium, texte);
                    dc.DrawText(t, new Point(Marge - 6, y));
                    y += 132;
                }
                var p = Texte(phrase, 40, FontWeights.Normal, texte);
                p.MaxTextWidth = 700;
                p.LineHeight = 60;
                dc.DrawText(p, new Point(Marge, y + 46));

                using (var tete = Dessin.Visage(84, texte == blanc ? System.Drawing.Color.White : System.Drawing.Color.FromArgb(0x13, 0x13, 0x13), System.Drawing.Color.FromArgb(fond.R, fond.G, fond.B), nom[0] != '2'))
                    dc.DrawImage(Allure.Image(new System.Drawing.Bitmap(tete)), new Rect(Marge - 6, 118, 84, 84));
                dc.DrawText(Texte("Chut", 54, FontWeights.Medium, texte), new Point(Marge + 98, 124));
                capture(dc);
            }
            var image = new RenderTargetBitmap(L, H, 96, 96, PixelFormats.Pbgra32);
            image.Render(dessin);
            var png = new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(new FormatConvertedBitmap(image, PixelFormats.Rgb24, null, 0)));
            using (var f = File.Create(Path.Combine(sortie, nom + ".png"))) png.Save(f);
        }

        static FormattedText Texte(string t, double corps, FontWeight graisse, Color couleur)
        {
            return new FormattedText(t, CultureInfo.GetCultureInfo("fr-FR"), FlowDirection.LeftToRight, new Typeface(Allure.Police, FontStyles.Normal, graisse, FontStretches.Normal), corps, Encre.Pinceau(couleur), 1);
        }

        static BitmapSource Lire(string nom)
        {
            var i = new BitmapImage(new Uri(Path.GetFullPath(Path.Combine(captures, nom + ".png"))));
            i.Freeze();
            return i;
        }

        static void Fenetre(DrawingContext dc, string nom, double x, double y, double large)
        {
            var i = Lire(nom);
            Poser(dc, i, new Rect(x, y, large, large * i.PixelHeight / i.PixelWidth), 22);
        }

        /// <summary>Un détail d'une capture, agrandi.</summary>
        static void Loupe(DrawingContext dc, string nom, Int32Rect zone, double x, double y, double large)
        {
            Poser(dc, new CroppedBitmap(Lire(nom), zone), new Rect(x, y, large, large * zone.Height / zone.Width), 60);
        }

        static void Poser(DrawingContext dc, BitmapSource i, Rect r, double rayon)
        {
            // Une ombre courte et teintée par le fond : elle décolle la fenêtre sans salir la couleur.
            for (int k = 40; k > 0; k--) dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb((byte)(k > 26 ? 1 : 2), 0, 0, 0)), null, new Rect(r.X - k * 1.6, r.Y - k * 1.6 + 26, r.Width + k * 3.2, r.Height + k * 3.2), rayon + k * 1.6, rayon + k * 1.6);
            var pinceau = new ImageBrush(i) { Stretch = Stretch.Fill };
            RenderOptions.SetBitmapScalingMode(pinceau, BitmapScalingMode.HighQuality);
            dc.DrawRoundedRectangle(pinceau, null, r, rayon, rayon);
        }

        /// <summary>La pastille, prise à l'écran : on ne garde que la pilule, pas ce qu'il y avait derrière.</summary>
        static void Pastille(DrawingContext dc, string nom, double x, double y, double echelle)
        {
            var i = Lire(nom);
            const int Bord = 32; // l'ombre de la pastille, plus un pixel
            var zone = new Int32Rect(Bord, Bord, i.PixelWidth - 2 * Bord, i.PixelHeight - 2 * Bord);
            Poser(dc, new CroppedBitmap(i, zone), new Rect(x, y, zone.Width * echelle, zone.Height * echelle), zone.Height * echelle / 2);
        }
    }
}
