# Friends Bar

A [PEAK](https://peak.wiki.gg/) mod that improves co-op features.

## Download

Friends Bar is on three sites. The mod is the same on each, so pick the one you like best:

| Site | Good for |
| --- | --- |
| [**Thunderstore**](https://thunderstore.io/c/peak/p/emredev/FriendsBar/) | Installing and updating with a mod manager |
| [**Nexus Mods**](https://www.nexusmods.com/peak/mods/284) | Installing by hand, with a zip that has the right folders inside |
| [**GitHub Releases**](https://github.com/yurtemre7/FriendsBar/releases) | Installing by hand, and finding older versions |

You also need BepInEx, the mod loader. [Installing](#installing) explains every step.

To make sure that your file is the real one, see [Checking the files](#checking-the-files).

## Friends' stamina bars

See each friend's stamina, extra stamina and effects such as hunger or injury, in a list in a screen corner, above their heads, or both.

Your friends don't need the mod, because PEAK already sends these values to every player. The bars have been tried in the game with pretend friends, but not yet in a lobby with real ones.

The corner list also shows where each friend is: how far away, in which direction, and how far above or below you.

When a friend passes out, their bar counts down the seconds left to help them and says how much healing wakes them. Messages follow the whole rescue, from `Mika is about to pass out` to `Mika is awake again`.

When you pass out yourself, a line says which friend is nearest and whether they are getting closer.

When someone falls 15 metres or more, a message says how far, such as `Mika fell 43 m`. After the climb, a note on the end screen gives everyone an award.

When a friend pings something you can't see, an arrow at the edge of the screen shows which way to turn.

![Two pretend friends in the airport. The list at the top left shows their bars, with an arrow, distance and height beside them, and one also has a bar above their head.](docs/images/corner-and-overhead.jpg)

![Close-up of the corner list: a friend 30 metres away and 6 metres higher, and a dead friend without an arrow.](docs/images/corner-list.jpg)

The friends in these pictures are the pretend ones from the [Preview setting](#settings).

## Installing

You need PEAK on Windows from Steam. The mod was made for PEAK 3.2.0.

### The easy way: a mod manager

1. Install a mod manager that supports PEAK, such as the [Thunderstore app](https://www.overwolf.com/app/Thunderstore-Thunderstore_Mod_Manager), and choose PEAK in it.
2. Open [Friends Bar on Thunderstore](https://thunderstore.io/c/peak/p/emredev/FriendsBar/) and choose **Install with App**. This installs BepInExPack PEAK too.
3. Start PEAK from the mod manager, not from Steam.

The mod manager also updates and removes the mod, and has an editor for its [settings](#settings). To install by hand instead, follow the steps below.

### 1. Get the mod

**[Download Friends Bar](https://github.com/yurtemre7/FriendsBar/releases/latest/download/FriendsBar-manual-install.zip)**. This link always gets the newest version.

You can also get the same zip from the **Files** tab of [Friends Bar on Nexus Mods](https://www.nexusmods.com/peak/mods/284).

### 2. Install the mod loader

PEAK needs BepInEx to load mods. Skip this step if you already use other PEAK mods.

1. Close PEAK.
2. Open [BepInExPack PEAK](https://thunderstore.io/c/peak/p/BepInEx/BepInExPack_PEAK/) and choose **Download**, not **Install with App**.
3. Extract the zip into a new folder, **not** into the game folder.
4. In Steam, right-click PEAK and choose **Manage > Browse local files**. This opens the game folder, the one with `PEAK.exe`.
5. Open the `BepInExPack_PEAK` folder you extracted and move everything **inside** it into the game folder.

`winhttp.dll` and the `BepInEx` folder should now be right next to `PEAK.exe`.

### 3. Install Friends Bar

1. Close PEAK. In Steam, right-click it and choose **Manage > Browse local files** to open the game folder, the one with `PEAK.exe`.
2. Open the Friends Bar zip and drag the `BepInEx` folder from it into the game folder. It joins the `BepInEx` folder that is already there, and your other mods stay.

If you have the zip that starts with `emredev-FriendsBar`, from Thunderstore or an older release, drag its `plugins` folder into the game's `BepInEx` folder instead.

The game folder should now look like this:

```
PEAK/
├── PEAK.exe
├── winhttp.dll
└── BepInEx/
    ├── core/
    └── plugins/
        └── yurtemre7.FriendsBar.dll
```

### 4. Check that it works

1. Start PEAK from Steam.
2. Open `BepInEx/LogOutput.log` in the game folder. It should contain `Plugin Friends Bar is loaded!`.
3. Join a lobby with a friend. Their bar appears at the top left.

To see the bars without a friend, turn on [Preview](#settings) and start an offline game.

## Using it

Press **F7** to step through the corner list, bars above heads, both and off.

Numbers such as `64 / 80%  +20%` mean that 64% of the whole bar is left, effects limit it to 80%, and there is 20% extra stamina. The number on each effect is how much of the bar it takes up, in percent.

The arrow beside a bar points towards that friend. Up means straight ahead of the camera, and down means behind you. Two stacked signs instead of an arrow mean the friend is almost directly above or below. The larger number is the distance, and the smaller one, shown from 5 metres, is how much higher or lower they are. Dead friends have no arrow.

Beside a passed-out friend's name is the number of seconds until they die. `43 s (carried)` means that someone is carrying them, which stops the countdown. `zombie in 20 s` means that they have so many spores that they become a zombie, and carrying them doesn't stop that. The number is orange for the last 15 seconds, and whoever has the least time left is at the top of the list. It gets shorter when nobody is left to help. A friend can also give up sooner. If you join while they are passed out, it says `under 60 s`, because PEAK doesn't tell you how much time is really left.

The line below the bar says what helps. A friend wakes up once their effects no longer fill the whole bar, so `heal 20 to wake` means that any effects have to go down by 20% of the bar. `may wake up alone` means that enough of them can go away without help, such as poison, heat or drowsiness.

While you're passed out, the line below PEAK's timer says one of these:

| Line | Meaning |
| --- | --- |
| `Ben is nearest, 41 m` | Nobody is clearly heading your way |
| `Ben is getting closer, 21 m` | Ben came at least 3 metres closer within 5 seconds. It stays until Ben moves 5 metres away again or gets no closer for 8 seconds |
| `Ben is beside you` | Ben is within about 4 metres |
| `Ben is carrying you` | The smaller text below says whether your time is paused |
| `Nobody is awake to help` | Everyone else has passed out or died, which usually makes your time run six times as fast |

The mod sees only where friends are, not what they plan, so a friend who just walks past can be "getting closer" for a moment. Distances are in a straight line.

The game's own bar shows the same numbers for you, or for the friend you're spectating.

The arrow for a ping has the friend's name, the distance to the spot and the friend's colour. It lasts 6 seconds. Once you look the right way, it points down at the spot and PEAK's own hand taps there. Pings that were in view from the start get no arrow. PEAK itself hides pings from friends who are far away, and those stay hidden.

When you look at an item, its weight is after its name, such as `(7.5kg)`. While you carry it, 1kg takes up 1% of your stamina bar. A backpack's weight includes what is in it. The number on your bar is rounded, so 7.5kg shows up there as 8. Items that weigh nothing show no weight. A few items, such as balloons and the passport you hold in the airport, weigh less than nothing and cancel out some of the weight you carry.

A message about a fall counts the metres from the highest point to where the fall ended. Tumbling on over a ledge is part of the same fall. Being carried, climbing down and floating down don't count. Friends' positions reach you with a short delay, so their falls can be off by a little.

The awards on the end screen are for the biggest fall, carrying friends the longest, passing out the most and dying the most. Whoever has none of these sees how they got through, such as `Never passed out`. The mod counts only what happens while you're playing, so if you join late, earlier events are missing.

You aren't in the list, and neither is a friend you're spectating, because the game's own bar already shows them.

## Settings

Start PEAK with the mod once, close it, then open `BepInEx/config/yurtemre7.FriendsBar.cfg` with a text editor such as Notepad. With a mod manager, use its config editor instead. Changes apply the next time you start the game.

| Setting | Default | Meaning |
| --- | --- | --- |
| Placement | Corner | Corner, Overhead, Both or Off |
| Switch key | F7 | Steps through the placements |
| Corner | TopLeft | Which corner holds the list |
| Scale | 0.6 | Size of the bars, where 1 is the size of your own |
| Overhead range | 30 | How far away bars above heads are shown, in the game's metres |
| Percentages | true | Shows the numbers on friends' bars |
| Numbers on your own bar | true | Shows the numbers on the game's own stamina bar, even while friends' bars are off |
| Distance and direction | true | Shows the distance, arrow and height in the corner list |
| Rescue countdown | true | Shows the seconds left to help a passed-out friend, in place of their stamina percentage |
| What helps | true | Shows below a passed-out friend's bar how much healing wakes them, and whether they may wake up alone |
| Is help coming | true | Shows who is nearest and whether they are getting closer while you're passed out, even while the bars are off |
| Alerts | true | Shows a message when a friend is about to pass out, passes out, is carried, wakes up or dies, even while the bars are off |
| Alert sound | true | Plays a short sound with the alerts that are bad news |
| Fall callouts | true | Shows a message when you or a friend falls 15 metres or more, even while the bars are off |
| Awards after the climb | true | Shows everyone's award on the end screen, even while the bars are off |
| Ping hints | true | Points to friends' pings that are out of your view, even while the bars are off |
| Item weight | true | Shows how much an item weighs when you look at it, even while the bars are off |
| Preview | false | Adds two pretend friends, who stand near you as capsules, and pings on surfaces around you. In a loop of two minutes, first one of them needs help, then you do. Only you can see it, and you aren't really passed out |

## Updating

Your settings are kept when you update. The [changelog](CHANGELOG.md) lists what is new.

**With a mod manager**

1. Close PEAK.
2. Open the mod manager, choose PEAK and your profile, and go to your installed mods.
3. If Friends Bar has an update, choose **Update**.
4. Start PEAK from the mod manager.

**By hand**

1. Close PEAK. Windows can't replace the file while the game is running.
2. [Download the new zip](#1-get-the-mod).
3. [Install it](#3-install-friends-bar) the same way as before, and choose to replace the old file.
4. Start PEAK.

To see which version you have, look in `BepInEx/LogOutput.log` for a line such as `Loading [Friends Bar 0.8.1]`.

## Removing

With a mod manager, uninstall the mod there. If you installed it by hand, close PEAK first.

- **Remove the mod:** delete `yurtemre7.FriendsBar.dll` from `BepInEx/plugins`.
- **Remove all mods and BepInEx:** delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and the `BepInEx` folder from the game folder.

## Problems

- **There is no `LogOutput.log`:** BepInEx isn't loading. Check that `winhttp.dll` is right next to `PEAK.exe`, not in a subfolder.
- **The log doesn't mention Friends Bar:** check that the `.dll` file itself is in `BepInEx/plugins`, not the zip.
- **The mod is loaded but there are no bars:** press F7, since they may be off, and check that a friend is in the lobby.
- **The bars disappeared after a PEAK update:** look for errors in `LogOutput.log` and [open an issue](https://github.com/yurtemre7/FriendsBar/issues) with them.
- **PEAK crashes when it starts:** the BepInExPack page suggests adding `-dx12` to the launch options.

## Checking the files

The mod is built on the author's side and not by GitHub, because building it needs PEAK's own files. You don't have to take our word for what is in it. These checks go from quick to thorough:

| Check | What it shows | What you need |
| --- | --- | --- |
| [Virus scan](#virus-scan) | Antivirus programs don't recognise anything bad. It doesn't prove that a file is safe | A browser |
| [Compare with GitHub](#compare-with-github) | Your file is the published one, and nobody changed it on the way to you | Windows |
| [Rebuild from the source](#rebuild-from-the-source) | The code in your file is the public code in this repository | PEAK and the .NET SDK |

None of them reads the code for you. The [source](src/FriendsBar) is there for that, and a free tool such as [ILSpy](https://github.com/icsharpcode/ILSpy) shows the code inside the `.dll` itself.

### Virus scan

The `.dll` of version 0.8.2 was found clean by all 69 scanners in [its VirusTotal report](https://www.virustotal.com/gui/file/d541f2ec3e768adf2f0df0cf469ac914a5314d3a44ddfb9bff4d4bc1da31bc3b) on 31 December 2026. For another version, upload `yurtemre7.FriendsBar.dll` to [VirusTotal](https://www.virustotal.com/) yourself, or use the link that the script below prints. That link only works if someone has uploaded the same file before.

### Compare with GitHub

1. Download [`verify.ps1`](https://raw.githubusercontent.com/yurtemre7/FriendsBar/main/tools/verify.ps1) (right-click, **Save link as**). It is a text file, so you can read it first.
2. Open PowerShell in the folder with the script and run:

   ```powershell
   powershell -ExecutionPolicy Bypass -File verify.ps1
   ```

It checks the mod in PEAK's default Steam folder. For a file somewhere else, such as a download or a mod manager's profile, add `-File` and the path of the `.dll` or the zip:

```powershell
powershell -ExecutionPolicy Bypass -File verify.ps1 -File "$HOME\Downloads\FriendsBar-manual-install.zip"
```

The script compares the SHA-256 of the `.dll`, because the zips on the three sites are packed differently and only the `.dll` inside is the same. It works for version 0.2.0 and newer. Without the script, run `Get-FileHash yurtemre7.FriendsBar.dll` on your file and on the one from [GitHub Releases](https://github.com/yurtemre7/FriendsBar/releases), and compare the two.

### Rebuild from the source

This needs PEAK and the [.NET SDK](https://dotnet.microsoft.com/en-us/download) 10 or newer. Add `-Rebuild`:

```powershell
powershell -ExecutionPolicy Bypass -File verify.ps1 -Rebuild
```

If PEAK isn't in the default Steam folder, also add `-PeakFolder` and the folder with `PEAK.exe`. The script downloads the source of your version, builds it in a temporary folder and compares all the code in both files. Your game folder is only read.

- **Up to version 0.8.1, the SHA-256 of your own build will be different**, even though the code is the same. Those files also hold debug data, which isn't code and comes out differently on each computer. The script therefore compares the code, texts and built-in data, and leaves out the debug data and the file's header. Newer versions have no debug data, so your build should be exactly the published file.
- **After a PEAK update**, an older version may not build anymore, or may build differently. That alone doesn't mean that something is wrong with the file.

If the script gives a warning for a file from one of the three sites, please [open an issue](https://github.com/yurtemre7/FriendsBar/issues) with its output.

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

The **Release** workflow then creates the GitHub release with this zip and one for manual installs, and uploads this zip to Thunderstore, using the repository secret `THUNDERSTORE_TOKEN`. Players can only [rebuild the published file](#rebuild-from-the-source) if the zip was built from exactly the code you commit, so build it last. Look at the workflow's result in the [Actions tab](https://github.com/yurtemre7/FriendsBar/actions). If it fails, the log says why, and you can run it again there. A push that keeps the version number publishes no new version.

### Nexus Mods

The workflow can also add each new version to a Nexus Mods page. The page and its first file have to be made by hand. Until the first two of these are set in the repository's [Actions secrets and variables](https://github.com/yurtemre7/FriendsBar/settings/secrets/actions), it skips Nexus Mods:

| Name | Kind | Value |
| --- | --- | --- |
| `NEXUSMODS_API_KEY` | Secret | Your personal key from [Nexus Mods' API key page](https://www.nexusmods.com/settings/api-keys) |
| `NEXUSMODS_FILE_ID` | Variable | The file ID, shown under **Advanced** beside the file in the page's **Files** tab |
| `NEXUSMODS_MOD_ID` | Variable | The mod ID, shown in the same place. Without it, only the changelog on Nexus Mods is left out |

The zip for Nexus Mods is the one for manual installs from the GitHub release, under another name. It holds `BepInEx/plugins/yurtemre7.FriendsBar.dll`, so players can put it straight into the game folder. The workflow makes it from the zip in `package/`. The page's description and pictures don't change by themselves.

Created from the [PEAK BepInEx template](https://github.com/PEAKModding/BepInExTemplate).

## License

[MIT](LICENSE)
