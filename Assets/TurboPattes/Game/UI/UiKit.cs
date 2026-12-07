using TurboPattes.Core;
using TurboPattes.Game.Kart;
using TurboPattes.Game.UI.Theme;
using TurboPattes.Game.Visuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;

namespace TurboPattes.Game.UI
{
    /// <summary>
    /// Composants IMGUI partagés par le HUD et les menus, identité « paddock en autocollants »
    /// (docs/da/paddock-autocollants.md) : tout est un autocollant à bord blanc découpé, avec une ombre courte et parfois
    /// un coin décollé ; titres et boutons en Luckiest Guy ; damiers et plaques de numéro de course. Les couleurs et les
    /// contrastes viennent de <see cref="PaddockPalette"/> (code pur, testé), le dessin de <see cref="StickerKit"/>.
    /// Clics lus via l'Input System (souris et tactile). Les clics se lisent dans Update (une fois par image), le dessin dans OnGUI.
    /// </summary>
    public sealed class UiKit
    {
        // Les noms d'origine sont gardés pour les écrans : « Carbon » est l'asphalte, « Chalk » le blanc de l'autocollant,
        // « Signal » le jaune paddock, « Telemetry » le bleu.
        public static readonly Color Carbon = Of(PaddockPalette.Asphalt);
        public static readonly Color Graphite = Of(PaddockPalette.AsphaltLight);
        public static readonly Color Chalk = Of(PaddockPalette.Sticker);
        public static readonly Color Red = Of(PaddockPalette.Red);
        public static readonly Color Signal = Of(PaddockPalette.Yellow);
        public static readonly Color Telemetry = Of(PaddockPalette.Blue);
        public static readonly Color Steel = Of(PaddockPalette.Backing);
        /// <summary>Aplat de sélection et d'action principale : le jaune paddock (texte à l'asphalte, 11,9:1).</summary>
        public static readonly Color Pick = Of(PaddockPalette.Yellow);
        /// <summary>Texte secondaire sur blanc.</summary>
        public static readonly Color InkSoft = Of(PaddockPalette.AsphaltSoft);

        /// <summary>Couleur de texte lisible sur un aplat de la palette (asphalte ou blanc, le plus contrasté).</summary>
        public static Color TextOn(Color fill) => Of(PaddockPalette.TextOn(new Rgb(fill.r, fill.g, fill.b)));

        /// <summary>
        /// Titres et positions en Luckiest Guy (Huge, Big) ; chiffres et informations de course en Saira Condensed (Medium,
        /// Small : chiffres à largeur fixe) ; phrases en Saira (Body) ; boutons et intitulés en Luckiest Guy
        /// (DisplayMedium, DisplaySmall).
        /// </summary>
        public GUIStyle Huge, Big, Medium, Small, Body, DisplayMedium, DisplaySmall;
        public float Scale { get; private set; }

        static Font _bold, _semiBold, _regular, _display;
        static bool _fontsLoaded;

        public static Color Of(Rgb c, float a = 1f) => new(c.R, c.G, c.B, a);
        public static Color Alpha(Color c, float a) => new(c.r, c.g, c.b, c.a * a);

        static void LoadFonts()
        {
            if (_fontsLoaded) return;
            _fontsLoaded = true;
            // Sans le fichier (import raté), la police intégrée prend le relais : GUIStyle.font = null.
            _bold = Resources.Load<Font>(Typography.Bold);
            _semiBold = Resources.Load<Font>(Typography.SemiBold) ?? _bold;
            _regular = Resources.Load<Font>(Typography.Regular) ?? _semiBold;
            _display = Resources.Load<Font>(PaddockType.Display) ?? _bold;
            if (_bold == null) Debug.LogWarning("[TurboPattes] Police Saira Condensed introuvable dans Resources/Fonts : police par défaut.");
        }

        /// <summary>À appeler dans OnGUI avant de dessiner.</summary>
        public void EnsureStyles()
        {
            float scale = Screen.height / 720f;
            if (Big != null && Mathf.Approximately(scale, Scale)) return;
            Scale = scale;
            LoadFonts();
            var bold = new GUIStyle { font = _bold, fontSize = Mathf.RoundToInt(60 * scale), fontStyle = _bold == null ? FontStyle.Bold : FontStyle.Normal, normal = { textColor = Color.white } };
            Big = new GUIStyle(bold) { font = _display, fontSize = Mathf.RoundToInt(54 * scale) };
            Huge = new GUIStyle(Big) { fontSize = Mathf.RoundToInt(100 * scale) };
            Medium = new GUIStyle(bold) { font = _semiBold, fontSize = Mathf.RoundToInt(29 * scale) };
            Small = new GUIStyle(bold) { font = _semiBold, fontSize = Mathf.RoundToInt(20 * scale) };
            Body = new GUIStyle(bold) { font = _regular, fontSize = Mathf.RoundToInt(24 * scale) };
            DisplayMedium = new GUIStyle(Big) { fontSize = Mathf.RoundToInt(26 * scale) };
            DisplaySmall = new GUIStyle(Big) { fontSize = Mathf.RoundToInt(18 * scale) };
        }

        /// <summary>Texte net (sans ombre par défaut : les informations reposent sur une plaque ou une fiche).</summary>
        static readonly System.Collections.Generic.Dictionary<string, string> _lettered = new();

        /// <summary>
        /// Texte en police de titre toujours en capitales : les minuscules de Luckiest Guy sont des petites capitales
        /// irrégulières qui cassent le lettrage d'autocollant. Mis en cache pour ne rien allouer à chaque image.
        /// </summary>
        static string Lettered(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (_lettered.TryGetValue(text, out var up)) return up;
            up = text.ToUpperInvariant();
            if (_lettered.Count < 512) _lettered[text] = up;
            return up;
        }

        public void Label(Rect r, string text, GUIStyle style, Color color, TextAnchor anchor = TextAnchor.UpperLeft, float shadow = 0f)
        {
            var s = new GUIStyle(style) { alignment = anchor };
            if (_display != null && style.font == _display) text = Lettered(text);
            if (shadow > 0f)
            {
                float o = Mathf.Max(1f, shadow * Scale);
                s.normal.textColor = new Color(Carbon.r, Carbon.g, Carbon.b, 0.75f * color.a);
                GUI.Label(new Rect(r.x + o, r.y + o, r.width, r.height), text, s);
            }
            // Le texte IMGUI est déjà converti en espace linéaire par Unity (mesuré sur capture : l'encre #1B1B1B sortait
            // noir pur et le jaune #FFD23F orange) : la couleur passe telle quelle, contrairement aux aplats DrawTexture.
            s.normal.textColor = color;
            GUI.Label(r, text, s);
        }

        /// <summary>
        /// Chiffres à largeur fixe (chrono, vitesse, écarts) : chaque caractère centré dans sa case
        /// (<see cref="FixedDigits"/>), pour que le texte ne tremble pas quand les chiffres changent.
        /// </summary>
        public void Digits(Rect r, string text, GUIStyle style, Color color, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            float size = style.fontSize;
            float total = FixedDigits.Width(text) * size;
            float x = anchor switch
            {
                TextAnchor.UpperCenter or TextAnchor.MiddleCenter or TextAnchor.LowerCenter => r.center.x - total * 0.5f,
                TextAnchor.UpperRight or TextAnchor.MiddleRight or TextAnchor.LowerRight => r.xMax - total,
                _ => r.x,
            };
            var vertical = anchor switch
            {
                TextAnchor.MiddleLeft or TextAnchor.MiddleCenter or TextAnchor.MiddleRight => TextAnchor.MiddleCenter,
                TextAnchor.LowerLeft or TextAnchor.LowerCenter or TextAnchor.LowerRight => TextAnchor.LowerCenter,
                _ => TextAnchor.UpperCenter,
            };
            var s = new GUIStyle(style) { alignment = vertical, clipping = TextClipping.Overflow };
            s.normal.textColor = color;
            foreach (char c in text)
            {
                float cw = FixedDigits.Cell(c) * size;
                GUI.Label(new Rect(x, r.y, cw, r.height), c.ToString(), s);
                x += cw;
            }
        }

        public static void Disc(Vector2 center, float radius, Color color)
        {
            // Boîte aux coins arrondis à 100 % : même chemin que les boutons, couleurs justes.
            Box(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color, radius);
        }

        /// <summary>Anneau (cercle évidé, approché par une couronne de pastilles) : jauges et repères tactiles.</summary>
        public static void Ring(Vector2 center, float radius, float thickness, Color color, int dots = 48)
        {
            for (int i = 0; i < dots; i++)
            {
                float a = i * Mathf.PI * 2f / dots;
                Disc(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius, thickness * 0.5f, color);
            }
        }

        /// <summary>Portrait du pilote (casque) sur une pastille graphite cerclée de la couleur de son équipe.</summary>
        public static void Portrait(Vector2 center, float radius, DriverSpec spec, float ring = 0f)
        {
            Disc(center, radius + Mathf.Max(ring, radius * 0.12f), spec.Kart);
            Disc(center, radius, Graphite);
            float r = radius * 1.12f;
            GUI.DrawTexture(new Rect(center.x - r, center.y - r * 1.06f, r * 2f, r * 2f), Icons.Portrait(spec), ScaleMode.ScaleToFit);
        }

        public static void Box(Rect r, Color color, float radius = 0f)
        {
            GUI.DrawTexture(r, ProceduralTextures.White, ScaleMode.StretchToFill, true, 0f, Linear(color), 0f, radius);
        }

        /// <summary>
        /// Fiche en autocollant : coins arrondis (rayon tiré de <paramref name="cut"/>), bord blanc découpé, ombre courte
        /// si <paramref name="shadow"/> &gt; 0. Garde la signature de l'ancienne fiche à coin oblique.
        /// </summary>
        public static void Card(Rect r, Color fill, float cut, float shadow = 0f)
        {
            float edge = Mathf.Clamp(Mathf.Min(r.width, r.height) * 0.06f, 2f, 6f);
            StickerKit.Sticker(r, fill, edge, Mathf.Max(4f, cut * 0.55f), 0f, shadow);
        }

        /// <summary>Plaque d'asphalte opaque (le bord blanc est dessous : une plaque translucide virerait au gris), cernée d'un bord blanc fin : contraste stable derrière les informations de course.</summary>
        public void Plate(Rect r, float alpha = 1f) =>
            StickerKit.Sticker(r, new Color(Carbon.r, Carbon.g, Carbon.b, alpha), Mathf.Max(1.5f, 2.5f * Scale), Mathf.Min(r.height * 0.3f, 12f * Scale));

        /// <summary>
        /// Plaque de numéro de course : autocollant blanc, numéro en Luckiest Guy à l'asphalte, liseré de couleur en
        /// haut (la couleur du pilote).
        /// </summary>
        public void NumberPlate(Rect r, string number, Color stripe, float alpha = 1f)
        {
            float s = Scale;
            StickerKit.Sticker(r, Alpha(Chalk, alpha), 3f * s, 10f * s, 0f, 4f * s);
            Box(new Rect(r.x + 6 * s, r.y + 6 * s, r.width - 12 * s, 7 * s), Alpha(stripe, alpha), 3f * s);
            var style = new GUIStyle(Big) { fontSize = Mathf.RoundToInt(r.height * 0.62f) };
            Label(new Rect(r.x, r.y + r.height * 0.1f, r.width, r.height * 0.92f), number, style, Alpha(Carbon, alpha), TextAnchor.MiddleCenter);
        }

        /// <summary>
        /// Logo : le titre (<see cref="Brand.Title"/>) lettré en vinyle sur un grand autocollant d'asphalte penché, première
        /// ligne en jaune paddock, seconde en rouge course, damier dessous et plaque de numéro « 7 » collée de travers.
        /// Partagé par l'écran titre et l'écran de marque (<see cref="BrandScreen"/>).
        /// </summary>
        public void Logo(Vector2 pivot, float s, float a)
        {
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(-4f, pivot);
            var plate = new Rect(pivot.x - 330 * s, pivot.y - 150 * s, 660 * s, 300 * s);
            StickerKit.Sticker(plate, Alpha(Carbon, a), 9 * s, 34 * s, 0f, 8 * s);
            StickerKit.Checker(new Rect(plate.x + 26 * s, plate.yMax - 46 * s, plate.width - 52 * s, 22 * s), 11 * s, Alpha(Chalk, a), Alpha(Carbon, a));
            var logo = new GUIStyle(Huge) { fontSize = Mathf.RoundToInt(118 * s) };
            var lines = Brand.LogoLines();
            StickerKit.Lettering(new Rect(plate.x, plate.y + 6 * s, plate.width, 130 * s), lines[0], logo, Alpha(Signal, a), Alpha(Chalk, a), 5 * s);
            StickerKit.Lettering(new Rect(plate.x, plate.y + 112 * s, plate.width, 130 * s), lines[1], logo, Alpha(Red, a), Alpha(Chalk, a), 5 * s);
            GUI.matrix = m;
            // Plaque de numéro collée de travers sur le coin du logo.
            var badge = new Rect(plate.xMax - 92 * s, plate.y - 46 * s, 116 * s, 100 * s);
            GUIUtility.RotateAroundPivot(9f, badge.center);
            NumberPlate(badge, "7", Red, a);
            GUI.matrix = m;
        }

        /// <summary>Petit autocollant de sponsor inventé (aucune vraie marque), penché de <paramref name="tilt"/> degrés.</summary>
        public void SponsorSticker(Vector2 center, string name, Color fill, float tilt, float alpha = 1f)
        {
            float s = Scale;
            var style = new GUIStyle(DisplaySmall) { fontSize = Mathf.RoundToInt(22 * s) };
            float w = style.CalcSize(new GUIContent(name)).x + 34 * s, h = 42 * s;
            var r = new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h);
            var m = GUI.matrix;
            GUIUtility.RotateAroundPivot(tilt, center);
            StickerKit.Sticker(r, Alpha(fill, alpha), 4 * s, h * 0.5f, 0f, 3 * s);
            Label(r, name, style, Alpha(TextOn(fill), alpha), TextAnchor.MiddleCenter);
            GUI.matrix = m;
        }

        /// <summary>Repère oblique : parallélogramme penché vers la droite (pente <paramref name="slant"/>).</summary>
        public static void Slash(Rect r, Color color, float slant = 0.35f)
        {
            var m = GUI.matrix;
            var shear = Matrix4x4.identity;
            // x' = x - slant * (y - centre) : le haut part vers la droite, le bas vers la gauche.
            shear.m01 = -slant;
            shear.m03 = slant * r.center.y;
            GUI.matrix = m * shear;
            Box(r, color);
            GUI.matrix = m;
        }

        /// <summary>Titre de bloc : petit drapeau à damier puis texte en Luckiest Guy (couleur au choix selon le fond).</summary>
        public void Caption(Rect r, string text, Color textColor, GUIStyle style = null)
        {
            float s = Scale, cell = 5 * s;
            StickerKit.Checker(new Rect(r.x + 2 * s, r.y + r.height * 0.5f - cell * 2f, cell * 3f, cell * 4f), cell, Carbon, Chalk);
            Label(new Rect(r.x + 24 * s, r.y, r.width - 24 * s, r.height), text, style ?? DisplaySmall, textColor, TextAnchor.MiddleLeft);
        }

        // IMGUI ne convertit pas les couleurs en espace linéaire : sans ça, tout sort délavé.
        public static Color Linear(Color c) => StickerKit.Linear(c);

        /// <summary>
        /// Bouton en autocollant : bord blanc découpé, ombre courte, coin bas droit un peu décollé
        /// (<paramref name="peel"/> : part du coin levée, de 0 à 1). Action principale : jaune paddock ; secondaire :
        /// blanc. Libellé en Luckiest Guy à l'asphalte. <paramref name="focused"/> (navigation clavier/manette) l'entoure
        /// d'un liseré d'asphalte épais et pose une flèche rouge à gauche.
        /// </summary>
        public void Button(Rect r, string text, bool primary, bool focused = false, GUIStyle style = null, float alpha = 1f, bool disabled = false, float peel = 0.35f)
        {
            float s = Scale, edge = Mathf.Clamp(r.height * 0.08f, 2f * s, 5f * s), radius = Mathf.Min(r.height * 0.32f, 16f * s);
            float corner = Mathf.Min(r.height * 0.42f, 26f * s) * Mathf.Clamp01(peel);
            if (focused)
            {
                float f = edge + 4f * s;
                StickerKit.Shape(new Rect(r.x - f, r.y - f, r.width + 2 * f, r.height + 2 * f), Alpha(Carbon, alpha), radius + f, 0f);
            }
            var fill = disabled ? Steel : primary ? Pick : Chalk;
            StickerKit.Sticker(r, Alpha(fill, alpha), edge, radius, corner, focused ? 0f : 4f * s);
            if (focused) Arrow(new Rect(r.x + 8 * s, r.center.y - 9 * s, 14 * s, 18 * s), Alpha(Red, alpha));
            var textColor = disabled ? Alpha(Carbon, 0.55f) : TextOn(fill);
            Label(new Rect(r.x, r.y + 2 * s, r.width - corner * 0.3f, r.height), text, DisplayFor(style), Alpha(textColor, alpha), TextAnchor.MiddleCenter);
        }

        /// <summary>Le style de bouton en police de titre qui correspond à un style de texte (Big reste Big).</summary>
        GUIStyle DisplayFor(GUIStyle style)
        {
            if (style == null || style == Medium) return DisplayMedium;
            if (style == Small) return DisplaySmall;
            return style;
        }

        /// <summary>Flèche pleine vers la droite (repère de focus) : un chevron de deux traits obliques.</summary>
        static void Arrow(Rect r, Color c)
        {
            Slash(new Rect(r.x, r.y, r.width * 0.45f, r.height * 0.5f), c, -0.9f);
            Slash(new Rect(r.x, r.center.y, r.width * 0.45f, r.height * 0.5f), c, 0.9f);
        }

        /// <summary>Choix d'un sélecteur : surligné en rouge quand il est retenu.</summary>
        public void Segment(Rect r, string text, bool selected, bool focused, bool disabled = false) =>
            Button(r, text, selected, focused, Small, 1f, disabled);

        /// <summary>Position du clic (souris ou doigt) relâché à cette image, en coordonnées GUI ; null sinon.</summary>
        public static Vector2? Tap()
        {
            // EnhancedTouch garde les touchers appuyés et relâchés dans la même image (tapes très brèves),
            // que Touchscreen.wasReleasedThisFrame laisse passer.
            if (!EnhancedTouchSupport.enabled) EnhancedTouchSupport.Enable();
            foreach (var touch in UnityEngine.InputSystem.EnhancedTouch.Touch.activeTouches)
                if (touch.phase == UnityEngine.InputSystem.TouchPhase.Ended) return ToGui(touch.screenPosition);
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasReleasedThisFrame) return ToGui(mouse.position.ReadValue());
            return null;
        }

        static Vector2 ToGui(Vector2 screen) => new(screen.x, Screen.height - screen.y);
    }
}
