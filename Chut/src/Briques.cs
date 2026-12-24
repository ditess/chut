// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shell;

namespace Chut
{
    static class Allure
    {
        /// <summary>Montserrat, rangée dans le programme. Segoe UI prend le relais pour les alphabets qu'elle n'a pas.</summary>
        public static readonly FontFamily Police = new FontFamily(new Uri("pack://application:,,,/"), "./polices/#Montserrat, Segoe UI");

        public static bool Anime { get { return SystemParameters.ClientAreaAnimation; } }

        public static TextBlock Texte(string texte, double taille, Color couleur)
        {
            return new TextBlock { Text = Insecable(texte), FontSize = taille, Foreground = Encre.Pinceau(couleur), TextWrapping = TextWrapping.Wrap, LineHeight = Math.Round(taille * 1.5) };
        }

        // Vraies apostrophes, et pas de « ou de : seul sur sa ligne.
        public static string Insecable(string t)
        {
            return t.Replace("'", "’").Replace("« ", "«\u00A0").Replace(" »", "\u00A0»").Replace(" :", "\u00A0:").Replace(" !", "\u00A0!").Replace(" ?", "\u00A0?");
        }

        public static void Animer(IAnimatable cible, DependencyProperty propriete, double vers, int dureeMs, int retardMs, EasingFunctionBase courbe)
        {
            var a = new DoubleAnimation(vers, TimeSpan.FromMilliseconds(Anime ? dureeMs : 0)) { BeginTime = TimeSpan.FromMilliseconds(Anime ? retardMs : 0), EasingFunction = courbe };
            cible.BeginAnimation(propriete, a);
        }

        public static readonly EasingFunctionBase Pose = new QuinticEase { EasingMode = EasingMode.EaseOut }, Depart = new CubicEase { EasingMode = EasingMode.EaseIn };

        /// <summary>Un dessin GDI+ en image nette pour la fenêtre.</summary>
        public static ImageSource Image(System.Drawing.Bitmap b)
        {
            using (b)
            {
                IntPtr h = b.GetHbitmap(System.Drawing.Color.FromArgb(0));
                try
                {
                    var i = Imaging.CreateBitmapSourceFromHBitmap(h, IntPtr.Zero, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
                    i.Freeze();
                    return i;
                }
                finally { DeleteObject(h); }
            }
        }

        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr h);
    }

    /// <summary>Un bouton en forme de pilule, plein ou au trait.</summary>
    class Pilule : Button
    {
        public Pilule(string texte, double hauteur)
        {
            Content = Allure.Insecable(texte);
            Height = hauteur;
            FontSize = Math.Round(hauteur * 0.24 + 4);
            Padding = new Thickness(Math.Round(hauteur * 0.48), 0, Math.Round(hauteur * 0.48), 0);
            Cursor = Cursors.Hand;
            FocusVisualStyle = null;
            SnapsToDevicePixels = true;
            Template = Gabarit(hauteur / 2);
            AuTrait();
        }

        public Pilule AuTrait() { FontWeight = FontWeights.Normal; return Colorer(Colors.Transparent, Encre.Papier, Encre.Eteint); }
        public Pilule Pleine(Color fond) { FontWeight = FontWeights.Medium; return Colorer(fond, fond == Encre.Bleu ? Encre.Papier : Encre.Fond, fond); }

        /// <summary>L'un des choix possibles : bleu s'il est retenu.</summary>
        public void Cocher(bool oui)
        {
            if (oui) Pleine(Encre.Bleu); else { AuTrait(); Background = Encre.Pinceau(Encre.Fond); }
        }

        Pilule Colorer(Color fond, Color texte, Color bord)
        {
            Background = Encre.Pinceau(fond);
            Foreground = Encre.Pinceau(texte);
            BorderBrush = Encre.Pinceau(bord);
            return this;
        }

        static readonly Dictionary<double, ControlTemplate> gabarits = new Dictionary<double, ControlTemplate>();

        static ControlTemplate Gabarit(double rayon)
        {
            ControlTemplate g;
            if (gabarits.TryGetValue(rayon, out g)) return g;
            string r = rayon.ToString(CultureInfo.InvariantCulture), r2 = (rayon + 4).ToString(CultureInfo.InvariantCulture);
            return gabarits[rayon] = (ControlTemplate)XamlReader.Parse(@"
<ControlTemplate TargetType='Button' xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Grid RenderTransformOrigin='.5,.5'>
    <Grid.RenderTransform><ScaleTransform x:Name='taille'/></Grid.RenderTransform>
    <Border x:Name='anneau' Margin='-4' CornerRadius='" + r2 + @"' BorderThickness='2' BorderBrush='White' Opacity='0'/>
    <Border CornerRadius='" + r + @"' Background='{TemplateBinding Background}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1.3'/>
    <Border x:Name='voile' CornerRadius='" + r + @"' Background='White' Opacity='0'/>
    <ContentPresenter Margin='{TemplateBinding Padding}' HorizontalAlignment='Center' VerticalAlignment='Center'/>
  </Grid>
  <ControlTemplate.Triggers>
    <Trigger Property='IsMouseOver' Value='True'>
      <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='voile' Storyboard.TargetProperty='Opacity' To='.15' Duration='0:0:0.12'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
      <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='voile' Storyboard.TargetProperty='Opacity' To='0' Duration='0:0:0.25'/></Storyboard></BeginStoryboard></Trigger.ExitActions>
    </Trigger>
    <Trigger Property='IsPressed' Value='True'>
      <Trigger.EnterActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='taille' Storyboard.TargetProperty='ScaleX' To='.965' Duration='0:0:0.07'/><DoubleAnimation Storyboard.TargetName='taille' Storyboard.TargetProperty='ScaleY' To='.965' Duration='0:0:0.07'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
      <Trigger.ExitActions><BeginStoryboard><Storyboard><DoubleAnimation Storyboard.TargetName='taille' Storyboard.TargetProperty='ScaleX' To='1' Duration='0:0:0.18'/><DoubleAnimation Storyboard.TargetName='taille' Storyboard.TargetProperty='ScaleY' To='1' Duration='0:0:0.18'/></Storyboard></BeginStoryboard></Trigger.ExitActions>
    </Trigger>
    <Trigger Property='IsKeyboardFocused' Value='True'><Setter TargetName='anneau' Property='Opacity' Value='1'/></Trigger>
    <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='.45'/></Trigger>
  </ControlTemplate.Triggers>
</ControlTemplate>");
        }
    }

    /// <summary>Un grand titre dont les lignes montent de derrière un cache, l'une après l'autre.</summary>
    class GrandTitre : Grid
    {
        readonly double corps;
        string actuel = "";

        public GrandTitre(double corps) { this.corps = corps; }

        /// <summary>La première ligne commence après la pilule, la seconde revient au bord : la mise en page de l'affiche.</summary>
        public void DireApres(Pilule pilule, double marge, string haut, string bas)
        {
            pilule.Measure(new Size(400, 60));
            Dire(new[] { haut, bas }, new[] { Math.Round((pilule.DesiredSize.Width - marge) / 8 + 3) * 8, 0 });
        }

        /// <param name="retraits">Décalage de chaque ligne vers la droite.</param>
        public void Dire(string[] lignes, double[] retraits)
        {
            string cle = string.Join("|", lignes) + string.Join("|", Array.ConvertAll(retraits, delegate(double r) { return r.ToString(CultureInfo.InvariantCulture); }));
            if (cle == actuel) return;
            bool premier = actuel == "";
            actuel = cle;
            foreach (UIElement ancien in new List<UIElement>(Enumerer())) Sortir((StackPanel)ancien);

            var bloc = new StackPanel();
            for (int i = 0; i < lignes.Length; i++)
            {
                double pas = Math.Round(corps * 1.02);
                var glisse = new TranslateTransform(0, Allure.Anime ? pas * 1.15 : 0);
                var texte = new TextBlock { Text = Allure.Insecable(lignes[i]).ToUpper(CultureInfo.CurrentCulture), FontSize = corps, FontWeight = FontWeights.Medium, Foreground = Brushes.White, LineHeight = pas, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, RenderTransform = glisse, Margin = new Thickness(retraits[i], 0, 0, 0) };
                // Le cache déborde un peu vers le haut : les accents des capitales dépassent de la ligne.
                double accent = Math.Round(corps * 0.16);
                bloc.Children.Add(new Border { Child = texte, Height = pas + accent, Padding = new Thickness(0, accent, 0, 0), Margin = new Thickness(0, -accent, 0, 0), ClipToBounds = true });
                Allure.Animer(glisse, TranslateTransform.YProperty, 0, 620, (premier ? 80 : 170) + i * 75, Allure.Pose);
            }
            Children.Add(bloc);
        }

        IEnumerable<UIElement> Enumerer() { foreach (UIElement e in Children) yield return e; }

        void Sortir(StackPanel bloc)
        {
            if (!Allure.Anime) { Children.Remove(bloc); return; }
            int i = 0;
            foreach (Border ligne in bloc.Children) Allure.Animer(((TextBlock)ligne.Child).RenderTransform, TranslateTransform.YProperty, -corps * 1.15, 230, 45 * i++, Allure.Depart);
            var fin = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
            fin.Tick += delegate { fin.Stop(); Children.Remove(bloc); };
            fin.Start();
        }
    }

    /// <summary>Un numéro géant à deux chiffres, dont le second défile comme un compteur.</summary>
    class Compteur : StackPanel
    {
        readonly TranslateTransform glisse = new TranslateTransform();
        readonly double pas;

        public Compteur(double corps)
        {
            Orientation = Orientation.Horizontal;
            IsHitTestVisible = false;
            pas = Math.Round(corps * 1.05);
            Height = pas;
            Children.Add(Chiffre("0", corps));
            var colonne = new StackPanel { RenderTransform = glisse };
            for (int i = 0; i < 10; i++) colonne.Children.Add(Chiffre(i.ToString(), corps));
            var cache = new Canvas { Width = Math.Round(corps * 0.68), Height = pas, ClipToBounds = true };
            cache.Children.Add(colonne);
            Children.Add(cache);
        }

        public int Valeur { set { Allure.Animer(glisse, TranslateTransform.YProperty, -value * pas, 560, 0, Allure.Pose); } }

        TextBlock Chiffre(string c, double corps) { return new TextBlock { Text = c, FontSize = corps, FontWeight = FontWeights.Medium, Foreground = Encre.Pinceau(Encre.Eteint), Height = pas, LineHeight = pas, LineStackingStrategy = LineStackingStrategy.BlockLineHeight }; }
    }

    /// <summary>La règle graduée : une heure de dictées, une graduation par minute. Les graduations se lèvent sous le curseur.</summary>
    class Regle : FrameworkElement
    {
        const int Minutes = 60;
        const double Pas = 7, Bas = 58;
        static readonly Brush discret = Encre.Pinceau(Encre.Eteint), vif = Encre.Pinceau(Encre.Magenta), blanc = Brushes.White, encre = Encre.Pinceau(Encre.Fond);

        IList<DicteePassee> dictees = new DicteePassee[0];
        double aiguille = Minutes - 1, cible = Minutes - 1;
        bool abonne;

        public Regle()
        {
            Width = Minutes * Pas;
            Height = Bas + 2;
            MouseMove += delegate(object s, MouseEventArgs e) { Viser(Math.Max(0, Math.Min(Minutes - 1, e.GetPosition(this).X / Pas - 0.5))); };
            MouseLeave += delegate { Viser(Minutes - 1); };
            Unloaded += delegate { Abonner(false); };
        }

        public void Montrer(IList<DicteePassee> liste) { dictees = liste; InvalidateVisual(); }

        void Viser(double minute) { cible = minute; if (Allure.Anime) Abonner(true); else { aiguille = cible; InvalidateVisual(); } }

        void Abonner(bool oui)
        {
            if (oui == abonne) return;
            abonne = oui;
            if (oui) CompositionTarget.Rendering += Avancer; else CompositionTarget.Rendering -= Avancer;
        }

        void Avancer(object s, EventArgs e)
        {
            aiguille += (cible - aiguille) * 0.22;
            if (Math.Abs(cible - aiguille) < 0.02) { aiguille = cible; Abonner(false); }
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext dc)
        {
            dc.DrawRectangle(Brushes.Transparent, null, new Rect(RenderSize)); // pour recevoir la souris partout
            var secondes = new double[Minutes];
            DicteePassee visee = null;
            int minuteVisee = (int)Math.Round(aiguille);
            foreach (var d in dictees)
            {
                int m = Minutes - 1 - (int)(DateTime.Now - d.Debut).TotalMinutes;
                if (m < 0 || m >= Minutes) continue;
                secondes[m] += Math.Max(1, d.Duree.TotalSeconds);
                if (m == minuteVisee) visee = d;
            }
            for (int m = 0; m < Minutes; m++)
            {
                double ecart = (m - aiguille) / 5.5, h = 5 + 9 * Math.Exp(-ecart * ecart) + (secondes[m] > 0 ? 8 + Math.Min(9, secondes[m] / 4) : 0), x = Math.Round((m + 0.5) * Pas);
                dc.DrawRoundedRectangle(secondes[m] > 0 ? vif : discret, null, new Rect(x - 0.9, Bas - h, 1.8, h), 0.9, 0.9);
            }

            int age = Minutes - 1 - minuteVisee;
            string quand = age == 0 ? "maintenant" : "il y a " + age + " min", texte = visee != null ? visee.Appli + ", " + quand : age == 0 ? "Maintenant" : char.ToUpper(quand[0]) + quand.Substring(1);
            var mots = new FormattedText(texte, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface(Allure.Police, FontStyles.Normal, FontWeights.Medium, FontStretches.Normal), 11, encre, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double axe = Math.Round((aiguille + 0.5) * Pas), l = mots.Width + 18, gauche = Math.Max(0, Math.Min(Width - l, axe - l / 2));
            dc.DrawRoundedRectangle(blanc, null, new Rect(gauche, 6, l, 21), 7, 7);
            dc.DrawText(mots, new Point(gauche + 9, 6 + (21 - mots.Height) / 2));
            dc.DrawRectangle(blanc, null, new Rect(axe - 1, 26, 2, Bas - 26));
        }
    }

    /// <summary>La base des fenêtres de Chut : sans barre de titre, coins ronds, fond qui s'éclaircit vers le bas.</summary>
    class FenetreNue : Window
    {
        public FenetreNue()
        {
            Title = "Chut";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.CanMinimize;
            Background = new LinearGradientBrush(new GradientStopCollection { new GradientStop(Encre.Fond, 0), new GradientStop(Encre.Fond, 0.45), new GradientStop(Encre.FondBas, 1) }, 90);
            Foreground = Brushes.White;
            FontFamily = Allure.Police;
            UseLayoutRounding = true;
            TextOptions.SetTextRenderingMode(this, TextRenderingMode.Grayscale);
            Icon = Allure.Image(Dessin.Logo(64));
            WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 0, ResizeBorderThickness = new Thickness(0), GlassFrameThickness = new Thickness(0, 0, 0, 1), CornerRadius = new CornerRadius(0) });
            MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); };
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) Close(); };
        }

        static readonly ImageSource parle = Allure.Image(Dessin.Visage(96, System.Drawing.Color.FromArgb(58, 58, 245), System.Drawing.Color.White, false)), setait = Allure.Image(Dessin.Logo(96));
        readonly Image mascotte = new Image { Source = setait, Width = 34, Height = 34 };

        /// <summary>Bouche ouverte tant que Discord entend, fermée sinon.</summary>
        protected bool MascotteParle { set { mascotte.Source = value ? parle : setait; } }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            const int SombreOuClair = 20, Coins = 33, Bordure = 34;
            IntPtr h = new WindowInteropHelper(this).Handle;
            int oui = 1, ronds = 2, filet = 0x363333; // BVR
            DwmSetWindowAttribute(h, SombreOuClair, ref oui, 4);
            DwmSetWindowAttribute(h, Coins, ref ronds, 4);
            DwmSetWindowAttribute(h, Bordure, ref filet, 4);
        }

        /// <summary>La mascotte et le nom, en haut à gauche.</summary>
        protected FrameworkElement Enseigne()
        {
            var e = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            RenderOptions.SetBitmapScalingMode(mascotte, BitmapScalingMode.HighQuality);
            e.Children.Add(mascotte);
            e.Children.Add(new TextBlock { Text = "Chut", FontSize = 22, FontWeight = FontWeights.Medium, Margin = new Thickness(9, 0, 0, 1), VerticalAlignment = VerticalAlignment.Center });
            return e;
        }

        /// <summary>Un bouton rond avec un tracé au milieu.</summary>
        protected static Pilule Rond(string trace, double cote, Color fond, Color trait, string nom, Action action)
        {
            var b = new Pilule("", cote) { Width = cote, Padding = new Thickness(0) };
            if (fond.A > 0) b.Pleine(fond); else b.BorderBrush = Brushes.Transparent;
            b.Content = new System.Windows.Shapes.Path { Data = Geometry.Parse(trace), Stroke = Encre.Pinceau(trait), StrokeThickness = 2, StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round };
            System.Windows.Automation.AutomationProperties.SetName(b, nom);
            b.ToolTip = nom;
            b.Click += delegate { action(); };
            return b;
        }

        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attribut, ref int valeur, int taille);
    }
}
