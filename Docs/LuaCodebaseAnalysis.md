# Lua Codebase Analysis

Source project: `/Users/nicholasbaker/Lua/solitaire_summit`

Unity project: `/Users/nicholasbaker/SolitaireSummit`

## Executive Summary

The existing project is a Solar2D/Corona implementation of a Pyramid Solitaire-style tile matching game. The strongest path into Unity is not a direct scene-by-scene port. The gameplay rules are small and portable, while the Corona `scenes/game.lua` file combines rules, layout, UI, animation, input, state restoration, sound, haptics, and overlays.

Port the pure rules first, then rebuild the Unity presentation around them. The existing PNG tile art, UI images, WAV sounds, and puzzle catalog can be reused initially. The Adobe After Effects redraw animation exports should be treated as reference only and replaced with procedural Unity tween animation.

## Project Inventory

- Lua gameplay/app code: about 10.5k lines outside the native runner snapshot.
- Main entry: `main.lua`.
- Main gameplay scene: `scenes/game.lua`.
- Pure or mostly pure systems:
  - `game/engine.lua`
  - `game/scoring.lua`
  - `game/board_layouts.lua`
  - `game/playfield_layout.lua`
  - `levels/progress.lua`
  - `levels/daily_progress.lua`
  - `levels/puzzle_selector.lua`
- Offline validation/simulation:
  - `offline_simulation/engine.py`
  - `offline_simulation/optimal_solver.py`
  - `offline_simulation/bot_runner.py`
- Assets:
  - `assets/tiles`: 19 tile PNGs at 161x240.
  - `assets/ui`: logo, buttons, labels, score pop images.
  - `assets/audio`: 8 short WAV event sounds.
  - `assets/animations`: large redraw frame exports, about 27 MB.
- Data:
  - `data/puzzle_catalog.lua`: 100 seeded puzzles.
  - `data/standard_sections.lua`: 20-level difficulty ramp.
  - `data/standard_level_catalog.lua`: generated catalog groups.

## Current Game Rules

- Board is a 7-row pyramid with row counts `{1,2,3,4,5,6,7}` for 28 pyramid tiles.
- Draw pile count is 24, making 52 total tiles.
- Shapes are `spade`, `club`, `diamond`, `heart`, `fleur`, `star`.
- Non-complete tiles are generated as left/right pairs of the same shape.
- Complete tiles are single clearable tiles; default count is 4.
- A valid pair match requires:
  - same shape,
  - one `left` and one `right`,
  - neither tile removed,
  - neither tile `complete`.
- Covered pyramid tiles are blocked.
- Waste/fan exposes only the top visible tile.
- A special partial exposure rule allows matching a blocked tile only when it is covered by exactly the dragged matching tile.
- Complete tiles can be tapped/cleared when exposed.
- Drawing from stock moves up to 3 tiles to waste and resets streak.
- Recycling waste back to stock applies redraw penalty if score is positive.
- Hold area accepts one exposed non-complete tile when enabled.
- Undo is single-use and restores board, stock, waste, hold, draw fan, score, and exposure state.

## Scoring Rules

Default scoring:

- Match or complete clear: 50 points.
- Consecutive streak bonus: +50 per streak step after the first.
- Streak cap: 250.
- Redraw/recycle penalty: 50.
- Board completion bonus: 1000.
- Remaining tile bonus: 50 per remaining non-removed tile.
- Time bonus: 10 points per remaining second.

Manual end or timeout with an uncleared board applies partial time bonus proportional to pyramid progress.

Standard mode star thresholds:

- 1 star: final score >= target score.
- 2 stars: final score >= halfway between target and approximate score.
- 3 stars: final score >= approximate score.

## Modes And Progression

- Standard mode launches the highest unlocked level.
- Standard level selection uses a generated puzzle bank, recent seed avoidance, target difficulty, tolerance, and section rules.
- There is currently one standard section with 20 levels and difficulty ramp from 19 to 100.
- Daily mode uses the current local date as a seed and blocks replay after a daily has started.
- Debug seed and redraw-test flows exist in the Lua app and should be developer-only in Unity.

## Animation Findings

The Lua project has two animation strategies:

- Procedural Corona tweens for tile drag, fan dealing, match pops, score movement, overlay entrance, undo, hold, and draw stack pulse.
- Exported PNG frame sequences for redraw/recycle tests.

Unity should rebuild these as procedural animation:

- Use a tween library or custom coroutines for position, scale, rotation, easing, and delayed sequences.
- Use sorting layers/order for tile stacking.
- Use particle/shader/glow effects for match clears and score arrival.
- Treat the After Effects PNG sequences as visual references, not shipping assets.

## Recommended Unity Architecture

- `SolitaireSummit.Core`
  - `TileState`, `TileShape`, `TileId`, `TileDef`
  - `BoardLayout`, `BoardSlot`, `CoverMap`
  - `DeckBuilder`, deterministic LCG RNG
  - `GameState`, stock/waste/hold/board state
  - `Move`, `MoveValidator`, `MoveApplier`
  - `ScoringState`, `ScoringRules`
  - `UndoSnapshot`
- `SolitaireSummit.Data`
  - puzzle catalog JSON or ScriptableObjects
  - section/rules/scoring config
  - sprite/audio references
- `SolitaireSummit.Presentation`
  - `TileView`
  - `BoardView`
  - `WasteFanView`
  - `HudView`
  - `OverlayView`
  - `ScoreAnimationView`
- `SolitaireSummit.Animation`
  - procedural draw/deal/recycle tweens
  - match clear and complete clear effects
  - score pop and final bonus sequences
- `SolitaireSummit.Services`
  - audio
  - haptics
  - save/progress
  - time/timer

## First Porting Milestones

1. Import only essential assets: tile PNGs, UI logo/buttons if needed, WAV sounds, font.
2. Convert catalogs from Lua to JSON or ScriptableObjects.
3. Port deterministic RNG, deck build, pyramid layout, match rules, scoring, and progress/star calculation into pure C#.
4. Add EditMode tests for deck determinism, match validity, coverage, scoring, draw/recycle, hold, undo, and final scoring.
5. Build a simple playable Unity board with static sprites.
6. Add procedural drag/tap matching, stock/waste fan, hold, undo, timer, and scoring.
7. Rebuild animation polish in Unity, starting with deal/fan and redraw/recycle.

## Confirmed Product Decisions

- Target platform is portrait mobile only.
- Initial Unity scope is Standard mode.
- Gameplay should be a timed skill-game round inspired by Puzzle Pyramid.
- Long-term app flow should use level-based progression in the structural sense of Candy Crush or Royal Match, without adopting their visual style.
- Current PNGs are reference assets; sharper 2D assets should be regenerated and tuned.
- Existing 100 puzzle seeds are development content, not final launch content.
- Each puzzle should eventually have a difficulty score based on its starting pyramid and stock order.

See `Docs/UnityConversionPlan.md` for the current implementation strategy.
