using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>
/// Adds numbers to the game's own stamina bar. Like that bar, they are about whoever is being watched,
/// which is you unless you're spectating.
/// </summary>
internal sealed class OwnBarNumbers
{
    // From the middle of the bar. Leaves room for the icons above its effects, as on friends' bars.
    private const float PercentagesHeight = 74f;
    private const float PercentagesWidth = 260f;

    private readonly List<(BarAffliction Status, TextMeshProUGUI Number)> statusNumbers = [];

    private StaminaBar? bar;
    private TextMeshProUGUI? percentages;

    internal void Show(StaminaBar gameBar, FriendValues values)
    {
        // A scene change destroys the game's bar and the numbers with it.
        if (bar != gameBar || percentages == null)
        {
            Remove();
            AddTo(gameBar);
        }

        // The game's morale boost message appears in the same place for a few seconds.
        percentages!.enabled = !gameBar.moraleBoostText.enabled;
        percentages.text = BarRules.Percentages(
            values.Stamina, values.MaxStamina, values.Extra, values.State);

        foreach ((BarAffliction status, TextMeshProUGUI number) in statusNumbers)
        {
            number.text = BarRules.StatusNumber(
                status.isPetrify ? values.Petrify : values.Statuses[(int)status.afflictionType]);
        }
    }

    internal void Remove()
    {
        if (percentages != null)
        {
            Object.Destroy(percentages.gameObject);
        }
        foreach ((_, TextMeshProUGUI number) in statusNumbers)
        {
            if (number != null)
            {
                Object.Destroy(number.gameObject);
            }
        }
        statusNumbers.Clear();
        percentages = null;
        bar = null;
    }

    /// <summary>Friends' bars are copies of the game's bar, and have numbers of their own.</summary>
    internal static void RemoveFromCopy(GameObject copy)
    {
        foreach (OwnBarNumber number in copy.GetComponentsInChildren<OwnBarNumber>(includeInactive: true))
        {
            Object.DestroyImmediate(number.gameObject);
        }
    }

    private void AddTo(StaminaBar gameBar)
    {
        bar = gameBar;
        percentages = FriendBar.CreateRowText(
            "FriendsBar percentages", gameBar.transform, Vector2.zero, PercentagesWidth, maxSize: 30f,
            TextAlignmentOptions.Right);
        RectTransform rect = percentages.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(0f, PercentagesHeight);
        percentages.gameObject.AddComponent<OwnBarNumber>();

        // The parent also holds the extra stamina bar, where petrification is shown.
        foreach (BarAffliction status in
            gameBar.transform.parent.GetComponentsInChildren<BarAffliction>(includeInactive: true))
        {
            TextMeshProUGUI number = FriendBar.CreateStatusNumber(status.rtf);
            number.gameObject.AddComponent<OwnBarNumber>();
            statusNumbers.Add((status, number));
        }
    }
}

/// <summary>Marks the numbers on the game's own bar, so copies of the bar can leave them out.</summary>
internal sealed class OwnBarNumber : MonoBehaviour;
