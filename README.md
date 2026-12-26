# Friendship Plus

A [PEAK](https://peak.wiki.gg/) mod that improves co-op features. No features are implemented yet.

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/en-us/download) 10 or newer.

1. Copy `Config.Build.user.props.template` to `Config.Build.user.props`. This file is ignored by git.
2. If PEAK isn't in the default Steam folder, set `PEAKGameRootDir` in it. If BepInEx is in a mod manager profile, set `PEAKBepInExDir` to that profile's `BepInEx` folder.
3. Run `dotnet build`. The mod is copied to `BepInEx/plugins/`.

Without the game installed, the project builds against Unity's public reference assemblies only, so code that uses PEAK's own classes won't compile.

`dotnet build -c Release` also creates a Thunderstore package in `artifacts/thunderstore/`.

Created from the [PEAK BepInEx template](https://github.com/PEAKModding/BepInExTemplate).

## License

[MIT](LICENSE)
