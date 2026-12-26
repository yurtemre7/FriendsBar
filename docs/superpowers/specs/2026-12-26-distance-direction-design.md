# Distance, direction and height in the corner list: design

Status: approved.

## Intent

See where each friend is without searching for them. PEAK is a climbing game, so "60 metres away" isn't enough: it matters whether that is up, down or along the path.

## What the player sees

```
 Mika            64 / 80%
 [#########----|hunger]    ^   60 m
                          /    ▲ 52 m
```

- Beside each bar in the corner list: an arrow, the distance, and below it the height difference. In the right corners it sits on the bar's inner side.
- The arrow turns with the camera. Up means straight ahead, down means behind you.
- Height is shown from 5 metres difference. If a friend is almost directly above or below, the arrow becomes an up or down sign, because a sideways direction would jump around.
- Passed-out friends keep theirs, at full brightness, so they can be found and helped. Dead friends have none.
- While spectating, it is measured from the player being watched.
- Bars above heads don't show it, because you are already looking at that friend.

## Settings

`Distance and direction`, on by default. It can be turned off, because it makes finding lost friends easier.

## Also changed

`Overhead range` was compared with the engine's units, so its 30 "metres" were really 48 of the game's. It now uses the game's metres.

Preview's climber moves up and down, so height can be tried alone.

## Approaches

1. **Arrow, distance and height (chosen by the user).**
2. Arrow and distance: less text, but up the wall and along the path look the same.
3. Distance only: smallest, but doesn't say where to look.

## Facts it relies on

Checked by reading PEAK 3.2.0's code, not yet in the running game:

- Every client receives each living player's position at any distance.
- A dead player's body is moved far off the map. `Character.VirtualCenter` is the last living position instead, and also handles teleports.
- The game converts units with `CharacterStats.unitsToMeters` (1.6) and shows distances this way at the campfire.
