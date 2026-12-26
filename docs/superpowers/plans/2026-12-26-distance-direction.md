# Distance, Direction and Height Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Show where each friend is beside their bar in the corner list.

**Architecture:** `Whereabouts` (Unity-free, unit tested) turns an offset into an arrow angle and rounded metres. `PointerShapes` (Unity-free) describes the icons, and `WhereaboutsView` draws them beside a `FriendBar`. `FriendBarsController` measures the offset from the observed character, relative to the camera.

**Tech Stack:** C#, BepInEx 5, Unity UI, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-26-distance-direction-design.md`

## Global Constraints

- Read only: no RPCs, no writes to `Character` state, no Harmony patches.
- No game DLLs or decompiled game code in the repository.

## Review Focus

- Looking straight up or down: the arrow keeps the camera's heading.
- A friend straight above: an up sign, not a spinning arrow.
- A friend at the same spot: `0 m`, nothing throws.
- The game's font may lack arrow characters: icons are drawn, not typed.

### Task 1: Rules

**Files:** Create `Whereabouts.cs`, `PointerShapes.cs` in `src/FriendsBar/FriendBars/`, `tests/FriendsBar.Tests/WhereaboutsTests.cs`; modify `PretendFriend.cs`

**Produces:** `enum Pointing { Around, Up, Down }`, `Whereabouts.From(float right, float up, float forward, float metresPerUnit)` with `Pointing`, `Angle` (clockwise degrees), `Distance`, `Height`, `ShowsHeight`; `PretendFriend.ClimbedHeight(int index, float time)`

- [x] Write the tests, see them fail, implement, see them pass

### Task 2: In the corner list

**Files:** Create `WhereaboutsView.cs`; modify `FriendBar.cs`, `FriendBarsController.cs`, `FriendBarsConfig.cs`, `FriendSources.cs`, `README.md`, `thunderstore/README.md`, `CHANGELOG.md`

- [x] Implement the view, the setting and the overhead range fix
- [x] Build against PEAK 3.2.0 with 0 warnings and 0 errors

### Task 3: In-game check

- [x] Alone with Preview on: arrows, distance, height and a dead friend, seen in screenshots.
- [ ] Turning away from a friend, and standing right under one.
- [ ] In a lobby with a friend.
