# SolitaireSummit

A Unity solitaire-adjacent tile matching game.

## Codex Workflow

Codex should work from this project root:

```text
/Users/nicholasbaker/SolitaireSummit
```

Keep core rules independent from Unity scene objects so they can be tested quickly. Unity-specific scripts should handle presentation, input, animation, audio, and scene wiring.

## Suggested Layout

```text
Assets/
  Scripts/
    Core/
    Data/
    UnityView/
  Tests/
    EditMode/
    PlayMode/
LegacyLua/
Docs/
```

## Lua Migration

Place existing Lua source in `LegacyLua/`. Port behavior into pure C# classes under `Assets/Scripts/Core/`, then add Unity-facing MonoBehaviours under `Assets/Scripts/UnityView/`.
