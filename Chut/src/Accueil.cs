// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Chut
{
    enum Page { Etat, Applis, Reglages }

    /// <summary>La fenêtre de Chut : l'état en grand avec le ruban et la dernière heure, la liste des applis, les réglages.</summary>
    class Accueil : FenetreNue
    {
        const double Marge = 32;

        // L'invitation vers le serveur. signer.ps1 la met aussi dans l'annonce, et lien.ps1 peut l'y changer sans nouvelle version.
        const string Invitation = "https://discord.gg/VgssaYAhF6";
        const string LogoDiscord = "M20.317 4.3698a19.7913 19.7913 0 0 0-4.8851-1.5152.0741.0741 0 0 0-.0785.0371c-.211.3753-.4447.8648-.6083 1.2495-1.8447-.2762-3.68-.2762-5.4868 0-.1636-.3933-.4058-.8742-.6177-1.2495a.077.077 0 0 0-.0785-.037 19.7363 19.7363 0 0 0-4.8852 1.515.0699.0699 0 0 0-.0321.0277C.5334 9.0458-.319 13.5799.0992 18.0578a.0824.0824 0 0 0 .0312.0561c2.0528 1.5076 4.0413 2.4228 5.9929 3.0294a.0777.0777 0 0 0 .0842-.0276c.4616-.6304.8731-1.2952 1.226-1.9942a.076.076 0 0 0-.0416-.1057c-.6528-.2476-1.2743-.5495-1.8722-.8923a.077.077 0 0 1-.0076-.1277c.1258-.0943.2517-.1923.3718-.2914a.0743.0743 0 0 1 .0776-.0105c3.9278 1.7933 8.18 1.7933 12.0614 0a.0739.0739 0 0 1 .0785.0095c.1202.099.246.1981.3728.2924a.077.077 0 0 1-.0066.1276 12.2986 12.2986 0 0 1-1.873.8914.0766.0766 0 0 0-.0407.1067c.3604.698.7719 1.3628 1.225 1.9932a.076.076 0 0 0 .0842.0286c1.961-.6067 3.9495-1.5219 6.0023-3.0294a.077.077 0 0 0 .0313-.0552c.5004-5.177-.8382-9.6739-3.5485-13.6604a.061.061 0 0 0-.0312-.0286zM8.02 15.3312c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9555-2.4189 2.157-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.9555 2.4189-2.1569 2.4189zm7.9748 0c-1.1825 0-2.1569-1.0857-2.1569-2.419 0-1.3332.9554-2.4189 2.1569-2.4189 1.2108 0 2.1757 1.0952 2.1568 2.419 0 1.3332-.946 2.4189-2.1568 2.4189z";

        readonly Moteur moteur;
        readonly Action regler;
        readonly MiseAJour maj;
        readonly Ruban ruban = new Ruban();
        readonly TranslateTransform glisseRuban = new TranslateTransform();
        readonly GrandTitre titre = new GrandTitre(82), titreApplis = new GrandTitre(60), titreReglages = new GrandTitre(60);
        readonly TextBlock detail = Allure.Texte("", 17, Encre.Gris);
        readonly Pilule contexte = new Pilule("", 34), ongletApplis = new Pilule("Applis", 46), ongletReglages = new Pilule("Réglages", 46), reglage = new Pilule("Régler Discord", 46), nouveaute = new Pilule("Mettre à jour", 46), seulMicro = new Pilule("Micro", 40), aussiCasque = new Pilule("Micro et casque", 40);
        readonly Pilule pause;
        readonly Regle regle = new Regle();
        readonly Grid pageEtat = new Grid(), pageApplis = new Grid { Visibility = Visibility.Collapsed }, pageReglages = new Grid { Visibility = Visibility.Collapsed };
        readonly StackPanel lignes = new StackPanel(), lignesReglages = new StackPanel();
        string dernierEtat;
        readonly DispatcherTimer veille = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
        string signatureApplis, signatureReglages, dernierDetail = "";
        Page page;

        /// <param name="regler">Ouvre le guide de réglage de Discord.</param>
        /// <param name="maj">Null dans les essais qui ne parlent pas de mises à jour.</param>
        public Accueil(Moteur moteur, Action regler, MiseAJour maj = null)
        {
            this.maj = maj;
            this.moteur = moteur;
            this.regler = regler;
            Width = 1000;
            Height = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            pause = Rond("M0,0 V14 M8,0 V14", 46, Encre.Jaune, Encre.Fond, "Mettre Chut en pause", delegate { moteur.Actif = !moteur.Actif; Actualiser(); });
            contexte.IsHitTestVisible = contexte.Focusable = false;
            contexte.HorizontalAlignment = HorizontalAlignment.Left;
            contexte.VerticalAlignment = VerticalAlignment.Top;

            var fond = new Grid();
            ruban.RenderTransform = glisseRuban;
            fond.Children.Add(ruban);
            fond.Children.Add(PageEtat());
            fond.Children.Add(PageListe(pageApplis, titreApplis, "En automatique, une appli coupe Discord 5 minutes au plus. Les jeux, les enregistreurs et les appels sont ignorés.", lignes));
            fond.Children.Add(PageListe(pageReglages, titreReglages, "Tu utilises Chut " + MiseAJour.Actuelle + ". Tes choix sont gardés dès que tu cliques.", lignesReglages));
            fond.Children.Add(Barre());
            Content = fond;

            veille.Tick += delegate { Actualiser(); };
            Loaded += delegate { Actualiser(); veille.Start(); };
            Closed += delegate { veille.Stop(); };
            StateChanged += delegate { ruban.EnPause = WindowState == WindowState.Minimized; };
        }

        public Ruban Ruban { get { return ruban; } }

        UIElement Barre()
        {
            var barre = new Grid { Height = 92, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(Marge, 0, 20, 0) };
            var gauche = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Left };
            gauche.Children.Add(Enseigne());
            gauche.Children.Add(RondDiscord());
            barre.Children.Add(gauche);
            var boutons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            ongletApplis.Click += delegate { Aller(page == Page.Applis ? Page.Etat : Page.Applis); };
            ongletReglages.Click += delegate { Aller(page == Page.Reglages ? Page.Etat : Page.Reglages); };
            reglage.Click += delegate { regler(); };
            // Par-dessus le ruban, un bouton au trait serait illisible : on lui donne le fond de la fenêtre.
            ongletApplis.Background = ongletReglages.Background = Encre.Pinceau(Encre.Fond);
            reglage.Pleine(Encre.Magenta);
            nouveaute.Pleine(Encre.Bleu);
            nouveaute.Visibility = Visibility.Collapsed;
#if STORE
            nouveaute.Content = Allure.Insecable("Enlever l'ancien Chut");
            nouveaute.ToolTip = "La version téléchargée avant le Store est encore installée : les deux se gêneraient.";
            nouveaute.Click += delegate { OuvrirAdresse("ms-settings:appsfeatures"); };
#else
            nouveaute.Click += delegate { if (maj != null) maj.Installer(); };
#endif
            foreach (var b in new UIElement[] { reglage, nouveaute, ongletApplis, ongletReglages, pause })
            {
                ((FrameworkElement)b).Margin = new Thickness(0, 0, 8, 0);
                boutons.Children.Add(b);
            }
            var reduire = Rond("M0,0 H11", 34, Encre.Fond, Encre.Papier, "Réduire", delegate { WindowState = WindowState.Minimized; });
            var fermer = Rond("M0,0 L10,10 M10,0 L0,10", 34, Encre.Fond, Encre.Papier, "Fermer la fenêtre, Chut reste actif", Close);
            reduire.Margin = new Thickness(6, 0, 4, 0);
            boutons.Children.Add(reduire);
            boutons.Children.Add(fermer);
            barre.Children.Add(boutons);
            return barre;
        }

        string AdresseDiscord { get { return (maj == null ? null : maj.Invitation) ?? Invitation; } }

        /// <summary>Le logo de Discord dans un rond : ouvre l'invitation du serveur.</summary>
        Pilule RondDiscord()
        {
            var b = Rond(LogoDiscord, 46, Encre.Fond, Encre.Papier, "Rejoindre le Discord", delegate
            {
                OuvrirAdresse(AdresseDiscord);
            });
            var logo = (Path)b.Content;
            logo.Fill = logo.Stroke;
            logo.Stroke = null;
            logo.Stretch = Stretch.Uniform;
            logo.Width = 23;
            b.AuTrait();
            b.Margin = new Thickness(16, 0, 0, 0);
            b.VerticalAlignment = VerticalAlignment.Center;
            return b;
        }

        static void OuvrirAdresse(string adresse)
        {
            try { using (System.Diagnostics.Process.Start(adresse)) { } }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show("Windows n'a pas pu ouvrir cette adresse : " + adresse, "Chut"); }
        }

        UIElement PageEtat()
        {
            contexte.Margin = new Thickness(Marge, 158, 0, 0);
            titre.Margin = new Thickness(Marge - 4, 132, 0, 0);
            titre.VerticalAlignment = VerticalAlignment.Top;
            detail.Width = 430;
            detail.Margin = new Thickness(Marge, 326, 0, 0);
            detail.HorizontalAlignment = HorizontalAlignment.Left;
            detail.VerticalAlignment = VerticalAlignment.Top;

            var heure = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(Marge, 0, 0, 30) };
            heure.Children.Add(new TextBlock { Text = "Tes dictées de la dernière heure", FontSize = 13.5, Foreground = Encre.Pinceau(Encre.Gris), Margin = new Thickness(0, 0, 0, 4) });
            heure.Children.Add(regle);

            var coupure = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 0, 28, 30) };
            coupure.Children.Add(new TextBlock { Text = "Quand tu dictes, couper", FontSize = 13.5, Foreground = Encre.Pinceau(Encre.Gris), Margin = new Thickness(2, 0, 0, 10) });
            var choix = new StackPanel { Orientation = Orientation.Horizontal };
            seulMicro.Margin = new Thickness(0, 0, 6, 0);
            seulMicro.ToolTip = "Tu continues d'entendre Discord pendant que tu dictes.";
            aussiCasque.ToolTip = "Tu n'entends plus Discord non plus pendant que tu dictes.";
            seulMicro.Click += delegate { Reglages.Casque = false; Actualiser(); };
            aussiCasque.Click += delegate { Reglages.Casque = true; Actualiser(); };
            choix.Children.Add(seulMicro);
            choix.Children.Add(aussiCasque);
            coupure.Children.Add(choix);

            foreach (var e in new UIElement[] { titre, contexte, detail, heure, coupure }) pageEtat.Children.Add(e);
            return pageEtat;
        }

        /// <summary>Un grand titre, une phrase d'aide, et des lignes.</summary>
        static UIElement PageListe(Grid page, GrandTitre titre, string texte, StackPanel lignes)
        {
            titre.Margin = new Thickness(Marge - 2, 112, 0, 0);
            titre.VerticalAlignment = VerticalAlignment.Top;
            var aide = Allure.Texte(texte, 15, Encre.Gris);
            aide.Width = 400;
            aide.HorizontalAlignment = HorizontalAlignment.Right;
            aide.VerticalAlignment = VerticalAlignment.Top;
            aide.Margin = new Thickness(0, 116, 32, 0);

            // Un seul grand coin rond, et le cadre qui file jusqu'au bord : comme une feuille qui dépasse.
            var liste = new ScrollViewer { Content = lignes, VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Focusable = false };
            var cadre = new Border { Margin = new Thickness(Marge, 206, 0, 0), BorderBrush = Encre.Pinceau(Encre.Filet), BorderThickness = new Thickness(1.2, 1.2, 0, 0), CornerRadius = new CornerRadius(26, 0, 0, 0), Child = liste };
            page.Children.Add(titre);
            page.Children.Add(aide);
            page.Children.Add(cadre);
            return page;
        }

        public void Aller(Page vers)
        {
            if (vers == page) return;
            page = vers;
            ongletApplis.Content = page == Page.Applis ? "Accueil" : "Applis";
            ongletReglages.Content = page == Page.Reglages ? "Accueil" : "Réglages";
            pageEtat.Visibility = page == Page.Etat ? Visibility.Visible : Visibility.Collapsed;
            pageApplis.Visibility = page == Page.Applis ? Visibility.Visible : Visibility.Collapsed;
            pageReglages.Visibility = page == Page.Reglages ? Visibility.Visible : Visibility.Collapsed;
            signatureApplis = signatureReglages = null; // les lignes entrent de nouveau en glissant
            if (page == Page.Applis) { titreApplis.Children.Clear(); titreApplis.Dire(new[] { "Tes applis" }, new double[] { 0 }); }
            if (page == Page.Reglages) { titreReglages.Children.Clear(); titreReglages.Dire(new[] { "Réglages" }, new double[] { 0 }); }
            // Le ruban s'écarte pour laisser la place à la liste.
            Allure.Animer(glisseRuban, TranslateTransform.XProperty, page == Page.Etat ? 0 : 520, 700, 0, Allure.Pose);
            Actualiser();
        }

        public void Actualiser()
        {
            var etat = moteur.EtatActuel;
            string appli = moteur.AppliActuelle;
            bool vocal = moteur.DiscordEnVocal;
            if (page == Page.Applis) ActualiserApplis();
            if (page == Page.Reglages) ActualiserReglages();

#if STORE
            nouveaute.Visibility = Paquet.AncienPresent ? Visibility.Visible : Visibility.Collapsed;
#else
            // Une version attend que la fenêtre se ferme : autant le dire, et proposer de ne pas attendre.
            var etape = maj == null ? EtapeMaj.JamaisCherche : maj.Etape;
            nouveaute.Visibility = etape == EtapeMaj.Prete || etape == EtapeMaj.Installe ? Visibility.Visible : Visibility.Collapsed;
            nouveaute.Content = etape == EtapeMaj.Installe ? "Installation…" : "Mettre à jour";
            nouveaute.IsEnabled = etape != EtapeMaj.Installe;
#endif

            // Rien n'a bougé : on ne redessine rien. La règle des dictées, elle, avance toutes les deux secondes.
            string vu = string.Join("|", new object[] { etat, appli, vocal, moteur.Constat, moteur.Raison, moteur.Touche.Nom, moteur.Actif, moteur.RaccourciMuet, Reglages.DiscordRegle, Reglages.Casque, Environment.TickCount / 2000 });
            if (vu == dernierEtat) return;
            dernierEtat = vu;
            ruban.Eteint = etat == Etat.Coupe || etat == Etat.EnPause || etat == Etat.ResteCoupe || (etat == Etat.Ouvert && !vocal);
            MascotteParle = !ruban.Eteint;

            string haut, bas, texte, pilule;
            Color couleur = Encre.Bleu;
            switch (etat)
            {
                case Etat.Coupe:
                    haut = "Discord"; bas = "est coupé"; couleur = Encre.Magenta; pilule = appli ?? "Test";
                    texte = (appli ?? "Le test") + " écoute. Sur Discord, personne ne t'entend" + (Reglages.Casque && appli != null ? ", et tu n'entends personne." : ".") + (moteur.Constat == Constat.Coupe ? " Vérifié sur son bouton micro." : "");
                    break;
                case Etat.PasCoupe:
                    haut = "On t'entend"; bas = "encore"; couleur = Encre.Jaune; pilule = appli ?? "Test";
                    texte = "Discord n'est pas coupé : " + moteur.Raison + ".";
                    break;
                case Etat.ResteCoupe:
                    haut = "Toujours"; bas = "coupé"; couleur = Encre.Jaune; pilule = "À vérifier";
                    texte = "Ton micro Discord ne s'est pas rouvert. Clique sur son icône, en bas à gauche de Discord.";
                    break;
                case Etat.EnPause:
                    haut = "Chut"; bas = "est en pause"; pilule = "En pause"; couleur = Encre.Jaune;
                    texte = "Discord ne se coupe plus quand tu dictes. Le bouton jaune relance Chut.";
                    break;
                case Etat.MicroIllisible:
                    haut = "Micro"; bas = "introuvable"; pilule = "À vérifier"; couleur = Encre.Jaune;
                    texte = "Windows ne dit pas à Chut quelles applis utilisent ton micro. Rebranche-le, ou redémarre Windows.";
                    break;
                default:
                    haut = vocal ? "Discord" : "Rien"; bas = vocal ? "t'entend" : "à couper"; pilule = vocal ? "En vocal" : "Hors vocal"; if (!vocal) couleur = Colors.Transparent;
                    texte = vocal ? "Dicte dans n'importe quelle appli : ton micro Discord se coupe tout seul, puis se rouvre." : "Rejoins un salon vocal sur Discord. Dès que tu dicteras ailleurs, ton micro s'y coupera.";
                    break;
            }

            if (couleur.A == 0) contexte.AuTrait(); else contexte.Pleine(couleur);
            contexte.Content = pilule.Length > 24 ? pilule.Substring(0, 23) + "…" : pilule;
            titre.DireApres(contexte, Marge, haut, bas);
            if (texte != dernierDetail)
            {
                dernierDetail = texte;
                detail.Text = Allure.Insecable(texte);
                detail.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(Allure.Anime ? 450 : 0)) { BeginTime = TimeSpan.FromMilliseconds(Allure.Anime ? 180 : 0) });
            }

            reglage.Visibility = Reglages.DiscordRegle && !moteur.RaccourciMuet ? Visibility.Collapsed : Visibility.Visible;
            seulMicro.Cocher(!Reglages.Casque);
            aussiCasque.Cocher(Reglages.Casque);
            pause.ToolTip = moteur.Actif ? "Mettre Chut en pause" : "Relancer Chut";
            ((Path)pause.Content).Data = Geometry.Parse(moteur.Actif ? "M0,0 V14 M8,0 V14" : "M0,0 L11,7 L0,14 Z");
            regle.Montrer(moteur.Historique());
        }

        // ---- Les listes ----

        void ActualiserApplis()
        {
            var vues = moteur.ApplisVues();
            string signature = "";
            foreach (var v in vues) signature += v.Cle + v.Choix + v.Automatique + "|";
            // Refaire une ligne sous la souris ferait perdre le clic : seulement si quelque chose a changé.
            if (signature == signatureApplis) return;
            bool premiere = signatureApplis == null;
            signatureApplis = signature;
            lignes.Children.Clear();
            if (vues.Count == 0)
            {
                var vide = Allure.Texte("Dicte une fois dans une appli : elle apparaîtra ici.", 19, Encre.Gris);
                vide.Margin = new Thickness(26, 30, 26, 0);
                lignes.Children.Add(vide);
            }
            int i = 0;
            foreach (var v in vues) lignes.Children.Add(Ligne(v, premiere ? i++ : -1));
        }

        UIElement Ligne(AppliVue v, int rang)
        {
            string etat = v.Choix == true ? "Coupe toujours Discord" : v.Choix == false ? "Ne coupe jamais Discord" : v.Automatique == null ? "Pas utilisée depuis le lancement" : char.ToUpper(v.Automatique[0]) + v.Automatique.Substring(1);
            return Ligne(v.Nom, etat, rang, Choix(v, "Automatique", null, Encre.Bleu), Choix(v, "Toujours", true, Encre.Magenta), Choix(v, "Jamais", false, Encre.Jaune));
        }

        /// <param name="rang">Place dans l'entrée en cascade, ou -1 pour apparaître sans bouger.</param>
        static UIElement Ligne(string nom, string texte, int rang, params Pilule[] boutons)
        {
            var ligne = new Grid { Height = 84 };
            var noms = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(26, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Left };
            noms.Children.Add(new TextBlock { Text = nom, FontSize = 25, FontWeight = FontWeights.Medium, MaxWidth = 430, TextTrimming = TextTrimming.CharacterEllipsis });
            noms.Children.Add(new TextBlock { Text = Allure.Insecable(texte), FontSize = 14, Foreground = Encre.Pinceau(Encre.Gris), Margin = new Thickness(1, 3, 0, 0), MaxWidth = 540, TextTrimming = TextTrimming.CharacterEllipsis });

            var choix = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 26, 0) };
            foreach (var b in boutons) { b.Margin = new Thickness(6, 0, 0, 0); choix.Children.Add(b); }

            ligne.Children.Add(noms);
            ligne.Children.Add(choix);
            ligne.Children.Add(new Border { Height = 1.2, VerticalAlignment = VerticalAlignment.Bottom, Background = Encre.Pinceau(Encre.Filet) });
            if (rang < 0 || !Allure.Anime) return ligne;

            var glisse = new TranslateTransform(0, 84);
            noms.RenderTransform = choix.RenderTransform = glisse;
            ligne.ClipToBounds = true;
            Allure.Animer(glisse, TranslateTransform.YProperty, 0, 560, 90 + 55 * Math.Min(rang, 8), Allure.Pose);
            return ligne;
        }

        void ActualiserReglages()
        {
            var etape = maj == null ? EtapeMaj.JamaisCherche : maj.Etape;
            var annonce = maj == null ? null : maj.Annonce;
            bool aRegler = !Reglages.DiscordRegle || moteur.RaccourciMuet, prete = etape == EtapeMaj.Prete && annonce != null;
            string suivi = TexteMaj(etape, annonce);
            string signature = string.Join("|", new object[] { Reglages.Pastille, Reglages.MajAuto, moteur.Touche.Nom, aRegler, prete, suivi });
            if (signature == signatureReglages) return;
            int rang = signatureReglages == null ? 0 : -3;
            signatureReglages = signature;
            lignesReglages.Children.Clear();
            lignesReglages.Children.Add(Ligne("Pastille", "Le signal en haut de l'écran quand Discord se coupe.", rang++,
                Bouton("Affichée", Reglages.Pastille, delegate { Reglages.Pastille = true; }),
                Bouton("Cachée", !Reglages.Pastille, delegate { Reglages.Pastille = false; })));
            var refaire = Bouton(Reglages.DiscordRegle ? "Refaire le réglage" : "Régler Discord", false, regler);
            if (aRegler) refaire.Pleine(Encre.Magenta);
            lignesReglages.Children.Add(Ligne("Raccourci Discord", moteur.RaccourciMuet ? "La dernière fois, Discord n'a pas réagi à " + moteur.Touche.Nom + "." : Reglages.DiscordRegle ? "C'est réglé, avec la touche " + moteur.Touche.Nom + "." : "Pas encore réglé : Discord ne peut pas se couper.", rang++, refaire));
#if STORE
            lignesReglages.Children.Add(Ligne("Au démarrage", "Choisis si Chut se lance avec Windows. Il le fait sans rien ouvrir.", rang++, Bouton("Changer", false, delegate { OuvrirAdresse("ms-settings:startupapps"); })));
            lignesReglages.Children.Add(Ligne("Mises à jour", "Le Microsoft Store s'en occupe.", rang++, Bouton("Ouvrir le Store", false, delegate { OuvrirAdresse("ms-windows-store://downloadsandupdates"); })));
#else
            var agir = Bouton(prete ? "Installer" : "Chercher", false, delegate { if (maj == null) return; if (prete) maj.Installer(); else maj.Chercher(); });
            if (prete) agir.Pleine(Encre.Magenta);
            lignesReglages.Children.Add(Ligne("Mises à jour", suivi, rang++, agir,
                Bouton("Automatiques", Reglages.MajAuto, delegate { Reglages.MajAuto = true; if (maj != null) maj.Chercher(); }),
                Bouton("À la main", !Reglages.MajAuto, delegate { Reglages.MajAuto = false; })));
#endif
        }

        string TexteMaj(EtapeMaj etape, Annonce a)
        {
            string v = a == null ? "" : a.Version.ToString();
            switch (etape)
            {
                case EtapeMaj.Cherche: return "Recherche en cours…";
                case EtapeMaj.AJour: return "Tu as la dernière version, vérifié à " + maj.Verifiee.Value.ToString("HH:mm") + ".";
                case EtapeMaj.Prete: return "La version " + v + " est prête" + (a.Notes.Count > 0 ? " : " + a.Notes[0] : ".");
                case EtapeMaj.Installe: return "Installation de la version " + v + "…";
                case EtapeMaj.HorsLigne: return "Pas de réponse pour l'instant. Chut réessaiera.";
                case EtapeMaj.Refusee: return "Version refusée : sa signature n'est pas la bonne.";
                case EtapeMaj.Ratee: return "L'installation a raté. Ta version marche toujours.";
                default: return "Chut cherche tout seul, toutes les heures.";
            }
        }

        Pilule Bouton(string texte, bool coche, Action action)
        {
            var p = new Pilule(texte, 38);
            if (coche) p.Pleine(Encre.Bleu);
            p.Click += delegate { action(); Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Actualiser)); };
            return p;
        }

        Pilule Choix(AppliVue v, string texte, bool? valeur, Color couleur)
        {
            var p = new Pilule(texte, 38);
            if (v.Choix == valeur) p.Pleine(couleur);
            p.Click += delegate { moteur.ChoisirAppli(v.Cle, valeur); Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(Actualiser)); };
            return p;
        }
    }
}
