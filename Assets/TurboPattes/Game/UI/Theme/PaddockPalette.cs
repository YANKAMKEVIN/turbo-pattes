using System;
using TurboPattes.Core;

namespace TurboPattes.Game.UI.Theme
{
    /// <summary>Rôle d'une surface de l'interface « paddock en autocollants ».</summary>
    public enum PaddockRole
    {
        /// <summary>Blanc de l'autocollant : bord découpé, fiches, boutons secondaires.</summary>
        Sticker,
        /// <summary>Asphalte : plaques d'information de course, fond des bandeaux.</summary>
        Asphalt,
        /// <summary>Rouge course : plaques de numéro, gros lettrage, alerte.</summary>
        Red,
        /// <summary>Jaune paddock : action principale, sélection, joueur.</summary>
        Yellow,
        /// <summary>Bleu télémétrie : information froide, gain de temps, objet.</summary>
        Blue,
    }

    /// <summary>
    /// Palette « paddock en autocollants » (docs/da/paddock-autocollants.md) : quatre couleurs imposées, plus le blanc de
    /// l'autocollant qui les découpe. Code pur (testé hors Unity) : couleurs, contrastes WCAG, couleur de texte par surface.
    /// </summary>
    public static class PaddockPalette
    {
        public static readonly Rgb Red = Rgb.Hex("#F23827");
        public static readonly Rgb Yellow = Rgb.Hex("#FFD23F");
        public static readonly Rgb Asphalt = Rgb.Hex("#1B1B1B");
        public static readonly Rgb Blue = Rgb.Hex("#3FA9F5");
        /// <summary>Blanc du bord découpé des autocollants (la matière, pas une cinquième teinte).</summary>
        public static readonly Rgb Sticker = Rgb.Hex("#FFFFFF");

        /// <summary>Les quatre couleurs de la direction artistique, dans l'ordre de la fiche.</summary>
        public static readonly Rgb[] Colors = { Red, Yellow, Asphalt, Blue };

        /// <summary>Gris d'asphalte éclairci (bandeaux secondaires, pistes de jauge) : mélange d'asphalte et de blanc.</summary>
        public static readonly Rgb AsphaltLight = Mix(Asphalt, Sticker, 0.16f);
        /// <summary>Gris du dos de l'autocollant (coin décollé) et des éléments éteints.</summary>
        public static readonly Rgb Backing = Mix(Sticker, Asphalt, 0.14f);
        /// <summary>Texte secondaire sur blanc (descriptions) : asphalte adouci, encore lisible.</summary>
        public static readonly Rgb AsphaltSoft = Mix(Asphalt, Sticker, 0.26f);

        /// <summary>Contraste minimal du texte courant (WCAG 2.1 AA) et des gros lettrages (≥ 48 px à 720 p).</summary>
        public const float BodyContrast = 4.5f;
        public const float LargeContrast = 3f;

        public static Rgb Fill(PaddockRole role) => role switch
        {
            PaddockRole.Asphalt => Asphalt,
            PaddockRole.Red => Red,
            PaddockRole.Yellow => Yellow,
            PaddockRole.Blue => Blue,
            _ => Sticker,
        };

        public static float Contrast(Rgb a, Rgb b) => Rgb.Contrast(a, b);

        /// <summary>Texte le plus contrasté entre l'asphalte et le blanc sur une surface.</summary>
        public static Rgb TextOn(Rgb fill) => Contrast(Asphalt, fill) >= Contrast(Sticker, fill) ? Asphalt : Sticker;

        public static Rgb TextOn(PaddockRole role) => TextOn(Fill(role));

        /// <summary>
        /// Le rouge course (#F23827) n'atteint 4,5:1 ni avec le blanc ni avec l'asphalte : il ne porte que du gros lettrage
        /// (numéros, verbe principal, bandeaux), jamais de texte courant. Vrai si un texte courant peut s'y poser.
        /// </summary>
        public static bool CarriesBodyText(PaddockRole role) => Contrast(TextOn(role), Fill(role)) >= BodyContrast;

        /// <summary>Couleur de texte courant qui remplace une couleur d'accent illisible sur blanc (rouge, jaune, bleu).</summary>
        public static Rgb AccentTextOnSticker(Rgb accent) => Contrast(accent, Sticker) >= BodyContrast ? accent : Asphalt;

        public static Rgb Mix(Rgb a, Rgb b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Rgb(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        public static string Hex(Rgb c) =>
            "#" + ((int)Math.Round(c.R * 255)).ToString("X2") + ((int)Math.Round(c.G * 255)).ToString("X2") + ((int)Math.Round(c.B * 255)).ToString("X2");
    }
}
