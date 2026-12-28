// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Chut
{
    /// <summary>Le réglage de Discord : Chut propose de le faire tout seul, ou montre quatre étapes qui s'ouvrent l'une après l'autre.</summary>
    class Guide : FenetreNue
    {
        const int DureeTest = 5, FrappesMax = 120;
        const double Contenu = 398;
        const string PageRaccourcis = "discord://-/settings/keybinds";

        readonly Moteur moteur;
        readonly Action fini;
        readonly Etape[] etapes = new Etape[4];
        readonly Compteur compteur = new Compteur(74);
        readonly TranslateTransform glisseCompteur = new TranslateTransform();
        // À l'étape 3, Chut tape la touche en boucle : Discord l'attrape dès que son enregistrement démarre.
        readonly DispatcherTimer frappe = Minuteur(1000), decompte = Minuteur(1000), veille = Minuteur(300);
        int actuelle = -1, reste, frappes;
        Pilule boutonTest;
        TextBlock direct;
        // Le réglage automatique : la carte qui le propose, puis son avancée.
        readonly Border carteAuto = new Border { Padding = new Thickness(18, 22, 18, 12), Visibility = Visibility.Collapsed };
        readonly Grid carteEtapes = new Grid();
        // Un essai par clic sur « J'accepte ». Abandonné, il s'arrête tout seul et son résultat ne compte plus.
        class Essai { public volatile bool Abandonne; public PasAuto Pas; public int? VuA; }
        Essai essai;
        readonly DispatcherTimer garde = Minuteur(500);
        Avancee avancee;
        Action surveiller;

        /// <summary>Discord est là mais sa page ne vient pas, parfois parce que Windows met un temps fou à la lire : passé ce délai, on montre les étapes. Plus court dans les essais.</summary>
        public int GardeMs = 20000;

        /// <summary>Remplacé dans les essais, pour ne pas toucher au vrai Discord.</summary>
        public Func<IPageDiscord> OuvrirPage;

        /// <param name="fini">Appelé quand Discord s'est vraiment coupé.</param>
        public Guide(Moteur moteur, Action fini)
        {
            this.moteur = moteur;
            this.fini = fini;
            OuvrirPage = delegate { return new PageDiscord(moteur.NomsDiscord, delegate { return Ouvrir(PageRaccourcis); }); };
            Width = 462;
            SizeToContent = SizeToContent.Height;
            Topmost = true; // reste visible pendant que tu cliques dans Discord
            WindowStartupLocation = WindowStartupLocation.Manual;

            var pile = new StackPanel();
            var barre = new Grid { Height = 78, Margin = new Thickness(24, 0, 18, 0) };
            barre.Children.Add(Enseigne());
            var fermer = Rond("M0,0 L10,10 M10,0 L0,10", 34, Colors.Transparent, Encre.Papier, "Fermer le guide", Close);
            fermer.HorizontalAlignment = HorizontalAlignment.Right;
            barre.Children.Add(fermer);
            pile.Children.Add(barre);

            var liste = new StackPanel();
            string[] noms = { "Ajoute", "Choisis", "Enregistre", "Teste" };
            for (int i = 0; i < 4; i++) liste.Children.Add(etapes[i] = new Etape(noms[i], i < 3, Aller, i));
            var dessus = carteEtapes;
            dessus.Children.Add(liste);
            compteur.HorizontalAlignment = HorizontalAlignment.Right;
            compteur.VerticalAlignment = VerticalAlignment.Top;
            compteur.Margin = new Thickness(0, 6, 20, 0);
            compteur.RenderTransform = glisseCompteur;
            dessus.Children.Add(compteur);
            pile.Children.Add(new Border { Margin = new Thickness(12, 0, 12, 14), BorderBrush = Encre.Pinceau(Encre.Filet), BorderThickness = new Thickness(1.2), CornerRadius = new CornerRadius(26), Child = new Grid { Children = { dessus, carteAuto } } });
            Content = pile;

            frappe.Tick += delegate { Frapper(); };
            decompte.Tick += delegate { if (--reste > 0) boutonTest.Content = "Regarde Discord… " + reste; else Conclure(); };
            veille.Tick += delegate { MontrerVocal(); };
            garde.Tick += delegate { surveiller(); };
            Closed += delegate { Arreter(); };
            // En bas à gauche : c'est là que la fenêtre cache le moins les boutons de Discord.
            SizeChanged += delegate { Left = SystemParameters.WorkArea.Left + 12; Top = Math.Max(SystemParameters.WorkArea.Top, SystemParameters.WorkArea.Bottom - ActualHeight - 12); };
            Loaded += delegate { if (actuelle < 0 && carteAuto.Child == null) Proposer(); };
        }

        static DispatcherTimer Minuteur(int ms) { return new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) }; }

        void Arreter()
        {
            if (essai != null) essai.Abandonne = true;
            essai = null;
            garde.Stop();
            frappe.Stop();
            decompte.Stop();
            veille.Stop();
        }

        public void Aller(int n)
        {
            Arreter();
            carteAuto.Visibility = Visibility.Collapsed;
            carteEtapes.Visibility = Visibility.Visible;
            FrameworkElement contenu = n == 0 ? Ajouter() : n == 1 ? Choisir() : n == 2 ? Enregistrer() : Tester(false);
            if (n == 3) MontrerVocal();
            Ouvrir(n, contenu);
            if (n == 2) { frappes = 0; frappe.Start(); }
            if (n == 3) veille.Start();
        }

        void Ouvrir(int n, FrameworkElement contenu)
        {
            for (int i = 0; i < 4; i++) if (i == n) etapes[i].Ouvrir(contenu); else etapes[i].Fermer();
            compteur.Valeur = n + 1;
            Allure.Animer(glisseCompteur, TranslateTransform.YProperty, n * Etape.Hauteur, 460, 0, Allure.Pose);
            actuelle = n;
        }

        // ---- Le réglage automatique ----

        void Montrer(string titre, params FrameworkElement[] elements)
        {
            var p = new StackPanel { Width = Contenu };
            p.Children.Add(new TextBlock { Text = titre.ToUpper(), FontSize = 33, FontWeight = FontWeights.Medium, LineHeight = 37, LineStackingStrategy = LineStackingStrategy.BlockLineHeight, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 14) });
            foreach (var e in elements) { if (e.Margin == new Thickness(0)) e.Margin = new Thickness(0, 0, 0, 16); p.Children.Add(e); }
            carteAuto.Child = p;
            carteAuto.Visibility = Visibility.Visible;
            carteEtapes.Visibility = Visibility.Collapsed;
            if (Allure.Anime) p.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(280)));
        }

        public void Proposer()
        {
            Arreter();
            Montrer("On règle Discord ?",
                Allure.Texte("Pour couper ton micro, Chut a besoin d'un raccourci dans Discord. Il peut l'ajouter à ta place, en quelques secondes.", 15.5, Encre.Gris),
                Point("Il ouvre les paramètres de Discord et y ajoute « Appuyer-pour-rendre-muet » sur la touche " + moteur.Touche.Nom + "."),
                Point("Il ne touche pas à tes autres raccourcis, et ne lit pas tes messages.", 18),
                Bouton("J'accepte, règle-le", true, LancerAuto),
                Lien("Je préfère le faire moi-même", delegate { Aller(0); }));
        }

        void LancerAuto()
        {
            Arreter();
            var e = essai = new Essai();
            avancee = new Avancee("Ouvrir Discord", "Ajouter le raccourci", "Enregistrer " + moteur.Touche.Nom, "Vérifier");
            Montrer("Ne touche à rien", Allure.Texte("Discord va passer devant, c'est normal.", 15.5, Encre.Gris), avancee, Bouton("Montre-moi les étapes", false, delegate { Aller(e.Pas <= PasAuto.Ajoute ? 0 : (int)e.Pas); }));
            var page = OuvrirPage();
            surveiller = delegate
            {
                if (e.VuA == null && page.Visible) e.VuA = Environment.TickCount;
                if (e.Pas == PasAuto.Ouvre && e.VuA != null && unchecked(Environment.TickCount - e.VuA.Value) >= GardeMs) { Journal.Ecrire("réglage automatique de Discord : lecture trop longue"); FinirAuto(Issue.PageInconnue); }
            };
            garde.Start();
            string touche = moteur.Touche.Nom;
            new Thread(delegate()
            {
                var issue = Issue.PageInconnue;
                try { issue = new ReglageAuto(page, touche, moteur.Frapper, Thread.Sleep, delegate { return Environment.TickCount; }, delegate { return e.Abandonne; }, delegate(PasAuto pas) { Dispatcher.BeginInvoke(new Action(delegate { e.Pas = pas; if (essai == e) avancee.Aller((int)pas); })); }).Faire(); }
                // Un Discord inattendu ne doit pas laisser la personne en plan : le guide prend la suite.
                catch (Exception x) { Journal.Ecrire("réglage automatique en panne : " + x.Message); }
                Journal.Ecrire("réglage automatique de Discord : " + issue);
                Dispatcher.BeginInvoke(new Action(delegate { if (essai == e) FinirAuto(issue); }));
                if (issue == Issue.Regle || issue == Issue.DejaRegle || issue == Issue.Annule) return;
                try { Journal.Ecrire("ce que Chut voyait de Discord : " + page.Resume()); }
                catch (Exception x) { Journal.Ecrire("Discord illisible : " + x.Message); }
            }) { IsBackground = true, Name = "Chut réglage" }.Start();
        }

        void FinirAuto(Issue issue)
        {
            Arreter();
            Activate();
            switch (issue)
            {
                case Issue.Regle: case Issue.DejaRegle: EssayerAuto(); break;
                case Issue.RegleResteOuvert:
                    Montrer("Presque fini", Allure.Texte(moteur.Touche.Nom + " est bien enregistré. Ferme les paramètres de Discord : ouverts, ils bloquent tous les raccourcis.", 15.5, Encre.Gris), Bouton("C'est fermé", true, EssayerAuto));
                    break;
                case Issue.DiscordAbsent:
                    Montrer("Discord dort", Allure.Texte("Il ne s'est pas ouvert. Lance-le, connecte-toi, puis réessaie.", 15.5, Encre.Gris), Bouton("Réessayer", true, LancerAuto), Lien("Je préfère le faire moi-même", delegate { Aller(0); }));
                    break;
                // Ce qui est déjà fait dans Discord reste fait : la personne reprend au bon endroit.
                case Issue.AChoisir: Reprendre(1); break;
                case Issue.AEnregistrer: Reprendre(2); break;
                default: Reprendre(0); break;
            }
        }

        void Reprendre(int etape)
        {
            Montrer("À toi de finir", Allure.Texte(etape == 0 ? "Chut n'a pas reconnu la page de Discord. Pas grave, ça se fait en quatre petites étapes." : "Chut a commencé, mais Discord n'a pas suivi jusqu'au bout. Il te reste " + (etape == 1 ? "trois petites étapes." : "deux petites étapes."), 15.5, Encre.Gris), Bouton("Montre-moi", true, delegate { Aller(etape); }));
        }

        // En vocal, une vraie coupure d'une seconde et demie le prouve. Hors vocal, il n'y a pas de micro à couper.
        void EssayerAuto()
        {
            if (!moteur.DiscordEnVocal || moteur.BoutonMuet == true) { FeliciterAuto(false); return; }
            moteur.CouperPendant(1500);
            var fin = Minuteur(1200);
            fin.Tick += delegate { fin.Stop(); if (moteur.Constat == Constat.PasCoupe) { actuelle = 3; Echouer(); } else FeliciterAuto(moteur.Constat == Constat.Coupe); };
            fin.Start();
        }

        void FeliciterAuto(bool prouve)
        {
            Reglages.DiscordRegle = true;
            Montrer("C'est réglé", Allure.Texte(prouve ? "Discord vient de se couper puis de se rouvrir : tout marche. Tu peux dicter." : "Va dans un salon vocal et dicte comme d'habitude : ton micro Discord se coupera tout seul.", 15.5, Encre.Gris), Bouton("Terminer", true, Reussir));
        }

        // ---- Les quatre étapes ----

        FrameworkElement Ajouter()
        {
            return Pile(
                Allure.Texte("Ouvre Discord avec le bouton bleu : tu arrives direct sur la bonne page. Là, clique sur le bouton entouré.", 15.5, Encre.Gris),
                new Croquis(Dessin.Ajouter, 98, 1, moteur.Touche.Nom, "Dans Discord, le bouton Ajouter un raccourci clavier"),
                Bouton("Ouvrir Discord", true, OuvrirDiscord), Bouton("C'est fait", false, delegate { Aller(1); }),
                Lien("Mon raccourci est déjà réglé, passer au test", delegate { Aller(3); }));
        }

        FrameworkElement Choisir()
        {
            return Pile(
                Allure.Texte("Une ligne « Non assigné » apparaît en bas de ta liste. Ouvre-la et choisis « Appuyer-pour-rendre-muet ».", 15.5, Encre.Gris),
                new Croquis(Dessin.Choisir, 232, 1, moteur.Touche.Nom, "Dans la liste des actions, Appuyer-pour-rendre-muet"),
                Bouton("C'est fait", true, delegate { Aller(2); }));
        }

        FrameworkElement Enregistrer()
        {
            string touche = moteur.Touche.Nom, autre = AutreTouche().Nom;
            return Pile(
                Allure.Texte("Sur cette ligne, clique sur le bouton entouré, puis ne touche à rien. Il s'appelle « Modifier » si une touche y est déjà.", 15.5, Encre.Gris),
                new Croquis(Dessin.Enregistrer, 90, 3, touche, "Le bouton Enregistrer le raccourci, puis " + touche + " qui s'écrit tout seul"),
                Fort(touche + " s'écrit tout seul en une seconde : Chut tape la touche pour toi."),
                Bouton(touche + " est écrit", true, delegate { Aller(3); }),
                Lien("Utiliser " + autre + " à la place" + (autre == "F12" ? "" : ", elle ne gêne aucune appli"), delegate { ChangerTouche(); Aller(2); }));
        }

        FrameworkElement Tester(bool echec)
        {
            direct = Fort("");
            direct.MinHeight = 48; // une ou deux lignes selon l'état : la suite ne bouge pas
            boutonTest = Bouton(echec ? "Refaire le test" : "Lancer le test", true, LancerTest);
            if (echec)
            {
                veille.Start();
                return Pile(
                    Fort("Discord ne s'est pas coupé. Vérifie ces 3 points."),
                    Point("Ses paramètres sont fermés. Ouverts sur la page des raccourcis, ils les bloquent tous."),
                    Point("La ligne « Appuyer-pour-rendre-muet » affiche exactement " + moteur.Touche.Nom + ", et elle est activée."),
                    Point("Dans Voix et vidéo, tu es en « Détection de la voix », pas en « Appuyer pour parler »."),
                    direct, boutonTest, Bouton("Recommencer", false, Proposer),
                    Journal.Chemin == null ? null : Lien("Ouvrir le journal de Chut", delegate { Ouvrir(Journal.Chemin); }));
            }
            return Pile(
                Allure.Texte("Ferme les paramètres de Discord, puis va dans un salon vocal, micro ouvert. Pendant le test, son micro doit devenir rouge.", 15.5, Encre.Gris),
                new Croquis(Dessin.MicroCoupe, 122, 1, moteur.Touche.Nom, "En bas à gauche de Discord, l'icône du micro est rouge et barrée"),
                direct, boutonTest);
        }

        FrameworkElement Demander()
        {
            return Pile(
                Fort("Le micro de Discord est devenu rouge pendant " + DureeTest + " secondes ?"),
                new Croquis(Dessin.MicroCoupe, 122, 1, moteur.Touche.Nom, "En bas à gauche de Discord, l'icône du micro est rouge et barrée"),
                Bouton("Oui, il s'est coupé", true, Reussir), Bouton("Non, rien", false, Echouer));
        }

        // ---- Actions ----

        void OuvrirDiscord()
        {
            if (!Ouvrir(PageRaccourcis)) MessageBox.Show(this, "Discord ne s'est pas ouvert tout seul. Ouvre-le, puis va dans Paramètres > Système > Raccourcis clavier personnalisés.", "Chut");
        }

        static bool Ouvrir(string cible)
        {
            try { using (Process.Start(cible)) return true; }
            catch (Win32Exception) { return false; }
            catch (FileNotFoundException) { return false; }
        }

        void Frapper()
        {
            // Guide oublié sur cette étape : on arrête de taper, sinon Discord couperait par à-coups.
            if (++frappes > FrappesMax) { Aller(1); return; }
            moteur.Frapper();
        }

        void LancerTest()
        {
            // Déjà muet à la main : le test dirait « coupé » sans rien prouver.
            if (decompte.IsEnabled || moteur.BoutonMuet == true) return;
            veille.Stop(); // pendant le test, l'état de Discord n'apprend plus rien
            reste = DureeTest;
            boutonTest.Content = "Regarde Discord… " + reste;
            moteur.CouperPendant(DureeTest * 1000);
            decompte.Start();
        }

        // Discord montre lui-même s'il s'est coupé. On ne demande que si son bouton est introuvable ou caché.
        void Conclure()
        {
            Arreter();
            if (moteur.Constat == Constat.Coupe) Reussir();
            else if (moteur.Constat == Constat.PasCoupe) Echouer();
            else Ouvrir(3, Demander());
        }

        void Reussir()
        {
            Reglages.DiscordRegle = true;
            fini();
            Close();
        }

        void Echouer()
        {
            carteAuto.Visibility = Visibility.Collapsed;
            carteEtapes.Visibility = Visibility.Visible;
            var contenu = Tester(true);
            MontrerVocal();
            Ouvrir(3, contenu);
        }

        Touche AutreTouche() { return moteur.Touche == Touche.F24 ? Touche.F12 : Touche.F24; }

        void ChangerTouche()
        {
            moteur.Touche = AutreTouche();
            Reglages.Touche = moteur.Touche;
            Reglages.DiscordRegle = false; // Discord attend encore l'ancienne touche
        }

        void MontrerVocal()
        {
            moteur.RegarderBouton();
            bool vocal = moteur.DiscordEnVocal, muet = moteur.BoutonMuet == true;
            direct.Text = Allure.Insecable(!vocal ? "Discord n'utilise pas ton micro : rejoins un salon vocal." : muet ? "Ton micro est déjà coupé dans Discord : rouvre-le." : "Discord utilise ton micro : tu peux tester.");
            direct.Foreground = Encre.Pinceau(vocal && !muet ? Encre.Vert : Encre.Jaune);
        }

        // ---- Mise en page ----

        static StackPanel Pile(params FrameworkElement[] elements)
        {
            var p = new StackPanel { Width = Contenu, Margin = new Thickness(0, 2, 0, 20) };
            foreach (var e in elements) if (e != null) { if (e.Margin == new Thickness(0)) e.Margin = new Thickness(0, 0, 0, 14); p.Children.Add(e); }
            // Le texte de la première ligne ne doit pas passer sous le grand numéro.
            var premier = (FrameworkElement)p.Children[0];
            premier.HorizontalAlignment = HorizontalAlignment.Left;
            premier.Width = Contenu - 104;
            premier.MinHeight = 64;
            return p;
        }

        static TextBlock Fort(string texte)
        {
            var t = Allure.Texte(texte, 15.5, Encre.Papier);
            t.FontWeight = FontWeights.Medium;
            return t;
        }

        static FrameworkElement Point(string texte, double apres = 9)
        {
            var g = new DockPanel { Margin = new Thickness(0, 0, 0, apres) };
            var rond = new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(3.5), Background = Encre.Pinceau(Encre.Jaune), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 8, 11, 0) };
            DockPanel.SetDock(rond, Dock.Left);
            g.Children.Add(rond);
            g.Children.Add(Allure.Texte(texte, 14.5, Encre.Gris));
            return g;
        }

        static Pilule Bouton(string texte, bool principal, Action action)
        {
            var p = new Pilule(texte, 48) { Margin = new Thickness(0, 0, 0, 8), IsDefault = principal };
            if (principal) p.Pleine(Encre.Bleu);
            p.Click += delegate { action(); };
            return p;
        }

        static FrameworkElement Lien(string texte, Action action)
        {
            var l = new Hyperlink(new Run(texte)) { Foreground = Encre.Pinceau(Encre.Gris), TextDecorations = null };
            l.MouseEnter += delegate { l.Foreground = Brushes.White; };
            l.MouseLeave += delegate { l.Foreground = Encre.Pinceau(Encre.Gris); };
            l.Click += delegate { action(); };
            return new TextBlock(l) { FontSize = 13.5, Margin = new Thickness(0, 5, 0, 2), HorizontalAlignment = HorizontalAlignment.Center };
        }
    }

    /// <summary>L'avancée du réglage automatique : une ligne par étape, avec un rond qui passe au jaune puis au vert.</summary>
    class Avancee : StackPanel
    {
        readonly Border[] ronds;
        readonly TextBlock[] textes;

        public Avancee(params string[] noms)
        {
            ronds = new Border[noms.Length];
            textes = new TextBlock[noms.Length];
            for (int i = 0; i < noms.Length; i++)
            {
                var ligne = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
                ligne.Children.Add(ronds[i] = new Border { Width = 12, Height = 12, CornerRadius = new CornerRadius(6), Margin = new Thickness(2, 0, 14, 6), VerticalAlignment = VerticalAlignment.Center });
                ligne.Children.Add(textes[i] = Allure.Texte(noms[i], 17, Encre.Gris));
                Children.Add(ligne);
            }
            Aller(0);
        }

        public void Aller(int n)
        {
            for (int i = 0; i < ronds.Length; i++)
            {
                ronds[i].Background = Encre.Pinceau(i < n ? Encre.Vert : i == n ? Encre.Jaune : Encre.Eteint);
                textes[i].Foreground = Encre.Pinceau(i == n ? Encre.Papier : Encre.Gris);
            }
        }
    }

    /// <summary>Une étape : son nom en grand, et son contenu qui se déplie dessous.</summary>
    class Etape : StackPanel
    {
        public const double Hauteur = 62;

        readonly Border corps = new Border { ClipToBounds = true, Height = 0 };

        public Etape(string nom, bool filet, Action<int> aller, int rang)
        {
            var titre = new Pilule("", Hauteur) { HorizontalContentAlignment = HorizontalAlignment.Left };
            var texte = new TextBlock { Text = nom.ToUpper(), FontSize = 33, FontWeight = FontWeights.Medium, Margin = new Thickness(20, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
            // Toute la ligne se clique, mais seul le nom se voit.
            var ligne = new Grid { Height = Hauteur, Background = Brushes.Transparent, Cursor = System.Windows.Input.Cursors.Hand };
            ligne.Children.Add(texte);
            ligne.MouseLeftButtonDown += delegate(object s, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; if (corps.Child == null) aller(rang); };
            Children.Add(ligne);
            Children.Add(corps);
            if (filet) Children.Add(new Border { Height = 1.2, Background = Encre.Pinceau(Encre.Filet) });
        }

        public void Ouvrir(FrameworkElement contenu)
        {
            bool dejaOuvert = corps.Child != null;
            corps.Child = contenu;
            contenu.Measure(new Size(440, double.PositiveInfinity));
            Deplier(contenu.DesiredSize.Height);
            if (Allure.Anime && !dejaOuvert) contenu.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320)) { BeginTime = TimeSpan.FromMilliseconds(110) });
        }

        public void Fermer()
        {
            if (corps.Child == null) return;
            var ancien = corps.Child;
            Deplier(0);
            ancien.BeginAnimation(OpacityProperty, new DoubleAnimation(0, TimeSpan.FromMilliseconds(Allure.Anime ? 140 : 0)));
            corps.Child = null;
        }

        void Deplier(double hauteur) { Allure.Animer(corps, HeightProperty, hauteur, 420, 0, new CubicEase { EasingMode = EasingMode.EaseOut }); }
    }

    /// <summary>Un croquis de Discord sur une carte à points, animé s'il a plusieurs temps.</summary>
    class Croquis : Border
    {
        const double Largeur = 398;

        public Croquis(Dessin.Trace trace, int hauteur, int temps, string touche, string description)
        {
            var images = new ImageSource[temps];
            for (int i = 0; i < temps; i++) images[i] = Allure.Image(Dessin.Croquis(trace, hauteur, touche, i, 2));
            var image = new Image { Source = images[0], Width = Largeur, Height = hauteur * Largeur / Dessin.LargeurCroquis };
            RenderOptions.SetBitmapScalingMode(image, BitmapScalingMode.HighQuality);
            System.Windows.Automation.AutomationProperties.SetName(image, description);
            Child = image;
            if (temps < 2) return;
            int temp = 0;
            var animation = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1300) };
            animation.Tick += delegate { image.Source = images[temp = (temp + 1) % temps]; };
            Loaded += delegate { animation.Start(); };
            Unloaded += delegate { animation.Stop(); };
        }
    }
}
