# Friends' stamina bars: design

Status: approved.

## Intent

See how much stamina, extra stamina and which status effects each friend has, so it is clear who needs help or a rest. Only the player who wants the bars needs the mod.

## What the player sees

```
 Corner list                       Above a friend's head
 Mika
 [#########-----|hunger|inj]            Mika
 [####] extra                      [######---|cold]
 Sam   (passed out)                [###] extra
 [--------------|injury    ]
```

- One entry per friend: name, stamina bar with status effects taking up part of it, and an extra stamina bar that is hidden while empty.
- **Corner list:** every friend in the lobby at any distance, in a stable order. Top left by default.
- **Above heads:** bars over friends who are in view and within 30 metres.
- Passed-out and dead friends stay in the list, dimmed and labelled.
- The bars hide together with the game's own HUD. You are not in your own list. When spectating, the friend being watched is left out, because the game's main bar already shows them.

## Settings (BepInEx config)

| Setting | Default | Meaning |
| --- | --- | --- |
| Placement | Corner | Corner, Overhead, Both or Off |
| Switch key | F7 | Steps through the placements in game |
| Corner | TopLeft | Which corner holds the list |
| Scale | 0.6 | Bar size relative to the game's own bar |
| Overhead range | 30 | Metres |
| Percentages | On | Stamina, extra stamina and each effect as numbers, measured against the whole bar |
| Preview | Off | Also shows your own bar and two pretend friends with changing values, for testing alone |

## Goals and non-goals

- Read only: no network messages, no gameplay changes.
- Not included: friends' inventories, run statistics.
- It must never break the game's own stamina bar.

## Approaches

1. **Copy the game's own bar at runtime and point the copy at a friend (chosen).** Matches the game's look and contains the icons for all status effects. A game update that reworks the bar could break it.
2. Draw simple bars ourselves. Less exposed to updates, but looks foreign and needs its own icons.
3. Depend on or fork an existing mod. Fastest, but adds features nobody asked for and ties us to someone else's code.

Placement was the user's decision: both, with a setting.

## How it works

Checked by reading PEAK 3.2.0's code, not yet in the running game:

- Every client receives each player's stamina and extra stamina continuously, and status effects when they change.
- The game's bar component always shows the watched character, so the copy keeps the visuals but drives them with our own component.

Parts: a bar that draws one character, a corner list and an overhead view that both use it, and the settings. Missing game UI is logged once and turns the feature off instead of throwing every frame.

## Testing

- Unit tests for the logic that does not need Unity: placement switching, who is listed, bar widths.
- Alone in the game: the mod loads, and Preview shows bars that match the game's own bar.
- With one friend, who does not need the mod: both placements, eating, injury, extra stamina, passing out, leaving and rejoining.
