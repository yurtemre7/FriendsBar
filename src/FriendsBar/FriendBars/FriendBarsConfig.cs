using BepInEx.Configuration;
using UnityEngine;

namespace FriendsBar.FriendBars;

internal sealed class FriendBarsConfig
{
    private const string Section = "Friend stamina bars";

    internal ConfigEntry<BarPlacement> Placement { get; }
    internal ConfigEntry<KeyCode> SwitchKey { get; }
    internal ConfigEntry<ScreenCorner> Corner { get; }
    internal ConfigEntry<float> Scale { get; }
    internal ConfigEntry<float> OverheadRange { get; }
    internal ConfigEntry<bool> Percentages { get; }
    internal ConfigEntry<bool> OwnBarNumbers { get; }
    internal ConfigEntry<bool> DistanceAndDirection { get; }
    internal ConfigEntry<bool> RescueCountdown { get; }
    internal ConfigEntry<bool> RescueAdvice { get; }
    internal ConfigEntry<bool> HelpLine { get; }
    internal ConfigEntry<bool> Alerts { get; }
    internal ConfigEntry<bool> AlertSound { get; }
    internal ConfigEntry<bool> FallCallouts { get; }
    internal ConfigEntry<bool> ClimbAwards { get; }
    internal ConfigEntry<bool> PingHints { get; }
    internal ConfigEntry<bool> ItemWeight { get; }
    internal ConfigEntry<bool> Preview { get; }
    internal ConfigEntry<KeyCode> NextSceneKey { get; }

    internal FriendBarsConfig(ConfigFile config)
    {
        Placement = config.Bind(
            Section, "Placement", BarPlacement.Corner,
            "Where friends' stamina bars appear: in a screen corner, above their heads, both or off.");
        SwitchKey = config.Bind(
            Section, "Switch key", KeyCode.F7,
            "Steps through the placements while playing.");
        Corner = config.Bind(
            Section, "Corner", ScreenCorner.TopLeft,
            "Which screen corner holds the list.");
        Scale = config.Bind(
            Section, "Scale", 0.6f,
            new ConfigDescription(
                "Size of friends' bars. 1 is the size of your own bar.",
                new AcceptableValueRange<float>(0.2f, 1.5f)));
        OverheadRange = config.Bind(
            Section, "Overhead range", 30f,
            new ConfigDescription(
                "How far away, in the game's metres, bars above heads are still shown.",
                new AcceptableValueRange<float>(1f, 500f)));
        Percentages = config.Bind(
            Section, "Percentages", true,
            "Show stamina, extra stamina and effects as numbers. 64 / 80% means 64% of the whole bar is left, "
            + "and effects such as hunger limit it to 80%.");
        OwnBarNumbers = config.Bind(
            Section, "Numbers on your own bar", true,
            "Show the same numbers on the game's own stamina bar. Also works while friends' bars are off.");
        DistanceAndDirection = config.Bind(
            Section, "Distance and direction", true,
            "Show in the corner list how far away each friend is, an arrow towards them, and how far above "
            + "or below you they are. Turn it off if finding each other should stay a challenge.");
        RescueCountdown = config.Bind(
            Section, "Rescue countdown", true,
            "Show how many seconds are left to help a passed-out friend. It takes the place of their "
            + "stamina percentage.");
        RescueAdvice = config.Bind(
            Section, "What helps", true,
            "Show below a passed-out friend's bar how much healing wakes them, and whether they may wake up "
            + "without help.");
        HelpLine = config.Bind(
            Section, "Is help coming", true,
            "While you're passed out, show below the game's timer which friend is nearest and whether they "
            + "are getting closer. Also works while the bars are off.");
        Alerts = config.Bind(
            Section, "Alerts", true,
            "Show a message when a friend is about to pass out, passes out, is carried, wakes up or dies, "
            + "where the game tells you who joined or left. Also works while the bars are off.");
        AlertSound = config.Bind(
            Section, "Alert sound", true,
            "Play a short sound with the alerts that are bad news.");
        FallCallouts = config.Bind(
            Section, "Fall callouts", true,
            "Show a message when you or a friend falls 15 metres or more, such as \"Mika fell 43 m\". Also "
            + "works while the bars are off.");
        ClimbAwards = config.Bind(
            Section, "Awards after the climb", true,
            "Show a line for each scout on the end screen, such as \"Biggest fall: 43 m\". Also works while "
            + "the bars are off.");
        PingHints = config.Bind(
            Section, "Ping hints", true,
            "When a friend pings something out of your view, show an arrow at the edge of the screen with "
            + "their name and the distance. Also works while the bars are off.");
        ItemWeight = config.Bind(
            Section, "Item weight", true,
            "Show how much an item weighs next to its name when you look at it. 1kg takes up 1% of your "
            + "stamina bar. A backpack's weight includes what is in it. Also works while the bars are off.");
        Preview = config.Bind(
            Section, "Preview", false,
            "For trying the mod alone: adds pretend friends near you, who only you can see. It starts with a "
            + "tour of two minutes. The keys 1 to 8 on the number pad each show one moment for as long as you "
            + "like, such as a friend who needs help, and 0 goes back to the tour.");
        NextSceneKey = config.Bind(
            Section, "Preview next scene key", KeyCode.F8,
            "With Preview on, goes to the next scene. Works without a number pad.");
    }
}
