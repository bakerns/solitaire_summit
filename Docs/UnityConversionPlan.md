# Unity Conversion Plan

## Product Direction

SolitaireSummit is a portrait-mobile skill game with timed rounds. The moment-to-moment gameplay should feel close to Puzzle Pyramid: fast visual scanning, matching exposed tile halves, draw-pile pressure, streak scoring, recycle penalties, and time-bonus optimization.

The long-term app flow should support a level-based progression map similar in structure to Candy Crush or Royal Match, but not in visual style. The level flow is a progression reference only, not an art direction reference.

Initial scope: Standard mode only.

## Platform

- Target platform: portrait mobile only.
- Build UI and board layout around phone safe areas first.
- Tablet/desktop support is not a priority for the initial conversion.
- Preserve deterministic gameplay logic so each level/puzzle can be reproduced from a seed or fixed tile order.

## Art Direction

The current PNG assets are reference assets, not final art.

Use them initially to preserve behavior and ship a playable prototype quickly, then regenerate sharper 2D assets based on the current shapes:

- spade
- club
- diamond
- heart
- fleur
- star
- tile backs
- score pop numbers
- core UI buttons

Likely asset direction:

- crisp 2D vector-like sprites exported as PNG or generated as Unity sprites,
- clean mobile readability at small tile sizes,
- stronger shape silhouettes than the current assets,
- effects handled in Unity with animation, particles, glow, scale, and shaders where useful.

The player-facing style should avoid looking like Candy Crush or Royal Match.

## Animation Strategy

Do not use the current Adobe After Effects redraw frame exports as final assets. Use them only as timing/composition references.

Rebuild animation in Unity:

- tile drag lift, hover, snap, and bounce-back,
- match clear convergence and score pop,
- complete-tile clear,
- draw from stock to waste fan,
- waste fan shifting,
- recycle/redraw back into stock,
- streak and score feedback,
- final bonus sequence,
- overlay entrance/exit.

Use procedural Unity animation so the feel can be tuned in-engine. A tween library such as DOTween would be reasonable if approved; otherwise use coroutines/AnimationCurves.

## Animation Reference Workflow

Videos of Puzzle Pyramid animations will be useful. Codex can inspect local video files or frame snapshots if they are placed in the workspace or attached in the chat.

Best inputs:

- short clips, 3-10 seconds each,
- one clip per interaction when possible,
- examples of draw, recycle, match, streak, score pop, timer pressure, level start, and level complete,
- frame snapshots for key animation poses if videos are unavailable.

When analyzing clips, extract:

- timing in milliseconds,
- motion arcs,
- easing feel,
- scale/rotation changes,
- particle/glow usage,
- UI sequencing,
- perceived game feel priorities.

## Gameplay MVP

The first Unity milestone should be a playable Standard round with placeholder/prototype visuals:

1. Pure C# core model.
2. EditMode tests for rules and scoring.
3. Deterministic deck and tile order.
4. Portrait board layout.
5. Tile sprites on pyramid.
6. Stock/waste fan.
7. Tap and drag matching.
8. Complete tile clearing.
9. Hold slot.
10. Single undo.
11. Timer.
12. Score, streak, recycle penalty, completion/time/remaining bonuses.
13. End-of-round score breakdown.

The MVP does not need final menus, final level map, monetization, accounts, leaderboards, or final art.

## Level Strategy

The 100 existing puzzle seeds are development content. They are useful for testing, tuning, and prototyping the level-selection pipeline, but they should not be treated as final launch content yet.

Each puzzle/level should eventually have a difficulty score based on its starting arrangement:

- pyramid tile order,
- stock order,
- complete tile placement,
- exposed early options,
- draw/recycle pressure,
- match scarcity,
- hold usefulness,
- solvability,
- expected score distribution by bot skill tier,
- time pressure and likely completion time.

Recommended level pipeline:

1. Generate or curate candidate tile orders.
2. Run deterministic validation to confirm legal deck composition and reproducibility.
3. Run solver/bot simulations against each candidate.
4. Store puzzle metadata:
   - seed or explicit tile order,
   - difficulty score,
   - target score,
   - expected score bands,
   - solvability/completion stats,
   - tags such as easy-open, redraw-heavy, hold-important, streak-friendly.
5. Build levels by selecting puzzle candidates that match progression targets.
6. Tune player-facing target scores separately from raw solver difficulty.

Open design decision: whether final levels should be seed-generated at runtime, fixed explicit tile orders, or seed IDs backed by a generated catalog. For skill-game fairness and reproducibility, fixed explicit tile orders or versioned seed catalogs are probably safest.

## Immediate Implementation Order

1. Copy/import essential reference assets into Unity.
2. Convert current Lua catalogs to a Unity-readable data format for tests.
3. Port pure core logic:
   - RNG
   - deck builder
   - board layout
   - match rules
   - scoring
   - progress/star thresholds
4. Add C# EditMode tests using known Lua/Python outputs.
5. Build a prototype gameplay scene with static tile views.
6. Add input and move application.
7. Add procedural animations.
8. Add level result and score breakdown UI.
9. Iterate art/animation quality.
