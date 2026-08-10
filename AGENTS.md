# Project Instructions

This is a Unity solitaire-adjacent tile matching game. Existing game logic may arrive from Lua and should be migrated carefully into testable C#.

Product direction: portrait-mobile timed skill-game rounds with Standard mode first. Long-term progression should be level-based, but the visual style should not mimic Candy Crush or Royal Match.

## Project Shape

- This Unity project lives at `/Users/nicholasbaker/SolitaireSummit`.
- The original Solar2D/Corona Lua project lives at `/Users/nicholasbaker/Lua/solitaire_summit`.
- Keep legacy Lua reference code under `LegacyLua/`.
- Keep pure game rules under `Assets/Scripts/Core/`.
- Keep Unity-facing scripts under `Assets/Scripts/UnityView/`.
- Keep ScriptableObjects, level data, tile definitions, and tuning assets under `Assets/Scripts/Data/` or Unity asset folders that match their purpose.
- Keep EditMode tests under `Assets/Tests/EditMode/`.
- Keep PlayMode tests under `Assets/Tests/PlayMode/` when scene or input behavior needs coverage.

## Architecture

- Prefer pure C# classes for board state, adjacency, matching rules, scoring, shuffle/solve logic, undo, and level generation.
- Use MonoBehaviours for Unity lifecycle, scene wiring, input, animation, audio, and UI coordination.
- Keep C# ports behavior-compatible with the Lua source until tests prove an intentional change.
- Avoid putting game rules directly in scene objects.
- Favor small deterministic tests for rules before adding presentation behavior.

## Unity Hygiene

- Do not edit generated folders such as `Library`, `Temp`, `Obj`, `Build`, `Builds`, `Logs`, or `UserSettings`.
- Do not commit generated solution or project files unless the user asks.
- Preserve `.meta` files for real Unity assets.
- Avoid broad asset reimports or scene rewrites unless they are needed for the requested change.

## Verification

- Run Unity EditMode tests for core rules when available.
- If Unity command-line execution is available, prefer batchmode test runs for repeatable checks.
- When tests cannot be run locally, explain the reason and name the closest manual Unity check.

## Migration Notes

- Treat `/Users/nicholasbaker/Lua/solitaire_summit` as the behavior reference unless the user says a rule should change.
- Treat current PNG assets as references for sharper regenerated 2D art, not necessarily final assets.
- Prefer procedural Unity animation over exported frame sequences.
- When porting Lua, first identify data structures, board coordinates, tile identity, match predicates, and win/loss conditions.
- Add focused C# tests around the Lua behavior before wiring into Unity views.
- Keep migrated names close to the Lua source until the behavior is stable, then clean up names only when it improves clarity.
