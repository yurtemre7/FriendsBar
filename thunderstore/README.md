# Friends Bar

See your friends' stamina bars, extra stamina and effects such as hunger or injury, in a corner of the screen, above their heads, or both.

![Two pretend friends in the airport. The list at the top left shows their bars, with an arrow, distance and height beside them, and one also has a bar above their head.](https://raw.githubusercontent.com/yurtemre7/FriendsBar/main/docs/images/corner-and-overhead.jpg)

![Close-up of the corner list: a friend 30 metres away and 6 metres higher, and a dead friend without an arrow.](https://raw.githubusercontent.com/yurtemre7/FriendsBar/main/docs/images/corner-list.jpg)

The friends in these pictures are the pretend ones from the Preview setting.

- **Only you need the mod.** Your friends can play without it.
- **Exact numbers.** `64 / 80%  +20%` means that 64% of the whole bar is left, effects limit it to 80%, and there is 20% extra stamina. Each effect shows its own percentage. Your own bar gets the same numbers, which you can turn off.
- **Find your friends.** The corner list shows how far away each friend is, an arrow towards them, and how far above or below you they are. You can turn this off.
- **Rescue countdown.** See how many seconds are left to help a passed-out friend, and how much healing wakes them. You can turn this off.
- **Messages that follow the rescue.** From `Mika is about to pass out` to `Ben is carrying Mika` and `Mika is awake again`. You can turn them or only their sound off.
- **Is help coming?** While you're passed out, a line says who is nearest and whether they are getting closer, such as `Ben is getting closer, 21 m`. You can turn this off.
- **Pings you can't miss.** When a friend pings something out of your view, an arrow at the edge of the screen shows which way to turn. You can turn this off.
- **Fall callouts.** After a big fall, a message says how far, such as `Mika fell 43 m`. You can turn this off.
- **Awards after the climb.** The end screen says who had the biggest fall, carried friends the longest, or passed out or died the most. You can turn this off.
- **Item weight.** Look at an item to see how much it weighs, such as `7.5kg`, including what is in a backpack. 1kg takes up 1% of your bar. You can turn this off.
- **Press F7** to step through the corner list, bars above heads, both and off.

Made for PEAK 3.2.0. The bars have been tried in the game with pretend friends, but not yet in a lobby with real ones. If something looks wrong, please [open an issue](https://github.com/yurtemre7/FriendsBar/issues).

## Installing

With a mod manager, choose **Install with App** on this page and start PEAK from the manager. It installs BepInExPack PEAK for you.

To install by hand, follow the [step-by-step tutorial](https://github.com/yurtemre7/FriendsBar#installing).

## Checking the file

You can check that the mod's file is the published one, and that it was made from the public source code. [Checking the files](https://github.com/yurtemre7/FriendsBar#checking-the-files) on GitHub explains how and has a script for it.

## Settings

Start PEAK with the mod once. Then change the settings in your mod manager's config editor, or in `BepInEx/config/yurtemre7.FriendsBar.cfg`. Changes apply the next time you start the game.

You can choose the corner, the size, the key, how far away bars above heads are shown, and whether numbers on friends' bars and your own, distance and direction, the rescue countdown, what helps, the line while you're passed out, alerts and their sound, fall callouts, awards, ping hints and item weights are shown. Turn on `Preview` to try the bars alone: it adds two pretend friends that only you can see. All settings are listed [on GitHub](https://github.com/yurtemre7/FriendsBar#settings).
