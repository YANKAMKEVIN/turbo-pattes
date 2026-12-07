using TurboPattes.Game.Visuals;
using UnityEngine;

namespace TurboPattes.Game.UI.Theme
{
    /// <summary>
    /// Dessin IMGUI des autocollants du paddock : forme à coins arrondis dont le coin bas droit peut se décoller (le dos
    /// gris de l'autocollant se replie dessus), bord blanc découpé, ombre courte, bandes de damier, lettrage détouré.
    /// Tout passe par <see cref="GUI.DrawTexture"/> sur des textures déjà créées : aucune allocation par image hors
    /// <see cref="GUIStyle"/> des textes détourés.
    /// </summary>
    public static class StickerKit
    {
        /// <summary>Couleur IMGUI (IMGUI ne convertit pas en espace linéaire : sans ça, tout sort délavé).</summary>
        public static Color Linear(Color c) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(c.linear.r, c.linear.g, c.linear.b, c.a) : c;

        static void Rounded(Rect r, Color c, Vector4 radii)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            GUI.DrawTexture(r, ProceduralTextures.White, ScaleMode.StretchToFill, true, 0f, Linear(c), Vector4.zero, radii);
        }

        /// <summary>Triangle plein, moitié haute gauche du carré <paramref name="r"/>.</summary>
        static void UpperLeftTriangle(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = Linear(c);
            GUI.DrawTextureWithTexCoords(r, ProceduralTextures.Wedge, new Rect(0f, 1f, 1f, -1f));
            GUI.color = old;
        }

        /// <summary>
        /// Forme d'autocollant : rectangle à coins arrondis de rayon <paramref name="radius"/> dont le coin bas droit est
        /// coupé en diagonale sur <paramref name="peel"/> pixels (0 : forme entière).
        /// </summary>
        public static void Shape(Rect r, Color c, float radius, float peel)
        {
            radius = Mathf.Min(radius, Mathf.Min(r.width, r.height) * 0.5f);
            peel = Mathf.Clamp(peel, 0f, Mathf.Min(r.width, r.height) * 0.6f);
            if (peel < 1f) { Rounded(r, c, new Vector4(radius, radius, radius, radius)); return; }
            // Trois morceaux qui se chevauchent d'un pixel : sans chevauchement, l'anticrénelage des bords laisse voir
            // une couture sombre entre eux.
            const float seam = 1f;
            Rounded(new Rect(r.x, r.y, r.width, r.height - peel + seam), c, new Vector4(radius, radius, 0f, 0f));
            Rounded(new Rect(r.x, r.yMax - peel, r.width - peel + seam, peel), c, new Vector4(0f, 0f, 0f, Mathf.Min(radius, peel)));
            UpperLeftTriangle(new Rect(r.xMax - peel, r.yMax - peel, peel, peel), c);
        }

        /// <summary>
        /// Autocollant complet : ombre courte décalée, filet sombre très léger (pour se détacher d'un fond blanc), bord
        /// blanc découpé d'épaisseur <paramref name="edge"/>, aplat, puis le dos de l'autocollant replié sur le coin
        /// décollé.
        /// </summary>
        public static void Sticker(Rect r, Color fill, float edge, float radius, float peel = 0f, float shadow = 0f)
        {
            float a = fill.a;
            var outer = new Rect(r.x - edge, r.y - edge, r.width + 2f * edge, r.height + 2f * edge);
            float outerPeel = peel > 0f ? peel + edge : 0f;
            if (shadow > 0f)
                Shape(new Rect(outer.x + shadow * 0.5f, outer.y + shadow, outer.width, outer.height), Alpha(Ink, 0.32f * a), radius + edge, outerPeel);
            Shape(new Rect(outer.x - 1f, outer.y - 1f, outer.width + 2f, outer.height + 2f), Alpha(Ink, 0.22f * a), radius + edge + 1f, outerPeel);
            Shape(outer, Alpha(Paper, a), radius + edge, outerPeel);
            Shape(r, fill, radius, peel);
            if (outerPeel >= 1f)
            {
                // Le coin décollé : le dos gris de l'autocollant replié sur la face, avec son ombre sur la diagonale.
                var corner = new Rect(outer.xMax - outerPeel, outer.yMax - outerPeel, outerPeel, outerPeel);
                UpperLeftTriangle(new Rect(corner.x - 1.5f, corner.y - 1.5f, corner.width, corner.height), Alpha(Ink, 0.25f * a));
                UpperLeftTriangle(corner, Alpha(Backing, a));
            }
        }

        /// <summary>Bande de damier (cases de <paramref name="cell"/> pixels), alternant <paramref name="a"/> et <paramref name="b"/>.</summary>
        public static void Checker(Rect r, float cell, Color a, Color b)
        {
            if (r.width <= 0f || r.height <= 0f || cell < 1f) return;
            Rounded(r, b, Vector4.zero);
            var old = GUI.color;
            GUI.color = Linear(a);
            GUI.DrawTextureWithTexCoords(r, CheckerTexture, new Rect(0f, 0f, r.width / (2f * cell), r.height / (2f * cell)));
            GUI.color = old;
        }

        static Texture2D _checker;

        /// <summary>Damier 2 × 2 blanc et transparent, répété (point, sans flou).</summary>
        static Texture2D CheckerTexture
        {
            get
            {
                if (_checker != null) return _checker;
                _checker = new Texture2D(2, 2, TextureFormat.RGBA32, false)
                {
                    name = "PaddockChecker", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave,
                };
                var on = Color.white;
                var off = new Color(1f, 1f, 1f, 0f);
                _checker.SetPixels(new[] { on, off, off, on });
                _checker.Apply(false, true);
                return _checker;
            }
        }

        /// <summary>
        /// Lettrage d'autocollant : le texte détouré d'un trait épais (<paramref name="outline"/>), comme un lettrage
        /// découpé dans du vinyle et posé sur un autre.
        /// </summary>
        public static void Lettering(Rect r, string text, GUIStyle style, Color fill, Color outline, float width, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var s = new GUIStyle(style) { alignment = anchor, clipping = TextClipping.Overflow };
            s.normal.textColor = outline; // texte : déjà converti par Unity, voir UiKit.Label
            if (width > 0f)
            {
                for (int i = 0; i < 8; i++)
                {
                    float ang = i * Mathf.PI * 0.25f;
                    GUI.Label(new Rect(r.x + Mathf.Cos(ang) * width, r.y + Mathf.Sin(ang) * width, r.width, r.height), text, s);
                }
                GUI.Label(new Rect(r.x + width * 0.6f, r.y + width * 1.4f, r.width, r.height), text, s);
            }
            s.normal.textColor = fill;
            GUI.Label(r, text, s);
        }

        /// <summary>
        /// Mouvement signature au repos : un coin d'autocollant qui se décolle puis se recolle, toutes les
        /// <see cref="PeelPeriod"/> secondes. Renvoie la part décollée (0 = collé, 1 = coin le plus décollé).
        /// </summary>
        public static float PeelAt(float time) => PaddockMotion.Peel(time);

        public const float PeelPeriod = PaddockMotion.Period;

        static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        static readonly Color Ink = Of(PaddockPalette.Asphalt);
        static readonly Color Paper = Of(PaddockPalette.Sticker);
        static readonly Color Backing = Of(PaddockPalette.Backing);

        static Color Of(TurboPattes.Core.Rgb c) => new(c.R, c.G, c.B, 1f);
    }
}
