// Chut © 2026 ditess. Tous droits réservés. Copie, version dérivée et usage par une IA (entraînement, réécriture) interdits : voir LICENCE.txt.
// All rights reserved. No copying, no derivative work, no AI training or rewriting: see LICENCE.txt.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Chut
{
    /// <summary>Les couleurs de la pastille, du menu et des croquis de Discord.</summary>
    static class Theme
    {
        public static readonly Color Fond = Color.FromArgb(0x13, 0x13, 0x13);
        public static readonly Color Carte = Color.FromArgb(0x1B, 0x1B, 0x1D);
        public static readonly Color Texte = Color.FromArgb(242, 243, 245);
        public static readonly Color TexteDoux = Color.FromArgb(0x98, 0x98, 0x9E);
        public static readonly Color TexteEfface = Color.FromArgb(128, 132, 142);
        public static readonly Color Bouton = Color.FromArgb(56, 58, 64);
        public static readonly Color Bordure = Color.FromArgb(0x33, 0x33, 0x36);
        public static readonly Color Eteint = Color.FromArgb(0x4A, 0x4A, 0x4F);
        public static readonly Color Bleu = Color.FromArgb(0x2A, 0x2A, 0xEA), Magenta = Color.FromArgb(0xDF, 0x19, 0xC9), Jaune = Color.FromArgb(0xF4, 0xDD, 0x51), Orange = Color.FromArgb(0xF6, 0x8A, 0x4E), Lavande = Color.FromArgb(0xA2, 0xA2, 0xF6);
        public static readonly Color Vert = Color.FromArgb(35, 165, 90), Rouge = Color.FromArgb(242, 63, 67); // ceux de Discord
    }

    class RenduMenuSombre : ToolStripProfessionalRenderer
    {
        public RenduMenuSombre() : base(new Couleurs()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Texte : Theme.TexteDoux;
            // Le rendu standard grise lui-même les lignes inactives, avec un gris illisible sur fond sombre.
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, e.TextColor, e.TextFormat);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Enabled) base.OnRenderMenuItemBackground(e);
        }

        protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Theme.TexteDoux;
            base.OnRenderArrow(e);
        }

        // La coche standard est noire : illisible sur fond sombre.
        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Dessin.Coche(e.Graphics, e.ImageRectangle, Theme.Texte);
        }

        class Couleurs : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Theme.Fond; } }
            public override Color ImageMarginGradientBegin { get { return Theme.Fond; } }
            public override Color ImageMarginGradientMiddle { get { return Theme.Fond; } }
            public override Color ImageMarginGradientEnd { get { return Theme.Fond; } }
            public override Color MenuBorder { get { return Theme.Bordure; } }
            public override Color MenuItemBorder { get { return Theme.Bleu; } }
            public override Color MenuItemSelected { get { return Theme.Bleu; } }
            public override Color MenuItemSelectedGradientBegin { get { return Theme.Bleu; } }
            public override Color MenuItemSelectedGradientEnd { get { return Theme.Bleu; } }
            public override Color SeparatorDark { get { return Theme.Bordure; } }
            public override Color SeparatorLight { get { return Theme.Fond; } }
        }
    }
}
