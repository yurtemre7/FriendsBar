<p align="center">
  <img src="docs/images/banner.jpg" alt="Friends Bar. See who needs you. Two scouts in a forest of giant trees, each with their stamina bar above their head.">
</p>

<p align="center">
  <b>A <a href="https://peak.wiki.gg/">PEAK</a> mod that shows how your friends are doing, and helps you reach them in time.</b><br>
  Only you need it. Your friends can play without it.
</p>

<p align="center">
  <a href="https://github.com/yurtemre7/FriendsBar/releases/latest"><img src="https://img.shields.io/github/v/release/yurtemre7/FriendsBar?label=version&color=57c40c" alt="Newest version"></a>
  <a href="https://thunderstore.io/c/peak/p/emredev/FriendsBar/"><img src="https://img.shields.io/badge/Thunderstore-install-23ffb0" alt="Install from Thunderstore"></a>
  <a href="https://www.nexusmods.com/peak/mods/284"><img src="https://img.shields.io/badge/Nexus%20Mods-download-d98f40" alt="Download from Nexus Mods"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/license-MIT-blue" alt="MIT License"></a>
</p>

<p align="center">
  <a href="#download">Download</a> ·
  <a href="#what-it-does">What it does</a> ·
  <a href="#installing">Installing</a> ·
  <a href="#trying-it-alone">Trying it alone</a> ·
  <a href="#settings">Settings</a> ·
  <a href="#problems">Problems</a>
</p>

## What it does

### Everyone at a glance

![Mika and Ben in a forest of giant trees, each with a bar above their head. The list at the top left shows the stamina and effects of all three friends, with an arrow, the distance and the height beside each bar.](docs/images/climbing.jpg)

Stamina, extra stamina and effects such as hunger or injury, in exact numbers. The list also says where everyone is: which way, how far, and how high above or below you. Press **F7** to switch between the list, bars above heads, both and off.

### A friend is down

![Mika lies passed out near Ben in the desert. Messages say that Mika passed out 7 metres away, and their bar counts 43 seconds and says "heal 20 to wake".](docs/images/needs-help.jpg)

You see how many seconds are left and exactly how much healing wakes them. Whoever has the least time is at the top of the list. Messages follow the whole rescue, from `Mika is about to pass out` to `Ben is carrying Mika` and `Mika is awake again`.

![Ben carries Mika along the beach, past the crashed plane. Mika's bar says "31 s (carried)" and "heal 10 to wake".](docs/images/carried.jpg)

### You are down

![You lie passed out in the shallow water. Below PEAK's own timer, a green line says "Ben is getting closer, 19 m".](docs/images/help-is-coming.jpg)

Should you hold on or give up? A line below PEAK's timer says who is nearest, and turns green once someone is getting closer or carries you.

### And the small things

| | |
| --- | --- |
| ![An arrow at the edge of the screen with Mika's name and the distance.](docs/images/ping.jpg) | ![Noa lies on the ground. A message says "Noa fell 43 m".](docs/images/fall.jpg) |
| **Pings you can't miss.** When a friend pings something behind you, an arrow shows which way to turn. | **Fall callouts.** After a big fall, a message says how far it was. |

- **Item weight.** Look at an item to see how heavy it is, such as `7.5kg`, including what is in a backpack.
- **Awards after the climb.** The end screen says who had the biggest fall, carried friends the longest, or passed out or died the most.
- **Your own numbers.** PEAK's own stamina bar gets the same numbers as your friends'.

Every part can be turned off in the [settings](#settings). [What everything means](docs/guide.md) explains each number, arrow and message.

The pictures are real ones from the game. The friends in them are the pretend scouts from [Preview](#trying-it-alone), not real players. The mod has been tried mostly with them so far, so if something looks wrong in your lobby, please [open an issue](https://github.com/yurtemre7/FriendsBar/issues).

## Download

The mod is the same on all three sites:

| Site | Good for |
| --- | --- |
| [**Thunderstore**](https://thunderstore.io/c/peak/p/emredev/FriendsBar/) | Installing and updating with a mod manager |
| [**Nexus Mods**](https://www.nexusmods.com/peak/mods/284) | Installing by hand |
| [**GitHub**](https://github.com/yurtemre7/FriendsBar/releases/latest/download/FriendsBar-manual-install.zip) | Installing by hand, and [older versions](https://github.com/yurtemre7/FriendsBar/releases) |

You also need BepInEx, the mod loader. A mod manager installs it for you.

## Installing

You need PEAK on Windows from Steam. The mod was made for PEAK 3.2.0.

### The easy way: a mod manager

1. Install a mod manager that supports PEAK, such as the [Thunderstore app](https://www.overwolf.com/app/Thunderstore-Thunderstore_Mod_Manager), and choose PEAK in it.
2. Open [Friends Bar on Thunderstore](https://thunderstore.io/c/peak/p/emredev/FriendsBar/) and choose **Install with App**. This installs BepInExPack PEAK too.
3. Start PEAK from the mod manager, not from Steam.

The mod manager also updates and removes the mod, and has an editor for its [settings](#settings).

<details>
<summary><b>Installing by hand, step by step</b></summary>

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

</details>

## Trying it alone

You don't need a lobby to see what the mod does. Set `Preview` to `true` in the [settings](#settings) and start an offline game. Pretend scouts join you: Mika, Ben and Noa. Only you can see them, nothing about them is sent to anyone, and you never really pass out.

It starts with a tour of two minutes. To stay with one moment, press a key on the number pad, or **F8** for the next one:

| Key | Scene |
| --- | --- |
| 1 | Climbing together |
| 2 | Mika is about to pass out, then needs help |
| 3 | Ben picks Mika up and carries them |
| 4 | The last seconds: one friend nearly out of time, one turning into a zombie |
| 5 | You're passed out and Ben gets closer |
| 6 | You're passed out and Ben carries you |
| 7 | Pings out of your view |
| 8 | Noa falls 43 metres |
| 0 | Back to the tour |

Stand in front of a cliff or a tree, and the climbers hold on to it. Each scene stays for as long as you like, which also makes it easy to take screenshots.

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
| Preview | false | Adds pretend friends near you, who only you can see. See [Trying it alone](#trying-it-alone) |
| Preview next scene key | F8 | Goes to the next scene while Preview is on |

## Updating

Your settings are kept when you update. The [changelog](CHANGELOG.md) lists what is new.

**With a mod manager**

1. Close PEAK.
2. Open the mod manager, choose PEAK and your profile, and go to your installed mods.
3. If Friends Bar has an update, choose **Update**.
4. Start PEAK from the mod manager.

**By hand**

1. Close PEAK. Windows can't replace the file while the game is running.
2. [Download the new zip](https://github.com/yurtemre7/FriendsBar/releases/latest/download/FriendsBar-manual-install.zip).
3. [Install it](#installing) the same way as before, and choose to replace the old file.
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

You don't have to take our word for what is in the mod. [Checking the files](docs/checking-the-files.md) shows how to scan your file for viruses, compare it with the published one, and rebuild it from the source.

## Building

[Building and releasing](docs/building.md) explains how to build the mod yourself and how new versions come out.

Created from the [PEAK BepInEx template](https://github.com/PEAKModding/BepInExTemplate).

## License

[MIT](LICENSE)
