# Identité « paddock en autocollants »

Refonte du 4 décembre 2026 (branche `claude/identite-*`). Elle remplace l'habillage d'interface « arcade sportif » (carbone
et rouge, Saira Condensed) ; les pilotes, karts, circuits et objets ne changent pas. Toute l'interface (écran de marque,
écran titre, menus, fenêtres, HUD, podium) se lit comme la planche d'autocollants d'un paddock de karting : plaques de
numéro de course, bandes de damier, sponsors inventés, autocollants à bord blanc découpé dont un coin se décolle.

Le code de l'identité est rassemblé dans `Assets/TurboPattes/Game/UI/Theme/` :

| Fichier | Rôle |
|---|---|
| `PaddockPalette.cs` | Palette, contrastes WCAG, couleur du texte par surface (code pur, testé) |
| `PaddockVocabulary.cs` | Verbes et libellés, sponsors, glyphes autorisés, chemin de la police (code pur, testé) |
| `PaddockMotion.cs` | Mouvement au repos : le coin qui se décolle (code pur, testé) |
| `StickerKit.cs` | Dessin IMGUI : forme d'autocollant, bord découpé, coin décollé, damier, lettrage détouré |

`UiKit` s'appuie dessus (boutons, fiches, plaques, logo, plaques de numéro, autocollants de sponsor) ; les écrans
(`MainMenu`, `SettingsScreen`, `Hud`, `Podium`, `Tutorial`, `BrandScreen`) n'utilisent que `UiKit`.

## Les cinq choix

| Choix | Décision | Où |
|---|---|---|
| Matière | Vinyle d'autocollant : aplats francs, bord blanc découpé, ombre courte, dos gris visible quand un coin se décolle ; damier et plaques de numéro de course | `StickerKit.Sticker`, `UiKit.Card`, `UiKit.NumberPlate` |
| Lettrage | **Luckiest Guy** (Astigmatic, Apache 2.0), embarquée avec sa licence (`Resources/Fonts/LuckiestGuy-LICENSE.txt`), toujours en capitales ; chiffres et texte courant restent en Saira Condensed (chiffres à chasse fixe) | `PaddockType.Display`, `UiKit.Big`, `DisplayMedium`, `DisplaySmall` |
| Forme des boutons | Autocollant à coins arrondis, bord blanc, coin bas droit décollé ; le bouton actif est cerclé d'asphalte avec une flèche rouge | `UiKit.Button` |
| Vocabulaire | « Au départ ! » remplace « Jouer », « En piste ! » lance la course ; « Repartir », « Revanche ! », « Étape suivante » ; sponsors inventés (GRIPOU, PNEUS PAPOU, VROUM COLA, TURBO MIEL…) | `PaddockVocabulary` |
| Mouvement au repos | Le coin du bouton « Au départ ! » se décolle doucement (0,55 s), reste levé, puis se recolle d'un coup sec (0,12 s), toutes les 4,5 s | `PaddockMotion.Peel` |

## Palette

| Rôle | Couleur | Texte posé dessus |
|---|---|---|
| Rouge course | `#F23827` | aucun texte courant : 3,9:1 avec le blanc et 4,4:1 avec l'asphalte, donc rouge réservé aux plaques de numéro, au logo, aux gros bandeaux et aux repères |
| Jaune paddock | `#FFD23F` | asphalte (11,9:1) ; action principale, sélection, joueur dans les classements |
| Asphalte | `#1B1B1B` | blanc, jaune |
| Bleu télémétrie | `#3FA9F5` | asphalte (6,7:1) ; gain de temps, objet |
| Blanc d'autocollant | `#FFFFFF` | asphalte ; texte secondaire en asphalte adouci (≥ 4,5:1 sur blanc et sur jaune) |

Les tests `tests/TurboPattes.Tests/Theme/PaddockThemeTests.cs` vérifient la palette exacte, les contrastes, le
vocabulaire (pas de « Jouer », longueur des libellés), la présence de chaque glyphe autorisé dans la police (lecture de sa
table `cmap`), la licence et le mouvement.

## Coût

Tout est dessiné en IMGUI avec `GUI.DrawTexture` sur des textures créées une fois (blanc, triangle, damier 2 × 2) :
aucune texture ni matériau créé à l'image. Le passage en capitales du lettrage est mis en cache.

## Captures

`~/dev/_identites/turbo-pattes-avant-apres.png` (avant en haut, après en bas).
