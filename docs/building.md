# Building and releasing

## Building

Requires the [.NET SDK](https://dotnet.microsoft.com/en-us/download) 10 or newer.

1. Copy `Config.Build.user.props.template` to `Config.Build.user.props`. This file is ignored by git.
2. If PEAK isn't in the default Steam folder, set `PEAKGameRootDir` in it. If BepInEx is in a mod manager profile, set `PEAKBepInExDir` to that profile's `BepInEx` folder.
3. Run `dotnet build`. The mod is copied to `BepInEx/plugins/`.

The mod uses PEAK's own classes, so it only builds on a computer with the game installed.

`dotnet test tests/FriendsBar.Tests` runs the unit tests, which don't need the game.

`dotnet build -c Release` also creates a Thunderstore package in `artifacts/thunderstore/`.

## Releasing a new version

You need a computer with PEAK installed and the project [set up for building](#building). GitHub can't build the mod, because it doesn't have the game's files.

1. Change the code and try it in the game.
2. Choose the new version number: `0.2.1` for a fix, `0.3.0` for something new. A number can be used only once on Thunderstore.
3. Set it in `<Version>` in `src/FriendsBar/FriendsBar.csproj`.
4. Add an entry at the top of `CHANGELOG.md`. It becomes the text of the GitHub release:

   ```
   ## [0.2.1] - 2027-01-31

   - Fixed the bars being in the wrong corner.
   ```

5. Run `dotnet test tests/FriendsBar.Tests`, then `dotnet build -c Release`.
6. Delete the old zip in `package/` and copy the new one there from `artifacts/thunderstore/release/`.
7. Commit everything and merge it into `main`.

The **Release** workflow then creates the GitHub release with this zip and one for manual installs, and uploads this zip to Thunderstore, using the repository secret `THUNDERSTORE_TOKEN`. Players can only [rebuild the published file](checking-the-files.md#rebuild-from-the-source) if the zip was built from exactly the code you commit, so build it last. Look at the workflow's result in the [Actions tab](https://github.com/yurtemre7/FriendsBar/actions). If it fails, the log says why, and you can run it again there. A push that keeps the version number publishes no new version.

### Nexus Mods

The workflow can also add each new version to a Nexus Mods page. The page and its first file have to be made by hand. Until the first two of these are set in the repository's [Actions secrets and variables](https://github.com/yurtemre7/FriendsBar/settings/secrets/actions), it skips Nexus Mods:

| Name | Kind | Value |
| --- | --- | --- |
| `NEXUSMODS_API_KEY` | Secret | Your personal key from [Nexus Mods' API key page](https://www.nexusmods.com/settings/api-keys) |
| `NEXUSMODS_FILE_ID` | Variable | The file ID, shown under **Advanced** beside the file in the page's **Files** tab |
| `NEXUSMODS_MOD_ID` | Variable | The mod ID, shown in the same place. Without it, only the changelog on Nexus Mods is left out |

The zip for Nexus Mods is the one for manual installs from the GitHub release, under another name. It holds `BepInEx/plugins/yurtemre7.FriendsBar.dll`, so players can put it straight into the game folder. The workflow makes it from the zip in `package/`. The page's description and pictures don't change by themselves.
