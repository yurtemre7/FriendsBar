using System;
using System.Linq;
using UnityEngine;

namespace FriendsBar.FriendBars;

/// <summary>
/// Adds the weight to the name the game shows for the item you look at. Only changes that text.
/// </summary>
internal sealed class HoverWeight : MonoBehaviour
{
    // What the game reports as the weight modifier of a custom run without item weight.
    private const int WeightTurnedOff = -1;

    private readonly FailureLimit failures = new();

    private FriendBarsConfig config = null!;

    internal static void AddTo(GameObject host, FriendBarsConfig config) =>
        host.AddComponent<HoverWeight>().config = config;

    // Later than every LateUpdate. The game writes the name in one of those, every frame while you climb
    // with pitons, and would otherwise replace the weight again.
    private void OnEnable() => Canvas.preWillRenderCanvases += UpdateName;

    private void OnDisable() => Canvas.preWillRenderCanvases -= UpdateName;

    private void UpdateName()
    {
        if (!config.ItemWeight.Value || failures.Blocks(Time.unscaledTime))
        {
            return;
        }

        try
        {
            ShowWeight();
        }
        catch (Exception e)
        {
            failures.Add(Time.unscaledTime);
            Plugin.Log.LogError(
                failures.GaveUp
                    ? $"Item weights are off until the game restarts: {e}"
                    : $"Couldn't show an item's weight, trying again soon: {e}");
        }
    }

    private static void ShowWeight()
    {
        GUIManager gui = GUIManager.instance;
        if (gui == null || gui.interactNameText == null || Ascents.itemWeightModifier == WeightTurnedOff)
        {
            return;
        }

        // Written again every frame, because a friend can put something into the backpack you look at.
        // The text only redraws when it's different.
        switch (gui.currentInteractable)
        {
            case Item item when item != null:
                gui.interactNameText.text = ItemWeight.Label(item.GetItemName(), WeightOf(item));
                break;
            // Some items on the ground are stand-ins until someone picks them up.
            case FakeItem fake when fake != null && fake.realItemPrefab != null:
                gui.interactNameText.text = ItemWeight.Label(fake.GetName(), fake.realItemPrefab.CarryWeight);
                break;
        }
    }

    /// <summary>What carrying it adds, counted like the game does: a backpack and everything in it.</summary>
    private static int WeightOf(Item item)
    {
        int weight = item.CarryWeight;
        if (item is Backpack
            && item.data != null
            && item.data.TryGetDataEntry(DataEntryKey.BackpackData, out BackpackData contents))
        {
            weight += contents.itemSlots.Where(slot => !slot.IsEmpty()).Sum(slot => slot.prefab.CarryWeight);
        }
        return weight;
    }
}
