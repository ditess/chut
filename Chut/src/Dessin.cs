// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;

namespace Chut
{
    /// <summary>Tous les dessins de Chut, en vectoriel : nets à toutes les tailles.</summary>
    static class Dessin
    {
        static readonly PrivateFontCollection polices = ChargerPolices();

        /// <summary>Montserrat Medium, en pixels. Segoe UI si elle manque.</summary>
        public static Font Police(float taille)
        {
            foreach (var f in polices.Families) if (f.Name == "Montserrat Medium") return new Font(f, taille, GraphicsUnit.Pixel);
            return new Font("Segoe UI Semibold", taille, GraphicsUnit.Pixel);
        }

        static PrivateFontCollection ChargerPolices()
        {
            var collection = new PrivateFontCollection();
            var programme = Assembly.GetExecutingAssembly();
            foreach (var paquet in programme.GetManifestResourceNames())
            {
                if (!paquet.EndsWith(".g.resources", StringComparison.Ordinal)) continue;
                using (var lecteur = new ResourceReader(programme.GetManifestResourceStream(paquet)))
                    foreach (DictionaryEntry e in lecteur)
                    {
                        var flux = e.Value as Stream;
                        if (flux == null) continue;
                        var octets = new byte[flux.Length];
                        flux.Read(octets, 0, octets.Length);
                        IntPtr memoire = Marshal.AllocCoTaskMem(octets.Length); // GDI+ y lit la police tant que Chut tourne
                        Marshal.Copy(octets, 0, memoire, octets.Length);
                        collection.AddMemoryFont(memoire, octets.Length);
                    }
            }
            return collection;
        }

        public static GraphicsPath Arrondi(RectangleF r, float rayon)
        {
            float d = Math.Min(rayon * 2, Math.Min(r.Width, r.Height));
            var p = new GraphicsPath();
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Boite(Graphics g, RectangleF r, float rayon, Color fond, Color bord, float epaisseur)
        {
            using (var p = Arrondi(r, rayon))
            {
                if (fond.A > 0) using (var b = new SolidBrush(fond)) g.FillPath(b, p);
                if (epaisseur > 0) using (var t = new Pen(bord, epaisseur)) g.DrawPath(t, p);
            }
        }

        public static void Coche(Graphics g, RectangleF r, Color couleur)
        {
            using (var trait = Trait(couleur, Math.Max(1.6f, r.Width / 9f)))
                g.DrawLines(trait, new[] { Point(r, 0.2f, 0.52f), Point(r, 0.42f, 0.74f), Point(r, 0.82f, 0.28f) });
        }

        /// <summary>Un micro dans un carré. Barré, le trait est détouré pour rester lisible en tout petit.</summary>
        public static void Micro(Graphics g, RectangleF r, Color couleur, bool barre)
        {
            var avant = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (barre)
            {
                // On retire une bande autour du trait, au lieu de la peindre : ça marche sur tous les fonds.
                using (var bande = new GraphicsPath())
                using (var large = new Pen(Color.Black, r.Width * 0.24f))
                {
                    bande.AddLine(Point(r, 0.1f, 0.06f), Point(r, 0.9f, 0.94f));
                    bande.Widen(large);
                    g.SetClip(bande, CombineMode.Exclude);
                }
            }
            using (var plein = new SolidBrush(couleur))
            using (var capsule = Arrondi(new RectangleF(r.Left + r.Width * 0.34f, r.Top + r.Height * 0.06f, r.Width * 0.32f, r.Height * 0.53f), r.Width * 0.16f))
                g.FillPath(plein, capsule);
            using (var trait = Trait(couleur, r.Width * 0.095f))
            {
                g.DrawArc(trait, r.Left + r.Width * 0.2f, r.Top + r.Height * 0.16f, r.Width * 0.6f, r.Height * 0.58f, 0, 180);
                g.DrawLine(trait, Point(r, 0.5f, 0.74f), Point(r, 0.5f, 0.9f));
                g.DrawLine(trait, Point(r, 0.34f, 0.92f), Point(r, 0.66f, 0.92f));
                g.Restore(avant);
                avant = g.Save();
                g.SmoothingMode = SmoothingMode.AntiAlias;
                if (barre) g.DrawLine(trait, Point(r, 0.13f, 0.1f), Point(r, 0.87f, 0.9f));
            }
            g.Restore(avant);
        }

        /// <summary>
        /// La mascotte : une bulle de BD avec deux yeux. Bouche ronde, elle parle ; bouche plate, elle se tait.
        /// </summary>
        public static void Mascotte(Graphics g, RectangleF r, Color bulle, Color traits, bool muette)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float u = r.Width;
            using (var plein = new SolidBrush(bulle))
            using (var corps = Arrondi(new RectangleF(r.Left + u * 0.05f, r.Top + u * 0.07f, u * 0.9f, u * 0.72f), u * 0.27f))
            using (var pointe = new GraphicsPath())
            {
                g.FillPath(plein, corps);
                pointe.AddBezier(Point(r, 0.2f, 0.6f), Point(r, 0.22f, 0.8f), Point(r, 0.2f, 0.88f), Point(r, 0.12f, 0.97f));
                pointe.AddBezier(Point(r, 0.12f, 0.97f), Point(r, 0.34f, 0.97f), Point(r, 0.48f, 0.9f), Point(r, 0.56f, 0.74f));
                pointe.CloseFigure();
                g.FillPath(plein, pointe);
            }
            using (var plein = new SolidBrush(traits))
            {
                g.FillEllipse(plein, r.Left + u * 0.285f, r.Top + u * 0.25f, u * 0.13f, u * 0.2f);
                g.FillEllipse(plein, r.Left + u * 0.585f, r.Top + u * 0.25f, u * 0.13f, u * 0.2f);
                if (muette) using (var bouche = Arrondi(new RectangleF(r.Left + u * 0.37f, r.Top + u * 0.555f, u * 0.26f, u * 0.085f), u * 0.043f)) g.FillPath(plein, bouche);
                else g.FillEllipse(plein, r.Left + u * 0.43f, r.Top + u * 0.51f, u * 0.14f, u * 0.17f);
            }
        }

        /// <summary>L'icône du programme.</summary>
        public static Bitmap Logo(int taille) { return Visage(taille, Color.FromArgb(58, 58, 245), Color.White, true); }

        public static Bitmap Visage(int taille, Color bulle, Color traits, bool muette)
        {
            return Lisser(taille, delegate(Graphics g, float t) { Mascotte(g, new RectangleF(0, 0, t, t), bulle, traits, muette); });
        }

        // Dessiné quatre fois plus grand puis réduit : les bords découpés deviennent lisses, même en 16 pixels.
        static Bitmap Lisser(int taille, Action<Graphics, float> dessiner)
        {
            var image = new Bitmap(taille, taille);
            using (var grande = new Bitmap(taille * 4, taille * 4))
            {
                using (var g = Graphics.FromImage(grande)) dessiner(g, taille * 4);
                using (var g = Graphics.FromImage(image))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.DrawImage(grande, new Rectangle(0, 0, taille, taille));
                }
            }
            return image;
        }

        public static void Ecrire(Graphics g, string texte, float x, float y, float largeur, float taille, Color couleur, bool gras)
        {
            using (var police = new Font(gras ? "Segoe UI Semibold" : "Segoe UI", taille, GraphicsUnit.Pixel))
            using (var plein = new SolidBrush(couleur))
            using (var format = new StringFormat(StringFormat.GenericTypographic) { Trimming = StringTrimming.EllipsisCharacter })
            {
                if (largeur <= 0) { g.DrawString(texte, police, plein, x, y, format); return; }
                format.FormatFlags |= StringFormatFlags.NoWrap;
                g.DrawString(texte, police, plein, new RectangleF(x, y, largeur, taille * 1.5f), format);
            }
        }

        static Pen Trait(Color c, float epaisseur) { return new Pen(c, epaisseur) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }; }
        static PointF Point(RectangleF r, float x, float y) { return new PointF(r.Left + r.Width * x, r.Top + r.Height * y); }

        // ---- Les croquis de Discord affichés par le guide, dessinés sur 440 de large ----

        public delegate void Trace(Graphics g, string touche, int phase);
        public const int LargeurCroquis = 440;

        /// <summary>Un croquis sur une carte à petits points.</summary>
        public static Bitmap Croquis(Trace trace, int hauteur, string touche, int phase, int echelle)
        {
            var image = new Bitmap(LargeurCroquis * echelle, hauteur * echelle);
            using (var g = Graphics.FromImage(image))
            {
                Preparer(g);
                g.ScaleTransform(echelle, echelle);
                Boite(g, new RectangleF(0.6f, 0.6f, LargeurCroquis - 1.2f, hauteur - 1.2f), 18, Theme.Carte, Theme.Bordure, 1.2f);
                using (var point = new SolidBrush(Color.FromArgb(46, 46, 50)))
                    for (int x = 14; x < LargeurCroquis - 8; x += 14)
                        for (int y = 14; y < hauteur - 8; y += 14) g.FillEllipse(point, x - 0.9f, y - 0.9f, 1.8f, 1.8f);
                trace(g, touche, phase);
            }
            return image;
        }

        const float Marge = 16;
        static readonly Color Champ = Color.FromArgb(30, 31, 34);

        static void Anneau(Graphics g, RectangleF r) { r.Inflate(3.5f, 3.5f); Boite(g, r, 9, Color.Empty, Theme.Magenta, 2.6f); }

        static void Chevron(Graphics g, float x, float y, bool haut)
        {
            float s = haut ? -1 : 1;
            using (var t = Trait(Theme.TexteDoux, 1.8f)) g.DrawLines(t, new[] { new PointF(x - 5, y - 2.5f * s), new PointF(x, y + 2.5f * s), new PointF(x + 5, y - 2.5f * s) });
        }

        public static void Ajouter(Graphics g, string touche, int phase)
        {
            Ecrire(g, "Raccourcis clavier", Marge, 18, 0, 15, Theme.Texte, true);
            Ecrire(g, "personnalisés", Marge, 37, 0, 15, Theme.Texte, true);
            Boite(g, new RectangleF(Marge, 64, 150, 5), 2.5f, Theme.Bouton, Color.Empty, 0);
            Boite(g, new RectangleF(Marge, 75, 110, 5), 2.5f, Theme.Bouton, Color.Empty, 0);
            var bouton = new RectangleF(208, 30, 214, 38);
            Boite(g, bouton, 7, Theme.Bouton, Color.Empty, 0);
            Ecrire(g, "+  Ajouter un raccourci clavier", 220, 39.5f, 0, 13.5f, Theme.Texte, true);
            Anneau(g, bouton);
        }

        public static void Choisir(Graphics g, string touche, int phase)
        {
            string[] choix = { "Non assigné", "Appuyer-pour-parler (Normal)", "Appuyer-pour-parler (Priorité)", "Appuyer-pour-rendre-muet", "Priorité de la détection de la voix" };
            Boite(g, new RectangleF(Marge, 14, 408, 158), 8, Champ, Theme.Bordure, 1);
            for (int i = 0; i < choix.Length; i++)
                Ecrire(g, choix[i], Marge + 14, 22 + i * 29, 0, 13.5f, i == 3 ? Theme.Texte : Theme.TexteDoux, i == 3);
            Coche(g, new RectangleF(392, 22, 18, 18), Theme.Texte);
            Anneau(g, new RectangleF(Marge + 6, 107, 396, 25));
            Boite(g, new RectangleF(Marge, 182, 408, 36), 8, Champ, Color.FromArgb(88, 101, 242), 1.8f);
            Ecrire(g, "Non assigné", Marge + 14, 191, 0, 13.5f, Theme.Texte, false);
            Chevron(g, 402, 200, true);
        }

        /// <summary>Trois temps : le bouton à cliquer, l'enregistrement, la touche écrite.</summary>
        public static void Enregistrer(Graphics g, string touche, int phase)
        {
            Ecrire(g, "Action du raccourci clavier", Marge, 14, 0, 12.5f, Theme.Texte, true);
            Boite(g, new RectangleF(Marge, 36, 186, 38), 7, Champ, Theme.Bordure, 1);
            Ecrire(g, "Appuyer-pour-rendre-…", Marge + 10, 46, 0, 12.5f, Theme.Texte, false);
            Chevron(g, 188, 55, false);

            Ecrire(g, "Raccourci clavier", 214, 14, 0, 12.5f, Theme.Texte, true);
            Boite(g, new RectangleF(214, 36, 210, 38), 7, Champ, phase == 1 ? Theme.Rouge : Theme.Bordure, phase == 1 ? 1.8f : 1);
            var bouton = new RectangleF(300, 41, 119, 28);
            Boite(g, bouton, 6, phase == 1 ? Color.FromArgb(68, 40, 43) : Theme.Bouton, Color.Empty, 0);
            Ecrire(g, phase == 0 ? "Aucun" : phase == 1 ? "" : touche, 226, 46, 0, 12.5f, phase == 0 ? Theme.TexteEfface : Theme.Texte, phase == 2);
            Ecrire(g, phase == 0 ? "Enregistrer le…" : phase == 1 ? "Arrêter la saisie" : "Modifier le ra…", 311, 46.5f, 0, 12.5f, phase == 1 ? Color.FromArgb(250, 120, 122) : Theme.Texte, true);
            if (phase == 0) Anneau(g, bouton);
            if (phase == 2) Coche(g, new RectangleF(256, 45, 20, 20), Theme.Vert);
        }

        /// <summary>Le bas à gauche de Discord, micro coupé.</summary>
        public static void MicroCoupe(Graphics g, string touche, int phase)
        {
            Boite(g, new RectangleF(Marge, 58, 300, 50), 8, Champ, Theme.Bordure, 1);
            Boite(g, new RectangleF(Marge + 10, 67, 32, 32), 16, Color.FromArgb(88, 101, 242), Color.Empty, 0);
            Boite(g, new RectangleF(Marge + 31, 88, 12, 12), 6, Theme.Vert, Champ, 2.5f);
            Ecrire(g, "Toi", Marge + 52, 66, 0, 13.5f, Theme.Texte, true);
            Ecrire(g, "En ligne", Marge + 52, 84, 0, 11.5f, Theme.TexteDoux, false);

            var micro = new RectangleF(196, 68, 32, 30);
            Boite(g, micro, 6, Color.FromArgb(68, 40, 43), Color.Empty, 0);
            Micro(g, new RectangleF(203, 74, 18, 18), Theme.Rouge, true);
            Anneau(g, micro);

            using (var t = Trait(Theme.TexteDoux, 2.2f))
            {
                g.DrawArc(t, 247, 75, 16, 17, 180, 180);
                using (var oreillette = Trait(Theme.TexteDoux, 4.5f))
                {
                    g.DrawLine(oreillette, 248, 87, 248, 90);
                    g.DrawLine(oreillette, 262, 87, 262, 90);
                }
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    g.DrawLine(t, 293 + (float)Math.Cos(a) * 6, 83 + (float)Math.Sin(a) * 6, 293 + (float)Math.Cos(a) * 8, 83 + (float)Math.Sin(a) * 8);
                }
                g.DrawEllipse(t, 288.5f, 78.5f, 9, 9);
            }

            Boite(g, new RectangleF(136, 14, 152, 30), 7, Theme.Vert, Color.Empty, 0);
            using (var b = new SolidBrush(Theme.Vert)) g.FillPolygon(b, new[] { new PointF(206, 43), new PointF(218, 43), new PointF(212, 50) });
            Ecrire(g, "Ton micro est coupé !", 147, 20, 0, 13, Color.White, true);
        }

        public static void Preparer(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }
    }
}
