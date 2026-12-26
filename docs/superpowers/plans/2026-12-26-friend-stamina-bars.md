# Friends' Stamina Bars Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Show each friend's stamina, extra stamina and status effects in a corner list and/or above their heads.

**Architecture:** Unity-free rules live in `BarRules.cs` and are unit tested. `FriendBar` copies the game's `BarGroup` UI (parent of `GUIManager.instance.bar`) and drives the copy from one `Character`. `FriendBarsController` decides who gets a bar and where.

**Tech Stack:** C#, BepInEx 5, Unity UI, xUnit.

**Spec:** `docs/superpowers/specs/2026-12-26-friend-stamina-bars-design.md`

## Global Constraints

- Read only: no RPCs, no writes to `Character` state, no Harmony patches.
- Defaults: Placement `Corner`, key F7, corner `TopLeft`, scale 0.6, overhead range 30, preview off.
- No game DLLs or decompiled game code in the repository.

## Review Focus

- A friend leaves or the scene changes: their bar disappears and nothing throws.
- Many small status effects: each keeps the game's minimum width, as in the game's own bar.
- Status total above 100%: the outline grows, the stamina width never goes negative.
- Player names containing rich text tags: shown literally.
- A game update moves the bar: one log entry, feature off, game bar untouched.

### Task 1: Rules

**Files:** Create `src/FriendshipPlus/FriendBars/BarRules.cs`, `tests/FriendshipPlus.Tests/*`

**Produces:** `enum BarPlacement { Off, Corner, Overhead, Both }`, `enum ScreenCorner`, `enum FriendState { Fine, PassedOut, Dead }`, and `BarRules` with `Next`, `ShowsCorner`, `ShowsOverhead`, `IsListed`, `ShowsAboveHead`, `StateOf`, `Label`, `FillWidth`, `StatusWidth`, `OutlineWidth`, `ExtraOutlineWidth`, `CornerOffset`.

- [x] Write `BarRulesTests`, run `dotnet test tests/FriendshipPlus.Tests`, see it fail to compile
- [x] Implement `BarRules`, run again, all pass, commit

### Task 2: Bars in the game

**Files:** Create `FriendBar.cs`, `FriendBarsController.cs`, `FriendBarsConfig.cs` in `src/FriendshipPlus/FriendBars/`; modify `Plugin.cs`, `README.md`, `CHANGELOG.md`

- [x] Implement `FriendBar.Create(Transform parent)` and `Show(Character)`; clone under an inactive holder and remove `StaminaBar` and `BarAffliction` before activating, so no game script runs on the copy
- [x] Implement the controller; retry after a failure, and turn the feature off after three
- [x] Build against PEAK 3.2.0 with 0 warnings and 0 errors, commit

### Task 3: In-game check

- [x] Alone with Preview on (confirmed by the user).
- [ ] In a lobby with a friend. Needs the user's PC and a second player.
