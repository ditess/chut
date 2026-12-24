// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Threading;

namespace Chut
{
    /// <summary>Les couleurs de la fenêtre : l'encre devient le fond, le papier devient l'encre, le reste est électrique.</summary>
    static class Encre
    {
        public static readonly Color Fond = C(0x131313), FondBas = C(0x232325), Papier = C(0xFFFFFF), Gris = C(0x98989E), Filet = C(0x333336), Eteint = C(0x4A4A4F), Carte = C(0x1B1B1D);
        public static readonly Color Bleu = C(0x2A2AEA), Magenta = C(0xDF19C9), Jaune = C(0xF4DD51), Orange = C(0xF68A4E), Rouge = C(0xF64E42), Vert = C(0x3DBB7C), Lavande = C(0xA2A2F6), Violet = C(0x7266DE), Rose = C(0xF9BDF0);

        static Color C(int rvb) { return Color.FromRgb((byte)(rvb >> 16), (byte)(rvb >> 8), (byte)rvb); }

        public static SolidColorBrush Pinceau(Color c) { var b = new SolidColorBrush(c); b.Freeze(); return b; }

        public static Color Melange(Color a, Color b, double t)
        {
            return Color.FromArgb((byte)(a.A + (b.A - a.A) * t), (byte)(a.R + (b.R - a.R) * t), (byte)(a.G + (b.G - a.G) * t), (byte)(a.B + (b.B - a.B) * t));
        }
    }

    /// <summary>
    /// Le ruban de mosaïque : c'est la voix. Il ondule et défile quand Discord entend, il s'éteint et se fige quand il est coupé.
    /// La mosaïque est une image, posée sur une bande en trois dimensions que la carte graphique courbe et éclaire.
    /// </summary>
    class Ruban : FrameworkElement
    {
        const int Rangees = 4, Periode = 40, Longueur = 84; // en carreaux ; la fin de l'image répète son début, pour défiler sans raccord
        const int Tranches = 180, Fondus = 9;
        // Autour de la mosaïque, un liseré qui devient transparent : posé sur un pixel, il lisse le bord du ruban.
        const double Lisere = 0.25;
        const double Demi = 66, Defilement = 0.55, DureeOrdinaire = 0.75;
        // Au rythme de l'écran quand on regarde la fenêtre ; 30 images par seconde quand on est ailleurs, en jeu par exemple.
        const double ImageDevant = 0.0055, ImageDerriere = 0.030;

        // Les points qui attirent la courbe, en fraction de la fenêtre. Elle passe près d'eux, sans jamais d'angle.
        static readonly Point[] chemin = { new Point(0.58, -0.75), new Point(0.62, -0.32), new Point(0.70, -0.02), new Point(0.86, 0.17), new Point(0.965, 0.42), new Point(0.86, 0.68), new Point(0.66, 0.80), new Point(0.555, 1.02), new Point(0.60, 1.38), new Point(0.66, 1.75) };

        // Fond et motif de chaque sorte de carreau.
        static readonly Color noir = Color.FromRgb(0x24, 0x20, 0x33), creme = Color.FromRgb(0xFD, 0xEE, 0xE2);
        // Jamais de carreau noir : au bord du ruban, il se confondrait avec le fond et y creuserait une encoche.
        static readonly Color nuit = Color.FromRgb(0x45, 0x3C, 0x86);
        static readonly Color[,] paires =
        {
            { Encre.Bleu, Encre.Lavande }, { Encre.Lavande, Encre.Bleu }, { Encre.Magenta, noir }, { Encre.Rose, Encre.Magenta }, { Encre.Orange, creme }, { Encre.Rouge, Encre.Rose },
            { Encre.Vert, noir }, { Encre.Jaune, Encre.Bleu }, { nuit, Encre.Vert }, { creme, Encre.Rouge }, { Encre.Violet, Encre.Jaune }, { Encre.Bleu, Encre.Papier }, { Encre.Orange, Encre.Violet }, { nuit, Encre.Orange },
        };
        static Material[] couleurs; // du plus transparent au plus opaque
        static Material gris;
        static double finesse;

        readonly Viewport3DVisual scene = new Viewport3DVisual();
        readonly OrthographicCamera camera = new OrthographicCamera { LookDirection = new Vector3D(0, 0, -1), UpDirection = new Vector3D(0, 1, 0), NearPlaneDistance = 1, FarPlaneDistance = 2000 };
        readonly GeometryModel3D eteint = new GeometryModel3D();
        readonly GeometryModel3D[] vifs = new GeometryModel3D[Fondus];
        readonly Point3D[] hauts = new Point3D[Tranches + 1], bas = new Point3D[Tranches + 1];
        readonly Vector3D[] normales = new Vector3D[Tranches + 1], dehors = new Vector3D[Tranches + 1];
        readonly double[] place = new double[Tranches + 1];
        readonly int[] niveaux = new int[Tranches + 1];
        double precedent, defile = 40, phase, extinction;
        double imageEn = ImageDevant;
        bool abonne, cache, montee, pose, enPause, eteinte, fige;
        readonly DispatcherTimer guet = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
        IntPtr fenetre;

        /// <summary>Pour les captures en haute définition, plus fines que l'écran.</summary>
        public static double FinesseMini = 1;

        public Ruban()
        {
            // Dès maintenant : WPF refuse d'initialiser la scène si c'est l'affichage qui la touche en premier.
            scene.Camera = camera;
            AddVisualChild(scene);
            IsHitTestVisible = false;
            Loaded += delegate { pose = true; Regler(); };
            Unloaded += delegate { pose = false; Regler(); };
            IsVisibleChanged += delegate { Regler(); };
            guet.Tick += delegate { Guetter(); };
            SizeChanged += delegate { Cadrer(); Dessiner(); };
        }

        /// <summary>Le temps, en secondes, pour s'éteindre ou se rallumer d'un bout à l'autre.</summary>
        public double Duree { get { return duree; } set { duree = value; } }
        double duree = DureeOrdinaire;

        /// <summary>Éteint d'emblée, sans animation.</summary>
        public void PartirEteint() { extinction = 1; Eteint = true; Dessiner(); }

        /// <summary>Éteint : la voix ne passe plus.</summary>
        public bool Eteint { get { return eteinte; } set { eteinte = value; Regler(); } }

        /// <summary>Arrête l'animation quand la fenêtre est réduite : elle ne coûte alors plus rien.</summary>
        public bool EnPause { get { return enPause; } set { enPause = value; Regler(); } }

        /// <summary>Pour les photos des essais.</summary>
        public void Figer(double temps, double eteint) { defile = temps * Defilement; phase = temps; extinction = eteint; fige = true; Regler(); Cadrer(); Dessiner(); }

        protected override int VisualChildrenCount { get { return 1; } }
        protected override Visual GetVisualChild(int index) { return scene; }

        // Se branche sur l'écran seulement s'il y a un mouvement à montrer : sinon Windows redessinerait la fenêtre pour rien.
        void Regler()
        {
            bool montre = pose && IsVisible && !enPause && !fige, bouge = SystemParameters.ClientAreaAnimation ? !eteinte || extinction < 1 : extinction != (eteinte ? 1 : 0);
            if (montre != guet.IsEnabled) { if (montre) { guet.Start(); Guetter(); return; } guet.Stop(); }
            Abonner(montre && bouge && !cache);
        }

        void Guetter()
        {
            // Entièrement recouverte par une autre fenêtre : personne ne regarde, on ne dessine pas.
            if (fenetre == IntPtr.Zero) { var source = PresentationSource.FromVisual(this) as System.Windows.Interop.HwndSource; if (source != null) fenetre = source.Handle; }
            cache = fenetre != IntPtr.Zero && !BoutonDiscord.Visible(fenetre);
            var hote = Window.GetWindow(this);
            imageEn = hote == null || hote.IsActive ? ImageDevant : ImageDerriere;
            Regler();
        }

        void Abonner(bool oui)
        {
            if (oui == abonne) return;
            abonne = oui;
            precedent = 0;
            if (oui) CompositionTarget.Rendering += Avancer; else CompositionTarget.Rendering -= Avancer;
        }

        void Avancer(object s, EventArgs e)
        {
            // L'heure où l'image s'affichera, donnée par l'écran : le mouvement avance d'un pas constant.
            double maintenant = ((RenderingEventArgs)e).RenderingTime.TotalSeconds, pas = Math.Min(0.05, maintenant - precedent);
            if (maintenant - precedent < imageEn) return;
            precedent = maintenant;
            double cible = Eteint ? 1 : 0, avant = extinction;
            extinction = extinction < cible ? Math.Min(cible, extinction + pas / duree) : Math.Max(cible, extinction - pas / duree);

            if (SystemParameters.ClientAreaAnimation) { defile += pas * Defilement * (1 - extinction); phase += pas * (1 - 0.8 * extinction); } else extinction = cible;
            Dessiner();
            Regler(); // entièrement éteint, ou animations coupées dans Windows : l'image ne change plus, on se débranche
        }

        // ---- La scène ----

        void Cadrer()
        {
            if (ActualWidth < 1 || ActualHeight < 1) return;
            PreparerMateriaux(Math.Max(FinesseMini, VisualTreeHelper.GetDpi(this).DpiScaleX));
            scene.Viewport = new Rect(0, 0, ActualWidth, ActualHeight);
            camera.Position = new Point3D(ActualWidth / 2, -ActualHeight / 2, 1000);
            camera.Width = ActualWidth;
            if (!montee) Monter();
            // Aussi quand la fenêtre passe sur un écran d'une autre finesse : l'image est alors redessinée.
            eteint.Material = eteint.BackMaterial = gris;
            for (int i = 0; i < Fondus; i++) vifs[i].Material = vifs[i].BackMaterial = couleurs[i];
        }

        void Monter()
        {
            montee = true;
            var modele = new Model3DGroup();
            modele.Children.Add(new AmbientLight(Color.FromRgb(0x7C, 0x7C, 0x86)));
            modele.Children.Add(new DirectionalLight(Color.FromRgb(0xA8, 0xA6, 0xA0), new Vector3D(-0.42, -0.30, -1)));
            modele.Children.Add(eteint);
            for (int i = Fondus - 1; i >= 0; i--)
            {
                vifs[i] = new GeometryModel3D();
                modele.Children.Add(vifs[i]);
            }
            scene.Children.Add(new ModelVisual3D { Content = modele });
        }

        void Dessiner()
        {
            if (!montee) return;
            double calme = Lisse(extinction), echelle = ActualHeight / 640, cote = 2 * Demi * echelle / Rangees, parcouru = 0, debut = defile % Periode;
            Point avant = new Point();
            for (int k = 0; k <= Tranches; k++)
            {
                double s = k / (double)Tranches;
                Point p = Axe(s, calme, echelle);
                Vector t = Axe(s + 0.006, calme, echelle) - Axe(s - 0.006, calme, echelle);
                t.Normalize();
                if (k > 0) parcouru += (p - avant).Length;
                avant = p;
                // La torsion : le ruban se présente plus ou moins de face, comme une vraie bande de tissu.
                double torsion = (0.95 - 0.35 * calme) * Math.Sin(s * 5.6 + 0.6 + (1 - calme) * 0.35 * Math.Sin(phase * 0.55)) + 0.12 * (1 - calme) * Math.Sin(s * 13 - phase * 1.7);
                double demi = Demi * echelle * (1.12 - 0.34 * s) * (1 - 0.12 * calme);
                var travers = new Vector3D(-t.Y * Math.Cos(torsion), -t.X * Math.Cos(torsion), Math.Sin(torsion));
                var centre = new Point3D(p.X, -p.Y, 0);
                dehors[k] = new Vector3D(-t.Y, -t.X, 0) * (1.3 / finesse);
                hauts[k] = centre - travers * demi;
                bas[k] = centre + travers * demi;
                normales[k] = Vector3D.CrossProduct(travers, new Vector3D(t.X, -t.Y, 0));
                if (normales[k].Z < 0) normales[k].Negate();
                place[k] = (debut + parcouru / cote) / Longueur;
                double vif = 1 - Lisse(Math.Max(0, Math.Min(1, (extinction * 1.35 - s) / 0.35)));
                niveaux[k] = (int)Math.Round(vif * Fondus); // 0 : éteint, Fondus : pleine couleur
            }

            // Dessous le ruban éteint, dessus le ruban vif : entre les deux, quelques bandes de plus en plus opaques.
            eteint.Geometry = Bande(0, delegate(int n) { return n < Fondus; }, 0);
            for (int i = 0; i < Fondus; i++) { int voulu = i + 1; vifs[i].Geometry = Bande(0, delegate(int n) { return n == voulu; }, 0.6); }
        }

        Point Axe(double s, double calme, double echelle)
        {
            Vector d = SurChemin(s + 0.004) - SurChemin(s - 0.004);
            d.Normalize();
            double onde = (1 - calme) * echelle * (14 * Math.Sin(s * 9 - phase * 1.5) + 6 * Math.Sin(s * 19 - phase * 2.3));
            return SurChemin(s) + new Vector(-d.Y, d.X) * onde;
        }

        // En travers de l'image : liseré, mosaïque, liseré.
        static readonly double[] Travers = { 0, Lisere / (Rangees + 2 * Lisere), 1 - Lisere / (Rangees + 2 * Lisere), 1 };

        /// <summary>Les tranches retenues, en triangles.</summary>
        MeshGeometry3D Bande(int depart, Predicate<int> garder, double devant)
        {
            var positions = new Point3DCollection();
            var textures = new PointCollection();
            var normes = new Vector3DCollection();
            var triangles = new Int32Collection();
            bool ouvert = false;
            for (int k = depart; k <= Tranches; k++)
            {
                bool utile = k < Tranches && garder(niveaux[k]);
                if (!utile && !ouvert) continue;
                int n = positions.Count;
                var z = new Vector3D(0, 0, devant);
                positions.Add(hauts[k] - dehors[k] + z);
                positions.Add(hauts[k] + z);
                positions.Add(bas[k] + z);
                positions.Add(bas[k] + dehors[k] + z);
                foreach (double y in Travers) { textures.Add(new Point(place[k], y)); normes.Add(normales[k]); }
                if (ouvert)
                    for (int i = n; i < n + 3; i++) { triangles.Add(i - 4); triangles.Add(i - 3); triangles.Add(i); triangles.Add(i); triangles.Add(i - 3); triangles.Add(i + 1); }
                ouvert = utile;
            }
            if (triangles.Count == 0) return null;
            var m = new MeshGeometry3D { Positions = positions, TextureCoordinates = textures, Normals = normes, TriangleIndices = triangles };
            m.Freeze();
            return m;
        }

        // Une B-spline cubique : la courbure elle-même varie sans saut, l'œil ne trouve aucun raccord.
        Point SurChemin(double s)
        {
            double x = Math.Max(0, Math.Min(0.999999, s)) * (chemin.Length - 3);
            int i = (int)x;
            double t = x - i, a = (1 - t) * (1 - t) * (1 - t) / 6, b = (3 * t * t * t - 6 * t * t + 4) / 6, c = (-3 * t * t * t + 3 * t * t + 3 * t + 1) / 6, d = t * t * t / 6;
            Point p = chemin[i], q = chemin[i + 1], u = chemin[i + 2], v = chemin[i + 3];
            return new Point((a * p.X + b * q.X + c * u.X + d * v.X) * ActualWidth, (a * p.Y + b * q.Y + c * u.Y + d * v.Y) * ActualHeight);
        }

        public static double Lisse(double t) { return t * t * (3 - 2 * t); }

        // ---- L'image de la mosaïque, dessinée une seule fois ----

        static void PreparerMateriaux(double dpi)
        {
            if (couleurs != null && finesse == dpi) return;
            finesse = dpi;
            couleurs = new Material[Fondus];
            var vive = Mosaique(false, dpi);
            for (int i = 0; i < Fondus; i++) couleurs[i] = Matiere(vive, (i + 1) / (double)Fondus);
            gris = Matiere(Mosaique(true, dpi), 1);
        }

        static Material Matiere(ImageSource image, double opacite)
        {
            // Repère absolu : sans lui, WPF étirerait l'image à chaque morceau de ruban.
            var pinceau = new ImageBrush(image) { ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0, 0, 1, 1), Opacity = opacite };
            RenderOptions.SetBitmapScalingMode(pinceau, BitmapScalingMode.HighQuality);
            pinceau.Freeze();
            var m = new DiffuseMaterial(pinceau);
            m.Freeze();
            return m;
        }

        static ImageSource Mosaique(bool eteinte, double dpi)
        {
            // 48 : l'image tient tout juste dans 4096 × 256. La carte graphique arrondit au format supérieur : un peu plus grand coûterait quatre fois plus de mémoire.
            double cote = dpi <= 1.3 ? 48 : 96, marge = Lisere * cote;
            var nuances = new[] { Color.FromRgb(0x2A, 0x2A, 0x2E), Color.FromRgb(0x35, 0x35, 0x3A), Color.FromRgb(0x41, 0x41, 0x47), Color.FromRgb(0x2F, 0x2F, 0x34) };
            var motifs = Motifs();
            var choix = Choisir(motifs);
            var dessin = new DrawingVisual();
            using (var dc = dessin.RenderOpen())
                for (int c = 0; c < Longueur; c += 2)
                    for (int r = 0; r < Rangees; r += 2)
                    {
                        if (choix[c % Periode, r].Z == 2) Carreau(dc, c, r, 2, choix[c % Periode, r], cote, eteinte, nuances, motifs);
                        else
                            for (int i = 0; i < 2; i++)
                                for (int j = 0; j < 2; j++) Carreau(dc, c + i, r + j, 1, choix[c % Periode + i, r + j], cote, eteinte, nuances, motifs);
                    }
            var mosaique = new RenderTargetBitmap((int)(Longueur * cote), (int)(Rangees * cote), 96, 96, PixelFormats.Pbgra32);
            mosaique.Render(dessin);

            // Le liseré prolonge la première et la dernière ligne de l'image, motifs compris.
            int large = mosaique.PixelWidth, bas = mosaique.PixelHeight;
            double haut = bas + 2 * marge;
            dessin = new DrawingVisual();
            using (var dc = dessin.RenderOpen())
            {
                dc.DrawImage(new CroppedBitmap(mosaique, new Int32Rect(0, 0, large, 1)), new Rect(0, -marge, large, marge + 1));
                dc.DrawImage(new CroppedBitmap(mosaique, new Int32Rect(0, bas - 1, large, 1)), new Rect(0, bas - 1, large, marge + 1));
                dc.DrawImage(mosaique, new Rect(0, 0, large, bas));
            }
            var fondu = new LinearGradientBrush { MappingMode = BrushMappingMode.Absolute, StartPoint = new Point(0, -marge), EndPoint = new Point(0, haut - marge) };
            fondu.GradientStops.Add(new GradientStop(Colors.Transparent, 0));
            fondu.GradientStops.Add(new GradientStop(Colors.Black, marge / haut));
            fondu.GradientStops.Add(new GradientStop(Colors.Black, 1 - marge / haut));
            fondu.GradientStops.Add(new GradientStop(Colors.Transparent, 1));
            dessin.OpacityMask = fondu;
            dessin.Offset = new Vector(0, marge);
            var image = new RenderTargetBitmap(large, (int)haut, 96, 96, PixelFormats.Pbgra32);
            image.Render(dessin);
            image.Freeze();
            return image;
        }

        /// <summary>Pour chaque case, X : les couleurs, Y : le motif, Z : la taille. Deux voisins n'ont jamais la même couleur de fond.</summary>
        static Point3D[,] Choisir(Geometry[] motifs)
        {
            var choix = new Point3D[Periode, Rangees];
            for (int c = 0; c < Periode; c += 2)
                for (int r = 0; r < Rangees; r += 2)
                {
                    long bloc = Hasard(c / 2, r / 2 + 50);
                    int taille = bloc % 4 == 0 ? 2 : 1;
                    for (int i = 0; i < 2; i += taille)
                        for (int j = 0; j < 2; j += taille)
                        {
                            long hasard = taille == 2 ? bloc / 4 : Hasard(c + i, r + j);
                            int sortes = paires.GetLength(0), paire = (int)(hasard % sortes), motif = (int)(hasard / 97 % motifs.Length);
                            for (int essai = 0; essai < sortes && Voisin(choix, c + i, r + j, taille, paires[paire, 0]); essai++) paire = (paire + 1) % sortes;
                            // Un grand carreau vide ferait un trou.
                            while (taille == 2 && motifs[motif] == null) motif = (motif + 1) % motifs.Length;
                            for (int x = 0; x < taille; x++) for (int y = 0; y < taille; y++) choix[c + i + x, r + j + y] = new Point3D(paire, motif, taille);
                        }
                }
            return choix;
        }

        static bool Voisin(Point3D[,] choix, int c, int r, int taille, Color fond)
        {
            for (int k = 0; k < taille; k++)
                foreach (var v in new[] { new[] { c - 1, r + k }, new[] { c + taille, r + k }, new[] { c + k, r - 1 }, new[] { c + k, r + taille } })
                {
                    if (v[1] < 0 || v[1] >= Rangees) continue;
                    var p = choix[(v[0] + Periode) % Periode, v[1]]; // le début suit la fin : l'image tourne en boucle
                    if (p.Z > 0 && paires[(int)p.X, 0] == fond) return true;
                }
            return false;
        }

        static void Carreau(DrawingContext dc, int c, int r, int taille, Point3D choix, double cote, bool eteinte, Color[] nuances, Geometry[] motifs)
        {
            int paire = (int)choix.X;
            Color fond = eteinte ? nuances[paire % nuances.Length] : paires[paire, 0], trait = eteinte ? Encre.Melange(fond, Colors.White, 0.09) : paires[paire, 1];
            dc.DrawRectangle(Encre.Pinceau(fond), null, new Rect(c * cote, r * cote, taille * cote, taille * cote));
            var motif = motifs[(int)choix.Y];
            if (motif == null) return;
            dc.PushTransform(new MatrixTransform(taille * cote, 0, 0, taille * cote, c * cote, r * cote));
            dc.DrawGeometry(Encre.Pinceau(trait), null, motif);
            dc.Pop();
        }

        // Toujours le même carreau pour la même case : le ruban défile sans que ses motifs changent.
        static long Hasard(long x, long y)
        {
            unchecked
            {
                ulong h = (ulong)(x * 374761393L + y * 668265263L + 1274126177L);
                h = (h ^ (h >> 13)) * 1274126177UL;
                h ^= h >> 16;
                return (long)(h & 0x7FFFFFFF);
            }
        }

        /// <summary>De petites images de la voix et du silence, dans un carré de côté 1.</summary>
        static Geometry[] Motifs()
        {
            var liste = new List<Geometry>
            {
                Forme("M.14,.62 h.1 v.2 h-.1z M.3,.42 h.1 v.4 h-.1z M.46,.2 h.1 v.62 h-.1z M.62,.36 h.1 v.46 h-.1z M.78,.56 h.1 v.26 h-.1z"),                                                   // égaliseur
                Forme("M.5,.2 A.3,.3 0 1 1 .499,.2z"),                                                                                                                                       // rond
                Forme("M.12,.2 h.76 v.46 h-.36 l-.2,.2 v-.2 h-.2z"),                                                                                                                         // bulle
                Forme("M0,1 A1,1 0 0 1 1,0 V.3 A.7,.7 0 0 0 .3,1z M.52,1 A.48,.48 0 0 1 1,.52 V.8 A.2,.2 0 0 0 .8,1z"),                                                                      // ondes
                Trait("M.08,.5 q.105,-.42 .21,0 t.21,0 t.21,0 t.21,0", 0.11),                                                                                                                // vague
                Trait("M.5,.14 V.86 M.19,.32 L.81,.68 M.19,.68 L.81,.32", 0.15),                                                                                                             // étoile
                Forme("M.38,.14 h.24 a.12,.12 0 0 1 .12,.12 v.2 a.24,.24 0 0 1 -.48,0 v-.2 a.12,.12 0 0 1 .12,-.12z M.45,.74 h.1 v.14 h.14 v.06 h-.38 v-.06 h.14z"),                          // micro
                Forme("M.14,.24 h.3 v.28 l-.14,.24 h-.12 l.08,-.24 h-.12z M.56,.24 h.3 v.28 l-.14,.24 h-.12 l.08,-.24 h-.12z"),                                                               // guillemets
                Forme("M.2,.42 A.09,.09 0 1 1 .199,.42z M.5,.42 A.09,.09 0 1 1 .499,.42z M.8,.42 A.09,.09 0 1 1 .799,.42z"),                                                                  // trois points
                Forme("M0,0 h.5 v.5 h-.5z M.5,.5 h.5 v.5 h-.5z"),                                                                                                                            // damier
                Trait("M.2,.2 L.8,.8 M.8,.2 L.2,.8", 0.16),                                                                                                                                  // croix
                Forme("M0,1 A.5,.5 0 0 1 1,1z"),                                                                                                                                             // demi-lune
                Forme("M.12,.2 h.76 v.1 h-.76z M.12,.45 h.52 v.1 h-.52z M.12,.7 h.66 v.1 h-.66z"),                                                                                           // lignes de texte
                Trait("M.5,.2 A.3,.3 0 1 1 .499,.2", 0.1),                                                                                                                                   // anneau
                null, null
            };
            return liste.ToArray();
        }

        static Geometry Forme(string trace) { var g = Geometry.Parse(trace).Clone(); g.Freeze(); return g; }
        static Geometry Trait(string trace, double epaisseur)
        {
            var g = Geometry.Parse(trace).GetWidenedPathGeometry(new Pen(Brushes.Black, epaisseur) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round }, 0.002, ToleranceType.Absolute);
            g.Freeze();
            return g;
        }
    }
}
