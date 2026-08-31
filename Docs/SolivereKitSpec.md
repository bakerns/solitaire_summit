# Solivere kit spec (`table-v2`)

Source of truth: `SolivereTheme`. If a screen needs a new look, change the theme, not the screen. Do not add a one-off hex.

Craft: one light, gloss as glazed candy enamel (soft wrapped volume, broad sheen, hot UL specular, inner rim catch — not posterized orbs, not jewelry metal), saturated felt (lime at the top, forest in the well), cream plaques, punchy toy-gold rims. Hyper-casual Playrix quality — crisp and studio-clean, playful substance. Cards, gold, and life carry the rest of the wheel. Not a snow world. Not a jewelry catalog. Not a candy-crush island.

## Tokens

| Token | RGB | Hex | Use |
| --- | --- | --- | --- |
| Felt | 22, 176, 82 | `#16B052` | Table mid |
| FeltDeep | 8, 92, 46 | `#085C2E` | Vignette, camera, nav |
| FeltLift | 86, 232, 118 | `#56E876` | Lit felt, grain lift |
| Ivory | 255, 250, 238 | `#FFFAEE` | Card faces, home tiles |
| Ink | 28, 21, 12 | `#1C150C` | Type on ivory plaques, tan ribbon, gold; outlines |
| Navy | 36, 48, 124 | `#24307C` | Lives/coin well rim and calendar page rim; not type |
| HeaderFelt | 0, 0, 255 | `#0000FF` | Home header felt; overlay dialog plaque face. Not Settings/Results |
| Gold | 255, 198, 48 | `#FFC630` | Sunny candy-gold type, coin, rims |
| GoldDeep | 201, 112, 8 | `#C97008` | Gold edge, shade |
| GoldHighlight | 255, 238, 168 | `#FFEEA8` | Specular and rim catch |
| Life | 226, 59, 74 | `#E23B4A` | Lives |
| LifeDeep | 140, 28, 38 | `#8C1C26` | Life wrap / BR shade |
| LifeHighlight | 255, 138, 150 | `#FF8A96` | Life specular |
| Chrome | 20, 51, 31 | `#14331F` | Dark green metal |
| ChromeRim | 255, 178, 52 | `#FFB234` | Chrome/gold rim |
| Amber | 254, 154, 20 | `#FE9A14` | Diamond / wheel enamel fill |
| AmberHighlight | 255, 200, 92 | `#FFC85C` | Amber specular |
| Sapphire | 81, 200, 252 | `#51C8FC` | Spade / gem enamel fill — not type |
| SapphireHighlight | 99, 223, 254 | `#63DFFE` | Sapphire specular |
| Amethyst | 176, 82, 230 | `#B052E6` | Jewel enamel fill |
| AmethystHighlight | 214, 150, 255 | `#D696FF` | Amethyst specular |
| Spade | 48, 156, 252 | `#309CFC` | Gameplay spade fill (existing suit) |
| SpadeDeep | 0, 60, 132 | `#003C84` | Spade rim / jigsaw seam |
| SpadeHighlight | 96, 216, 252 | `#60D8FC` | Spade specular |
| Club | 84, 204, 60 | `#54CC3C` | Gameplay club fill |
| ClubDeep | 12, 72, 12 | `#0C480C` | Club rim / jigsaw seam |
| ClubHighlight | 168, 240, 120 | `#A8F078` | Club specular |
| Diamond | 252, 120, 12 | `#FC780C` | Gameplay diamond fill |
| DiamondDeep | 120, 36, 0 | `#782400` | Diamond rim / jigsaw seam |
| DiamondHighlight | 252, 168, 36 | `#FCA824` | Diamond specular |
| Heart | 252, 60, 72 | `#FC3C48` | Gameplay heart fill |
| HeartDeep | 96, 0, 0 | `#600000` | Heart rim / jigsaw seam |
| HeartHighlight | 252, 120, 144 | `#FC7890` | Heart specular |
| Fleur | 144, 84, 240 | `#9054F0` | Gameplay fleur fill |
| FleurDeep | 36, 0, 84 | `#240054` | Fleur rim / jigsaw seam |
| FleurHighlight | 192, 144, 252 | `#C090FC` | Fleur specular |
| Star | 252, 204, 36 | `#FCCC24` | Gameplay star fill |
| StarDeep | 108, 72, 0 | `#6C4800` | Star rim / jigsaw seam |
| StarHighlight | 252, 252, 60 | `#FCFC3C` | Star specular |

- Corner radius: `0.22` of the short side.
- Chrome rim: `8` px at mint resolution.
- Light: `125°` (upper-left). No second key light.

## Code mints these

`PrototypeSpriteFactory` + `SummitEnamelText`. Do not export PNGs for:

- Felt, home tiles, chrome pills
- Coin disc, life disc (until an illustrated kit piece beats them)
- Progress **fill** (felt enamel capsule; track is the approved PNG), rounded chrome
- All labels (`SummitEnamelTone` + `SolivereType` recipes). Home tiles: **Ink**.

Home play tiles: ivory square, `SummitEnamelTone.Ink`, one line. Slim raised enamel fill with a darker curved rim.

## Type pipeline

All player-facing labels are code: Fredoka Bold SDF via `SummitEnamelText.Create` (usually `CreateLogoLettering`). Shader `Solivere/Enamel SDF` is Playrix lettering craft: candy fill, **fat dark ink stroke**, upper-left hairline, contact shadow. No gold-on-ivory. No chunky jewelry bevel.

Tweak shape once in `SolivereType` constants, then pick a tone by **surface**:

| Surface | Tone |
| --- | --- |
| Ivory / cream plaque, tan ribbon | `Ink` |
| Felt, chrome, dark pill | `Gold` or `Ivory` |
| Gold button | `Ivory` or `Ink` |
| Sapphire overlay plaque (settings / results) | `Ivory` or `Gold` |
| Header-felt dialog plaque (`#0000FF`) | `Ivory` or `Gold` |

Rim is always darker than the fill. Gold fill uses an **ink** outline, not `GoldDeep`.

- `FaceTop` / `FaceBottom` — fill (subtle top-lighter gradient)
- `Outline` — fat dark stroke
- `FaceDilate` / `EnamelWeight` / `EnamelSpacing` — letter weight
- `OutlineWidth` / `OutlineSoftness` — stroke
- Shadow offsets — sit the letters on the tile

Rebuild the device after shader changes. Restart Play Mode after changing `SolivereType`.

## Illustrated kit

Home screen: ComfyUI **house** graph. Gameplay suits: ComfyUI **shapes** graph. Draw/Hold well, tile body, tile back, and the score track: house graph (`well.txt` 3:4, `tile_base.txt` / `tile_back.txt` 9:16, `progress_bar.txt` 16:9). Do not mint shape sheets in `house.json`.

Art project: `/Users/nicholasbaker/comfy` — `workflows/house.json` (home), `workflows/shapes.json` (gameplay 6×3 suit sheet). Recipes in `inputs/prompts/`. House controls are **black shape masks**. The shapes control is the **painted current Unity 6×3 sheet** — keep those jigsaw edges, upgrade enamel only. Style board is shared. Approved sprites land in `comfy/outputs/approved/` before Unity import.

| Recipe | Replaces | Notes |
| --- | --- | --- |
| Home plaque | `ui/kit/table-v2/plaque` | Pillow ivory enamel, recessed icon pad, label shelf, **thin header-felt rim `#0000FF`**. Unity draws icons and Ink type. Factory fallback if the kit PNG is missing. |
| Table field | factory `CreateFeltSprite` | Manufactured green enamel (`enamel_field`). Quiet lime→forest glaze, no cloth, no Gemini plate. Stretches to any portrait. Play / home / results share it. |
| Home header band | factory `CreateHeaderFeltSprite` | Manufactured true-blue enamel (`enamel_header`), masked to the live safe-area dock. Not painted into the table PNG. Nav stays a live dock. |
| Coin | factory disc | Header coin; must beat `CreateCoinDiscSprite` |
| Heart | factory disc | Header lives; must beat `CreateLifeDiscSprite`. Glazed hard candy like the coin: `Life` / `LifeDeep` / `LifeHighlight`. No gold rim. |
| Gear | `ui/home_screen/gear_button.png` | Gold/chrome cog |
| Chrome pill | `ui/kit/table-v2/pill` | Dark-green chrome HUD / store **button**. Gold rim. Not the gold CTA. Not the header well. |
| Gold button | `ui/buttons/button_template` | Candy-gold enamel stadium. Blank — Unity 9-slices and draws Ivory/Ink type (PLAY / YES / CLOSE). Not the chrome pill. Not jewelry. Not the Summit gel pill. |
| Tan ribbon | header lives/coin hub | Ivory enamel face, chunky navy rim `#24307C`. Capsule for 9-slice; heart/coin overlap the left cap. No inner circles, no gold rim. |
| Nav dock | factory `CreateNavSheetSprite` | One PNG (`nav.png`). Runtime crops a full-width gold rail plus four body sprites at the groove centers. The rail does not press; each tab squashes its green face only. Do not 9-slice through the grooves. Square corners, no labels. |
| Calendar | Daily Puzzle plaque icon | Desktop pad: sapphire header slab, gold binder posts, ivory page, navy page rim, dog-ear. Flat enamel date chips — not red marbles. Not a gold plaque. |
| Rocket | Missions plaque icon | Chunky diagonal toy rocket (nose UR), ivory body, life-red fins, sapphire porthole, amber flame. Unity loops a small travel along that axis in the plaque. |
| Wheel | Daily Spin plaque icon | Gold hub/rim, six jewel wedges. |
| Trophy | Leaderboard plaque icon | Candy-gold cup, sapphire cabochon. Not jewelry metal. |
| Store | Store plaque icon | Toy shopfront: felt-lift lime building on a white mint field (easy knockout), scalloped gold/life awning, sapphire windows painted on. Not ivory (washes out on the plaque). Not the kit coin. Not a hanging sign. |
| Store pouch / bag / chest / vault | `ui/store/{pouch,bag,chest,vault}` | Studio icons, not gold blobs. Felt-field SKUs with painted-on ivory panels, life-red straps, coin discs / latch gems — same enamel as calendar/rocket. Not the header coin disc. Not a coin pile. |
| Store coin stacks | `ui/store/coin_stack_{1-5}` | Bundle piles baked in Unity (`Solivere/Bake Store Coin Piles`). One cylinder mesh instanced into a settled mound; face is the HUD `coin.png` unlit; rim samples that coin’s gold ring. Contact shadow + 125° key. Not Comfy. Not Gemini. Unity draws type — no numerals, no sunburst. |
| Store bundle row | `ui/store/bundle_row` | House 16:9 kit-row chrome. Candy-gold rim, ivory right column, sapphire left well, felt-lift buy stadium with a gold lip. Blank — Unity 9-slices and draws pack name / coins / boosters / USD. One sprite for Starter, Value, Premium, Deluxe, Ultimate. Not the Missions row. Not the gold CTA alone. |
| Booster auto / streak / shuffle / time / bundle | `ui/store/booster_{auto,streak,shuffle,time,bundle}` | Studio icons: lightning with amber core, stacked-enamel flame, crossing shuffle arrows, clock with sapphire face + tick dashes, gift crate with ribbon + gem. Lives offer reuses the heart. Featured Starter Kit uses `coin_stack_1`. |
| Mission hero | `ui/kit/table-v2/mission_hero` | Landscape gold-rim felt-deep inlay. Unity 9-slices it tall for the hero (rocket + MISSIONS + timer) and short for the reward rail. Blank. Not a character scene. Not a second rail sprite. |
| Mission node | `ui/kit/table-v2/mission_node` | 1:1 ivory disc with a candy-gold rim. Blank — Unity draws the reward icon and amount. Not a treasure chest. |
| Mission row | `ui/kit/table-v2/mission_row` | Landscape ivory enamel stadium for a Missions task row. Blank — Unity draws pip / objective / progress / reward / CLAIM. No gold rim. Not a sapphire overlay sheet. Not Settings. |
| Well | `ui/gameplay/draw_area` and `hold_area` | Table inlay tray: candy-gold rounded-rect rim, recessed felt-deep pocket painted on (not a punched hole). Same sprite for Draw and Hold. Unity draws DRAW / HOLD. Not a cabin. |
| Tile base | `tile_body/summit_ivory_tile_base` | Face-up ivory card. Pillow enamel, recessed ivory pad, **thin gold inner rim**. Unity draws the suit at 73% × 84% of the tile so it comes close to the pad wall without touching. Replaces Summit gel plastic. Same silhouette as tile_back. |
| Tile back | `tiles/tile_back` | Face-down / stock card. Same ivory frame + thin gold hoop, recessed header-felt field `#0000FF`, one candy-gold jigsaw piece (no coin). Not felt-deep green. Not the Summit ice mountain. Not a second HUD coin. |
| Progress track | `ui/gameplay/progress_bar` | Landscape gold-rim ivory stadium. Empty channel — Unity 9-slices and paints a felt enamel fill (`Felt` / `FeltLift` / `ClubHighlight`). Not the Summit gel bar. |
| Dialog | `ui/kit/table-v2/dialog` | Short landscape confirmation plaque. Header-felt enamel `#0000FF` (same as the home header), candy-gold rim. Blank — Unity 9-slices the middle to grow height and draws ARE YOU SURE / titles. Not sapphire, not ice, not Settings. |
| Settings | `ui/kit/table-v2/settings` | Tall portrait sheet. Sapphire + gold **outer** rim, **three** recessed wells (no gold on the wells). Unity draws SETTINGS / MUSIC / SOUND FX / VIBRATIONS. CLOSE in the footer. Not the dialog. |
| Results | `ui/kit/table-v2/results` | Tall portrait sheet. Sapphire + gold **outer** rim, **two fat + six slim** recessed wells (eight total; last slim is TIME BONUS). Unity draws ROUND OVER in the thin header and stats in the wells. Not Settings. |
| Shapes sheet | `shape_assets_use/{shape}_{left,right,complete}` | Material-only pass. 6×3 sheet (spade/club/diamond/heart/fleur/star × left/right/complete). Silhouettes and jigsaw tabs stay the current Unity PNGs. Post `lock_shape_sheet.py` stamps original alphas. Tile body / back are house-queued separately. |

Level plaque: do **not** mint a pyramid. Unity shows one completed shape from `Assets/Resources/Solivere/shape_assets_use/` and Y-spins through all six completes (spade, club, diamond, heart, fleur, star). Store plaque: shopfront kit piece, not the header coin.

Plaque icons must match plaque enamel: glazed ivory volume, broad sheen, hot UL specular. Home tile rim is thin header-felt `#0000FF`, not gold.

Do not mint: text, cabins, clouds, level map, Level pyramid, a second header-coin *identity* (the tile-back emblem is a gold jigsaw piece, not a coin), Gemini-painted piles, a Missions overlay plaque, or a new jigsaw silhouette. HUD stays face-on `coin.png`. Bundle piles are Unity 3D instances of that disc, not house-queued. Draw/hold uses the well tray, not a cabin. Missions is a table destination (hero inlay + reward rail + ivory rows) in the Store well, not a sapphire modal and not a Store clone. Settings/results are sapphire + gold. Dialog is header-felt `#0000FF` + gold. Not ice.

## Rebuild queue (old PNGs)

Imported: `tile_base`, `tile_back`, `progress_bar`.

- Do not rebuild: `level_map/**`

## Mint prompt (paste as-is)

```
Solivere table-v2. One object, transparent PNG, no background, no UI frame.
Palette only: felt #16B052, felt-lift #56E876, ivory #FFFAEE, ink #1C150C, gold #FFC630, gold-deep #C97008, gold-highlight #FFEEA8, life #E23B4A, life-deep #8C1C26, life-highlight #FF8A96, chrome #14331F, chrome-rim #FFB234, amber #FE9A14, sapphire #51C8FC, header-felt #0000FF, amethyst #B052E6.
Light from upper-left (125°). One gloss. Glazed Playrix candy enamel (volume, sheen, hot specular, rim catch), not posterized orbs, not jewelry metal.
Hyper-casual solitaire table, Playrix craft + Solitaire restraint. No snow/mountains/ice/cabins/clouds/lanterns.
Piece: [home plaque | enamel slab | felt | coin | heart | gear | chrome pill | gold button | tan ribbon | nav dock | calendar | rocket | wheel | trophy | store | store pouch/bag/chest/vault | booster auto/streak/shuffle/time/bundle | store bundle row | mission row | well | tile base | tile back | progress bar | dialog | settings | results | shapes sheet]
```

## Gate

1. Colors match the table (eyedrop: no navy type, no ice). Sapphire / amber / amethyst are enamel fills only. Dialog face is header-felt `#0000FF`, not sapphire.
2. Light is upper-left only.
3. Reads on felt **and** on ivory.
4. Suit fills use the Spade/Club/Diamond/Heart/Fleur/Star tokens. Other new hex → bump `SolivereTheme.KitVersion` and `SolivereThemeTests`.
5. Restart Play Mode after script/token changes.
