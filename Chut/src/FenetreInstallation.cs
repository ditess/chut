// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Diagnostics;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Chut
{
    /// <summary>
    /// La fenêtre d'installation. Le ruban commence éteint et se colore de bas en haut pendant que Chut s'installe :
    /// c'est la barre de progression.
    /// </summary>
    class FenetreInstallation : FenetreNue
    {
        const double Marge = 32;
        const double DureeRuban = 2.4; // en secondes ; l'installation en prend moins d'une

        readonly Ruban ruban = new Ruban();
        readonly GrandTitre titre = new GrandTitre(82);
        readonly Pilule contexte = new Pilule("", 34);
        readonly TextBlock detail = Allure.Texte("", 17, Encre.Gris);
        readonly StackPanel actions = new StackPanel { Orientation = Orientation.Horizontal };
        readonly StackPanel demarrage = new StackPanel();
        readonly Pilule demarrageOui = new Pilule("Oui", 40), demarrageNon = new Pilule("Non", 40);
        readonly StackPanel bas = new StackPanel { Orientation = Orientation.Horizontal };
        bool auDemarrage, occupe;

        /// <summary>Chut vient d'être désinstallé.</summary>
        public bool Parti { get; private set; }

        public FenetreInstallation(bool desinstaller)
        {
            Title = desinstaller ? "Désinstaller Chut" : "Installer Chut";
            Width = 1000;
            Height = 640;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ruban.Duree = DureeRuban;

            contexte.IsHitTestVisible = contexte.Focusable = false;
            Placer(contexte, Marge, 158);
            Placer(titre, Marge - 4, 132);
            detail.Width = 430;
            Placer(detail, Marge, 326);
            Placer(actions, Marge, 424);

            demarrage.Children.Add(new TextBlock { Text = "Lancer Chut avec Windows", FontSize = 13.5, Foreground = Encre.Pinceau(Encre.Gris), Margin = new Thickness(2, 0, 0, 10) });
            var choix = new StackPanel { Orientation = Orientation.Horizontal };
            demarrageOui.Margin = new Thickness(0, 0, 6, 0);
            demarrageOui.Click += delegate { ChoisirDemarrage(true); };
            demarrageNon.Click += delegate { ChoisirDemarrage(false); };
            choix.Children.Add(demarrageOui);
            choix.Children.Add(demarrageNon);
            demarrage.Children.Add(choix);
            demarrage.HorizontalAlignment = HorizontalAlignment.Right;
            demarrage.VerticalAlignment = VerticalAlignment.Bottom;
            demarrage.Margin = new Thickness(0, 0, 28, 30);

            bas.VerticalAlignment = VerticalAlignment.Bottom;
            bas.HorizontalAlignment = HorizontalAlignment.Left;
            bas.Margin = new Thickness(Marge, 0, 0, 34);
            bas.Children.Add(new TextBlock { Text = Allure.Insecable("Gratuit, sans droits administrateur. En installant, tu acceptes"), FontSize = 13.5, Foreground = Encre.Pinceau(Encre.Gris) });
            var licence = new TextBlock { Text = "la licence", FontSize = 13.5, Foreground = Encre.Pinceau(Encre.Papier), TextDecorations = TextDecorations.Underline, Cursor = System.Windows.Input.Cursors.Hand, Margin = new Thickness(4, 0, 0, 0) };
            licence.MouseLeftButtonUp += delegate { Ouvrir(Installation.Site + "/blob/main/LICENSE"); };
            licence.MouseLeftButtonDown += delegate(object s, System.Windows.Input.MouseButtonEventArgs e) { e.Handled = true; }; // sinon la fenêtre se met à glisser
            bas.Children.Add(licence);

            var fond = new Grid();
            foreach (var e in new UIElement[] { ruban, titre, contexte, detail, actions, demarrage, bas, Barre() }) fond.Children.Add(e);
            Content = fond;

            StateChanged += delegate { ruban.EnPause = WindowState == WindowState.Minimized; };
            Closing += delegate(object s, System.ComponentModel.CancelEventArgs e) { e.Cancel = occupe; }; // jamais à moitié installé
            if (desinstaller) DemanderDepart(); else Accueillir(Installation.Presente, MiseAJour.Actuelle);
        }

        public Ruban Ruban { get { return ruban; } }

        static void Placer(FrameworkElement e, double gauche, double haut)
        {
            e.HorizontalAlignment = HorizontalAlignment.Left;
            e.VerticalAlignment = VerticalAlignment.Top;
            e.Margin = new Thickness(gauche, haut, 0, 0);
        }

        UIElement Barre()
        {
            var barre = new Grid { Height = 92, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(Marge, 0, 20, 0) };
            barre.Children.Add(Enseigne());
            var boutons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            var reduire = Rond("M0,0 H11", 34, Encre.Fond, Encre.Papier, "Réduire", delegate { WindowState = WindowState.Minimized; });
            reduire.Margin = new Thickness(0, 0, 4, 0);
            boutons.Children.Add(reduire);
            boutons.Children.Add(Rond("M0,0 L10,10 M10,0 L0,10", 34, Encre.Fond, Encre.Papier, "Fermer", Close));
            barre.Children.Add(boutons);
            return barre;
        }

        // ---- Les écrans ----

        void Montrer(string pilule, Color couleur, string haut, string dessous, string texte, bool options, params Pilule[] boutons)
        {
            contexte.Pleine(couleur);
            contexte.Content = Allure.Insecable(pilule);
            titre.DireApres(contexte, Marge, haut, dessous);
            detail.Text = Allure.Insecable(texte);
            detail.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(Allure.Anime ? 450 : 0)) { BeginTime = TimeSpan.FromMilliseconds(Allure.Anime ? 180 : 0) });
            actions.Children.Clear();
            foreach (var b in boutons) { b.Margin = new Thickness(0, 0, 8, 0); actions.Children.Add(b); }
            if (boutons.Length > 0) boutons[0].IsDefault = true; // la touche Entrée suffit
            demarrage.Visibility = bas.Visibility = options ? Visibility.Visible : Visibility.Collapsed;
        }

        static Pilule Bouton(string texte, Color? couleur, Action action)
        {
            var p = new Pilule(texte, 54);
            if (couleur != null) p.Pleine(couleur.Value);
            p.Click += delegate { action(); };
            return p;
        }

        /// <param name="presente">La version déjà installée, ou null.</param>
        public void Accueillir(Version presente, Version nouvelle)
        {
            ChoisirDemarrage(presente == null || Installation.AuDemarrage);
            if (presente == null)
            {
                ruban.PartirEteint();
                Montrer("Version " + nouvelle, Encre.Bleu, "Installe", "Chut", "Quand tu dictes dans une autre appli, ton micro Discord se coupe tout seul, puis se rouvre.", true, Bouton("Installer", Encre.Bleu, Installer));
            }
            else if (presente < nouvelle)
            {
                ruban.PartirEteint();
                Montrer("De " + presente + " à " + nouvelle, Encre.Bleu, "Mets", "Chut à jour", "Tes réglages et ton raccourci Discord sont gardés.", true, Bouton("Mettre à jour", Encre.Bleu, Installer));
            }
            else
            {
                MascotteParle = true;
                var ouvrir = Bouton("Ouvrir Chut", Encre.Bleu, delegate { Installation.Lancer("--reglages"); Close(); });
                var retirer = Bouton("Désinstaller", null, DemanderDepart);
                Montrer("Version " + presente, Encre.Bleu, "Chut est", "déjà là", "Il se met à jour tout seul : tu n'as plus jamais besoin de cet installateur.", false, presente == nouvelle ? new[] { ouvrir, Bouton("Réinstaller", null, Installer), retirer } : new[] { ouvrir, retirer });
            }
        }

        void Installer()
        {
            bool premiere = !Reglages.DiscordRegle;
            Montrer("Installation", Encre.Bleu, "On", "installe", "Quelques secondes.", false);
            ruban.PartirEteint();
            ruban.Eteint = false;
            Travailler(delegate { Installation.Installer(auDemarrage); Installation.Lancer(""); }, delegate { Finir(premiere); });
        }

        public void Finir(bool premiere)
        {
            MascotteParle = true;
            if (premiere) Montrer("C'est prêt", Encre.Vert, "Chut est", "installé", "Dernière étape : montrer à Discord quelle touche le coupe. C'est guidé, et à faire une seule fois.", false, Bouton("Régler Discord", Encre.Bleu, OuvrirChut));
            else Montrer("C'est prêt", Encre.Vert, "Chut est", "à jour", "Tes réglages sont toujours là. Tu peux dicter comme d'habitude.", false, Bouton("Ouvrir Chut", Encre.Bleu, OuvrirChut), Bouton("Fermer", null, Close));
        }

        // Il tourne déjà : le relancer lui fait ouvrir sa fenêtre, ou le guide si Discord n'est pas réglé.
        void OuvrirChut()
        {
            Installation.Lancer("--reglages");
            Close();
        }

        public void DemanderDepart()
        {
            MascotteParle = true;
            Montrer("Désinstallation", Encre.Jaune, "Tu veux", "enlever Chut ?", "Le programme, tes réglages et son journal seront effacés de ce PC.", false, Bouton("Désinstaller", Encre.Magenta, Desinstaller), Bouton("Annuler", null, Close));
            ((Pilule)actions.Children[0]).IsDefault = false; // sauf ici : elle ne doit rien effacer par mégarde
        }

        void Desinstaller()
        {
            Montrer("Un instant", Encre.Jaune, "Chut", "s'en va", "Quelques secondes.", false);
            ruban.Eteint = true;
            MascotteParle = false;
            Travailler(Installation.Desinstaller, delegate { Parti = true; DireAdieu(); });
        }

        public void DireAdieu()
        {
            Montrer("C'est fait", Encre.Lavande, "Chut est", "parti", "Il reste une chose à retirer, dans Discord : le raccourci « Appuyer-pour-rendre-muet », dans Paramètres, Raccourcis clavier.", false, Bouton("Fermer", Encre.Bleu, Close));
        }

        public void Rater(string message, Action refaire)
        {
            ruban.Eteint = true;
            Montrer("À refaire", Encre.Jaune, "C'est", "raté", message, false, Bouton("Réessayer", Encre.Bleu, refaire), Bouton("Fermer", null, Close));
        }

        /// <summary>Fait le travail à côté, pour que le ruban reste fluide, et laisse au ruban le temps de se colorer.</summary>
        void Travailler(Action travail, Action ensuite)
        {
            occupe = true;
            var chrono = Stopwatch.StartNew();
            var fil = new Thread(delegate()
            {
                string erreur = null;
                try { travail(); }
                catch (Exception e) { erreur = e.Message; }
                int reste = (int)(DureeRuban * 1000 + 150 - chrono.ElapsedMilliseconds);
                if (erreur == null && reste > 0 && Allure.Anime) Thread.Sleep(reste);
                Dispatcher.BeginInvoke(new Action(delegate
                {
                    occupe = false;
                    if (erreur == null) ensuite(); else Rater(erreur, Parti || Title.StartsWith("Dés", StringComparison.Ordinal) ? (Action)Desinstaller : Installer);
                }));
            }) { IsBackground = false, Name = "Chut installe" };
            fil.SetApartmentState(ApartmentState.STA);
            fil.Start();
        }

        void ChoisirDemarrage(bool oui)
        {
            auDemarrage = oui;
            demarrageOui.Cocher(oui);
            demarrageNon.Cocher(!oui);
        }

        static void Ouvrir(string adresse)
        {
            try { using (Process.Start(adresse)) { } }
            catch (System.ComponentModel.Win32Exception) { } // aucun navigateur : la licence est aussi dans le zip
        }
    }
}
