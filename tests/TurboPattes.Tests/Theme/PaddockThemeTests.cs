using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TurboPattes.Core;
using TurboPattes.Game.UI.Theme;

namespace TurboPattes.Tests.Theme
{
    /// <summary>Identité « paddock en autocollants » (docs/da/paddock-autocollants.md) : palette, contrastes, vocabulaire, police, mouvement.</summary>
    public class PaddockThemeTests
    {
        static string Root => Path.GetFullPath(Path.Combine(TestContext.CurrentContext.TestDirectory, "../../../../.."));
        static string FontPath => Path.Combine(Root, "Assets/TurboPattes/Resources", PaddockType.Display + ".ttf");

        [Test]
        public void Palette_QuatreCouleursImposees()
        {
            Assert.That(PaddockPalette.Hex(PaddockPalette.Red), Is.EqualTo("#F23827"));
            Assert.That(PaddockPalette.Hex(PaddockPalette.Yellow), Is.EqualTo("#FFD23F"));
            Assert.That(PaddockPalette.Hex(PaddockPalette.Asphalt), Is.EqualTo("#1B1B1B"));
            Assert.That(PaddockPalette.Hex(PaddockPalette.Blue), Is.EqualTo("#3FA9F5"));
            Assert.That(PaddockPalette.Colors.Select(PaddockPalette.Hex), Is.EqualTo(new[] { "#F23827", "#FFD23F", "#1B1B1B", "#3FA9F5" }));
            Assert.That(PaddockPalette.Hex(PaddockPalette.Sticker), Is.EqualTo("#FFFFFF"));
        }

        [TestCase(PaddockRole.Sticker)]
        [TestCase(PaddockRole.Asphalt)]
        [TestCase(PaddockRole.Yellow)]
        [TestCase(PaddockRole.Blue)]
        public void TexteCourant_LisibleSurChaqueSurfaceQuiEnPorte(PaddockRole role)
        {
            var fill = PaddockPalette.Fill(role);
            Assert.That(PaddockPalette.Contrast(PaddockPalette.TextOn(role), fill), Is.GreaterThanOrEqualTo(PaddockPalette.BodyContrast), role.ToString());
            Assert.That(PaddockPalette.CarriesBodyText(role), Is.True);
        }

        [Test]
        public void Rouge_ReserveAuGrosLettrage()
        {
            // Le rouge imposé n'atteint 4,5:1 avec rien : il ne porte jamais de texte courant, mais un gros lettrage passe.
            Assert.That(PaddockPalette.CarriesBodyText(PaddockRole.Red), Is.False);
            Assert.That(PaddockPalette.Contrast(PaddockPalette.TextOn(PaddockRole.Red), PaddockPalette.Red), Is.GreaterThanOrEqualTo(PaddockPalette.LargeContrast));
        }

        [Test]
        public void Selection_EncreSurJaune_TresContrastee()
        {
            Assert.That(PaddockPalette.TextOn(PaddockRole.Yellow), Is.EqualTo(PaddockPalette.Asphalt));
            Assert.That(PaddockPalette.Contrast(PaddockPalette.Asphalt, PaddockPalette.Yellow), Is.GreaterThan(10f));
        }

        [Test]
        public void TexteSecondaire_LisibleSurBlancEtSurJaune()
        {
            Assert.That(PaddockPalette.Contrast(PaddockPalette.AsphaltSoft, PaddockPalette.Sticker), Is.GreaterThanOrEqualTo(PaddockPalette.BodyContrast));
            Assert.That(PaddockPalette.Contrast(PaddockPalette.AsphaltSoft, PaddockPalette.Yellow), Is.GreaterThanOrEqualTo(PaddockPalette.BodyContrast));
        }

        [Test]
        public void Accents_IllisiblesSurBlanc_RemplacesParLAsphalte()
        {
            foreach (var accent in new[] { PaddockPalette.Red, PaddockPalette.Yellow, PaddockPalette.Blue })
                Assert.That(PaddockPalette.Contrast(PaddockPalette.AccentTextOnSticker(accent), PaddockPalette.Sticker),
                    Is.GreaterThanOrEqualTo(PaddockPalette.BodyContrast), PaddockPalette.Hex(accent));
        }

        [Test]
        public void Melange_BornesEtMilieu()
        {
            Assert.That(PaddockPalette.Mix(PaddockPalette.Asphalt, PaddockPalette.Sticker, 0f), Is.EqualTo(PaddockPalette.Asphalt));
            Assert.That(PaddockPalette.Mix(PaddockPalette.Asphalt, PaddockPalette.Sticker, 2f), Is.EqualTo(PaddockPalette.Sticker));
            Assert.That(PaddockPalette.Backing.R, Is.InRange(0.8f, 0.9f));
        }

        [Test]
        public void Vocabulaire_UnVerbeDeDepart_PasDeJouer()
        {
            Assert.That(PaddockVocabulary.StartVerb, Is.EqualTo("Au départ !"));
            foreach (var label in PaddockVocabulary.ButtonLabels)
            {
                Assert.That(label, Does.Not.Contain("Jouer").IgnoreCase, label);
                Assert.That(label.Length, Is.LessThanOrEqualTo(PaddockVocabulary.MaxButtonLength), label);
                Assert.That(label, Does.Not.Contain("—"), label);
            }
            Assert.That(PaddockVocabulary.ButtonLabels.Distinct().Count(), Is.EqualTo(PaddockVocabulary.ButtonLabels.Length));
        }

        [Test]
        public void Sponsors_InventesCourtsEtDistincts()
        {
            Assert.That(PaddockVocabulary.Sponsors.Length, Is.GreaterThanOrEqualTo(4));
            Assert.That(PaddockVocabulary.Sponsors.Distinct().Count(), Is.EqualTo(PaddockVocabulary.Sponsors.Length));
            foreach (var s in PaddockVocabulary.Sponsors)
            {
                Assert.That(s, Is.EqualTo(s.ToUpperInvariant()));
                Assert.That(s.Length, Is.LessThanOrEqualTo(14), s);
            }
        }

        [Test]
        public void LettrageDeTitre_SeulementDesGlyphesAutorises()
        {
            var texts = PaddockVocabulary.ButtonLabels.Concat(PaddockVocabulary.Sponsors).Append(Brand.Tagline.ToUpperInvariant());
            foreach (var text in texts)
            foreach (char c in text)
                Assert.That(PaddockVocabulary.DisplayGlyphs, Does.Contain(c.ToString()), $"« {c} » dans « {text} »");
        }

        [Test]
        public void Police_EmbarqueeAvecSaLicence()
        {
            Assert.That(File.Exists(FontPath), Is.True, FontPath);
            var licence = Path.Combine(Path.GetDirectoryName(FontPath), "LuckiestGuy-LICENSE.txt");
            Assert.That(File.ReadAllText(licence), Does.Contain("Apache License"));
        }

        [Test]
        public void Police_DessineTousLesGlyphesAutorises()
        {
            var cmap = TrueTypeCmap.CodePoints(FontPath);
            foreach (char c in PaddockVocabulary.DisplayGlyphs)
                Assert.That(cmap, Does.Contain((int)c), $"« {c} » (U+{(int)c:X4}) absent de Luckiest Guy");
        }

        [Test]
        public void Mouvement_DecolleTientPuisRecolleSec()
        {
            Assert.That(PaddockMotion.Peel(0f), Is.EqualTo(0f));
            Assert.That(PaddockMotion.Peel(0.3f), Is.InRange(0.01f, 0.99f));
            Assert.That(PaddockMotion.Peel(0.8f), Is.EqualTo(1f));
            Assert.That(PaddockMotion.Peel(1.05f), Is.InRange(0f, 1f));
            Assert.That(PaddockMotion.Peel(2f), Is.EqualTo(0f));
            Assert.That(PaddockMotion.Peel(PaddockMotion.Period + 0.8f), Is.EqualTo(1f), "périodique");
            Assert.That(PaddockMotion.Peel(-PaddockMotion.Period + 0.8f), Is.EqualTo(1f), "temps négatif");
        }

        [Test]
        public void Mouvement_RecolleBienPlusVitequIlNeDecolle()
        {
            // Mesure les durées de montée et de descente par échantillonnage.
            float up = 0f, down = 0f, dt = 0.001f, prev = 0f;
            for (float t = dt; t < PaddockMotion.Period; t += dt)
            {
                float v = PaddockMotion.Peel(t);
                if (v > prev + 1e-6f) up += dt;
                else if (v < prev - 1e-6f) down += dt;
                prev = v;
            }
            Assert.That(down, Is.LessThan(up * 0.5f));
            Assert.That(up + down, Is.LessThan(PaddockMotion.Period * 0.5f), "collé la majeure partie du temps");
        }
    }
}
