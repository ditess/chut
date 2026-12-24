// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Chut
{
    enum Ton { Coupe, Ouvert, Alerte }

    /// <summary>
    /// La petite pastille en haut de l'écran. À gauche, un égaliseur fait des carreaux du ruban : il s'aplatit quand
    /// Discord se coupe et repart quand il se rouvre. Elle laisse passer les clics et ne prend jamais le clavier :
    /// elle ne gêne ni ta dictée ni un jeu.
    /// </summary>
    class Pastille : NativeWindow, IDisposable
    {
        const int Hauteur = 44, Ombre = 10, Colonnes = 7;
        const float Carreau = 4.2f, Ecart = 1.4f;

        static readonly Color[] couleurs = { Theme.Lavande, Theme.Magenta, Theme.Jaune, Theme.Orange, Theme.Bleu, Color.FromArgb(0x3D, 0xBB, 0x7C), Color.FromArgb(0xF6, 0x4E, 0x42) };

        readonly Timer animation = new Timer { Interval = 15 };
        readonly Timer duree = new Timer();
        readonly Stopwatch horloge = Stopwatch.StartNew();
        readonly float u;
        string titre = "", detail;
        Ton ton;
        Rectangle ecran;
        long precedent;
        // presence : 0 cachée, 1 affichée. vie : 1 l'égaliseur bouge, 0 il est à plat. largeur : suit le texte en douceur.
        double presence, vie = 1, largeur, largeurVoulue;
        bool voulue;

        public Pastille()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) u = g.DpiX / 96f;
            animation.Tick += delegate { Avancer(); };
            duree.Tick += delegate { Cacher(); };
        }

        /// <param name="detail">Texte secondaire, ou null.</param>
        /// <param name="dureeMs">0 : reste affichée jusqu'au prochain appel.</param>
        public void Montrer(string titre, string detail, Ton ton, int dureeMs)
        {
            if (Handle == IntPtr.Zero) Creer();
            this.titre = titre.Replace("'", "’");
            this.detail = detail == null ? null : (detail.Length < 60 ? detail : detail.Substring(0, 59) + "…").Replace("'", "’");
            this.ton = ton;
            largeurVoulue = Mesurer();
            if (presence == 0)
            {
                ecran = Screen.FromHandle(GetForegroundWindow()).WorkingArea;
                largeur = largeurVoulue;
                vie = ton == Ton.Ouvert ? 0 : 1; // arrive dans l'état d'avant, pour qu'on voie le changement
            }
            voulue = true;
            duree.Stop();
            if (dureeMs > 0) { duree.Interval = dureeMs; duree.Start(); }
            Lancer();
        }

        public void Cacher()
        {
            duree.Stop();
            voulue = false;
            if (Handle != IntPtr.Zero && presence > 0) Lancer();
        }

        public void Dispose()
        {
            animation.Dispose();
            duree.Dispose();
            if (Handle != IntPtr.Zero) DestroyHandle();
        }

        void Creer()
        {
            const int Popup = unchecked((int)0x80000000);
            const int Calque = 0x80000, ClicsAuTravers = 0x20, Devant = 0x8, HorsAltTab = 0x80, JamaisActive = 0x8000000;
            CreateHandle(new CreateParams { Caption = "Chut", Style = Popup, ExStyle = Calque | ClicsAuTravers | Devant | HorsAltTab | JamaisActive });
        }

        void Lancer()
        {
            precedent = horloge.ElapsedMilliseconds;
            // L'utilisateur a coupé les animations de Windows : on respecte son choix.
            if (SystemInformation.UIEffectsEnabled) { if (!animation.Enabled) animation.Start(); return; }
            presence = voulue ? 1 : 0;
            vie = VieVoulue;
            largeur = largeurVoulue;
            Peindre();
        }

        double VieVoulue { get { return ton == Ton.Coupe ? 0 : 1; } }

        void Avancer()
        {
            long maintenant = horloge.ElapsedMilliseconds;
            double pas = Math.Min(50, maintenant - precedent);
            precedent = maintenant;
            presence = Vers(presence, voulue ? 1 : 0, pas / (voulue ? 260 : 180));
            if (presence > 0.45) vie = Vers(vie, VieVoulue, pas / 420);
            largeur += (largeurVoulue - largeur) * Math.Min(1, pas / 70);
            if (Math.Abs(largeurVoulue - largeur) < 0.5) largeur = largeurVoulue;
            Peindre();
            // À plat et en place : plus rien ne bouge, plus rien ne coûte.
            bool stable = presence == (voulue ? 1 : 0) && largeur == largeurVoulue && vie == VieVoulue;
            if (stable && (!voulue || vie == 0)) animation.Stop();
        }

        static double Vers(double valeur, double cible, double pas) { return valeur < cible ? Math.Min(cible, valeur + pas) : Math.Max(cible, valeur - pas); }
        static double Freiner(double t) { return 1 - Math.Pow(1 - t, 4); }

        double Mesurer()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero))
            using (var gras = Dessin.Police(14.5f))
            using (var fin = Dessin.Police(13f))
            {
                float l = 20 + Colonnes * (Carreau + Ecart) + 12 + g.MeasureString(titre, gras, PointF.Empty, StringFormat.GenericTypographic).Width / u;
                if (detail != null) l += 11 + g.MeasureString(detail, fin, PointF.Empty, StringFormat.GenericTypographic).Width / u;
                return Math.Ceiling(l + 22);
            }
        }

        void Peindre()
        {
            if (presence == 0) { ShowWindow(Handle, 0); return; }
            float l = (float)largeur;
            using (var image = new Bitmap((int)Math.Ceiling((l + 2 * Ombre) * u), (int)Math.Ceiling((Hauteur + 2 * Ombre) * u), PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(image))
                {
                    Dessin.Preparer(g);
                    g.ScaleTransform(u, u);
                    g.TranslateTransform(Ombre, Ombre);
                    bool alerte = ton == Ton.Alerte;
                    Color fond = alerte ? Theme.Jaune : Theme.Fond, encre = alerte ? Theme.Fond : Color.White;
                    for (int i = 5; i > 0; i--) Dessin.Boite(g, new RectangleF(-i, 3 - i, l + 2 * i, Hauteur + 2 * i), Hauteur / 2f + i, Color.FromArgb(13, 0, 0, 0), Color.Empty, 0);
                    Dessin.Boite(g, new RectangleF(0.5f, 0.5f, l - 1, Hauteur - 1), Hauteur / 2f, fond, alerte ? fond : Theme.Bordure, 1);
                    Egaliseur(g, alerte);
                    var zone = new RectangleF(0, 0, l - 14, Hauteur);
                    g.SetClip(zone);
                    float x = 20 + Colonnes * (Carreau + Ecart) + 12;
                    using (var gras = Dessin.Police(14.5f))
                    using (var fin = Dessin.Police(13f))
                    using (var plein = new SolidBrush(encre))
                    using (var doux = new SolidBrush(alerte ? Color.FromArgb(150, Theme.Fond) : Theme.TexteDoux))
                    {
                        g.DrawString(titre, gras, plein, x, 13.2f, StringFormat.GenericTypographic);
                        if (detail != null) g.DrawString(detail, fin, doux, x + g.MeasureString(titre, gras, PointF.Empty, StringFormat.GenericTypographic).Width + 11, 14.4f, StringFormat.GenericTypographic);
                    }
                }
                Poser(image);
            }
        }

        void Egaliseur(Graphics g, bool alerte)
        {
            const int Etages = 4;
            double t = horloge.Elapsed.TotalSeconds, bas = Hauteur / 2.0 + (Etages * (Carreau + Ecart) - Ecart) / 2;
            for (int c = 0; c < Colonnes; c++)
            {
                // Chaque colonne s'éteint un peu après sa voisine de gauche.
                double propre = Math.Max(0, Math.Min(1, vie * 1.6 - 0.6 * c / (Colonnes - 1))), onde = 0.5 + 0.5 * Math.Sin(t * (6.5 + c % 3) + c * 1.9);
                double hauteur = propre * (1 + (Etages - 1) * onde);
                var couleur = alerte ? Theme.Fond : couleurs[c];
                if (!alerte) couleur = Color.FromArgb((int)(Theme.Eteint.R + (couleur.R - Theme.Eteint.R) * propre), (int)(Theme.Eteint.G + (couleur.G - Theme.Eteint.G) * propre), (int)(Theme.Eteint.B + (couleur.B - Theme.Eteint.B) * propre));
                float x = 20 + c * (Carreau + Ecart), centre = Hauteur / 2f;
                using (var b = new SolidBrush(couleur))
                    if (hauteur < 0.35) g.FillRectangle(b, x, centre - 1.2f, Carreau, 2.4f);
                    else
                        for (int e = 0; e < Etages; e++)
                        {
                            double part = Math.Min(1, hauteur - e);
                            if (part <= 0.05) break;
                            g.FillRectangle(b, x, (float)(bas - e * (Carreau + Ecart) - Carreau * part), Carreau, (float)(Carreau * part));
                        }
            }
        }

        void Poser(Bitmap image)
        {
            double entree = Freiner(presence);
            var position = new Point(ecran.Left + (ecran.Width - image.Width) / 2, ecran.Top + (int)((2 - 20 * (1 - entree)) * u));
            IntPtr dcEcran = GetDC(IntPtr.Zero), memoire = CreateCompatibleDC(dcEcran), calque = image.GetHbitmap(Color.FromArgb(0)), avant = SelectObject(memoire, calque);
            try
            {
                var taille = new Size(image.Width, image.Height);
                var origine = Point.Empty;
                var melange = new BLENDFUNCTION { Alpha = (byte)(255 * entree), Format = 1 };
                UpdateLayeredWindow(Handle, dcEcran, ref position, ref taille, memoire, ref origine, 0, ref melange, 2);
                const int SansTaille = 1, SansDeplacer = 2, SansActiver = 0x10, Afficher = 0x40;
                SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, SansTaille | SansDeplacer | SansActiver | Afficher);
            }
            finally
            {
                SelectObject(memoire, avant);
                DeleteObject(calque);
                DeleteDC(memoire);
                ReleaseDC(IntPtr.Zero, dcEcran);
            }
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BLENDFUNCTION { public byte Operation, Options, Alpha, Format; }

        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int mode);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr apres, int x, int y, int l, int t, int options);
        [DllImport("user32.dll")] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcEcran, ref Point position, ref Size taille, IntPtr dcImage, ref Point origine, int cle, ref BLENDFUNCTION melange, int options);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr objet);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr objet);
    }
}
