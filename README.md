# Friendship Plus

A [PEAK](https://peak.wiki.gg/) mod that improves co-op features.

## Friends' stamina bars

See each friend's stamina, extra stamina and status effects. Only you need the mod.

Press **F7** to step through a list in a screen corner, bars above heads, both and off. Settings are in `BepInEx/config/yurtemre7.FriendshipPlus.cfg` after the first start:

| Setting | Default | Meaning |
| --- | --- | --- |
| Placement | Corner | Corner, Overhead, Both or Off |
| Switch key | F7 | Steps through the placements |
| Corner | TopLeft | Which corner holds the list |
| Scale | 0.6 | Size of the bars, where 1 is the size of your own |
| Overhead range | 30 | How far away bars above heads are shown, in metres |
| Percentages | true | Shows stamina, extra stamina and effects as numbers. Each effect's percentage is inside its part of the bar. Stamina reads like `64 / 80%  +20%`: 64% of the whole bar is left, effects limit it to 80%, and there is 20% extra |
| Preview | false | For trying the bars alone: adds your own bar and two pretend friends, who stand near you as capsules only you can see |

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/en-us/download) 10 or newer.

1. Copy `Config.Build.user.props.template` to `Config.Build.user.props`. This file is ignored by git.
2. If PEAK isn't in the default Steam folder, set `PEAKGameRootDir` in it. If BepInEx is in a mod manager profile, set `PEAKBepInExDir` to that profile's `BepInEx` folder.
3. Run `dotnet build`. The mod is copied to `BepInEx/plugins/`.

Without the game installed, the project builds against Unity's public reference assemblies only, so code that uses PEAK's own classes won't compile.

`dotnet test tests/FriendshipPlus.Tests` runs the unit tests, which don't need the game.

`dotnet build -c Release` also creates a Thunderstore package in `artifacts/thunderstore/`.

Created from the [PEAK BepInEx template](https://github.com/PEAKModding/BepInExTemplate).

## License

[MIT](LICENSE)
