namespace TurboPattes.Game.UI.Theme
{
    /// <summary>
    /// Vocabulaire de l'interface « paddock » : le verbe principal n'est jamais « Jouer », c'est l'appel du commissaire de
    /// piste. Les sponsors sont inventés (aucune vraie marque). Code pur, testé (longueurs, glyphes de la police de titre).
    /// </summary>
    public static class PaddockVocabulary
    {
        /// <summary>Verbe principal de l'écran titre.</summary>
        public const string StartVerb = "Au départ !";
        /// <summary>Lancement de la course depuis le choix du pilote.</summary>
        public const string GoVerb = "En piste !";
        public const string Settings = "Réglages";
        public const string Back = "< Retour";
        public const string PickDriver = "Choisis ton pilote";
        public const string Resume = "Repartir";
        public const string Restart = "Recommencer";
        public const string Menu = "Menu";
        public const string Replay = "Revanche !";
        public const string NextRace = "Étape suivante";
        public const string Podium = "Podium";

        /// <summary>Autocollants de sponsors inventés, collés sur l'écran titre et le paddock.</summary>
        public static readonly string[] Sponsors = { "GRIPOU", "PNEUS PAPOU", "VROUM COLA", "TURBO MIEL", "BOULON & FILS", "ZOU CARBU" };

        /// <summary>Libellés des boutons lettrés en police de titre.</summary>
        public static readonly string[] ButtonLabels = { StartVerb, GoVerb, Settings, Back, Resume, Restart, Menu, Replay, NextRace, Podium };

        /// <summary>Plus long libellé qui tient dans un bouton à la taille de police des boutons.</summary>
        public const int MaxButtonLength = 14;

        /// <summary>
        /// Glyphes que la police de titre (Luckiest Guy) sait dessiner et qu'on s'autorise : capitales, chiffres, ponctuation
        /// courante et accents français. Luckiest Guy n'a que des capitales : les minuscules s'affichent en capitales.
        /// </summary>
        public const string DisplayGlyphs = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 !?.,:;'’-+&<>/%«»()…" +
                                            "ÀÂÇÉÈÊËÎÏÔŒÙÛÜàâçéèêëîïôœùûü";
    }
}

namespace TurboPattes.Game.UI.Theme
{
    /// <summary>Police de titre du paddock (Resources/Fonts) : Luckiest Guy, Apache 2.0, licence jointe.</summary>
    public static class PaddockType
    {
        public const string Display = "Fonts/LuckiestGuy-Regular";
    }
}
