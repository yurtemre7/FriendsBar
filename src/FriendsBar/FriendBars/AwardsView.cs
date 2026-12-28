using System.Collections.Generic;
using System.Linq;
using BepInEx;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace FriendsBar.FriendBars;

/// <summary>
/// Puts a note with everyone's awards next to the report on the game's end screen. With Preview on, a
/// key shows a copy of that screen that does nothing, so the climb goes on.
/// </summary>
internal sealed class AwardsView
{
    internal const KeyCode PreviewKey = KeyCode.F8;

    private const string NoteName = "FriendsBar awards";

    // Measured on the game's report, in its canvas units, from the middle of the screen. The note starts
    // right of the report and below the banner across its top.
    private const float NoteLeft = 226f;
    private const float NoteTop = 112f;
    private const float NoteWidth = 228f;
    private const float Margin = 12f;
    private const float TitleHeight = 22f;
    private const float RowHeight = 36f;
    private const float RowGap = 3f;

    // As many as fit above the bottom of the screen. The game itself has at most 4 scouts.
    private const int MostRows = 10;

    private static readonly Color[] PretendColors = [new(0.95f, 0.6f, 0.2f), new(0.35f, 0.65f, 0.95f)];

    private EndScreen? done;
    private GameObject? preview;

    internal void Update(GUIManager gui, FriendBarsConfig config, ClimbLog<object> log)
    {
        EndScreen screen = gui.endScreen;
        if (screen == null)
        {
            return;
        }

        if (screen.isOpen)
        {
            ClosePreview();
            if (config.ClimbAwards.Value && done != screen)
            {
                // Set first, so a failure doesn't add a note again and again.
                done = screen;
                AddNote(screen, Rows(log, withPretend: false));
            }
            return;
        }

        if (!config.Preview.Value || !config.ClimbAwards.Value)
        {
            ClosePreview();
        }
        else if (UnityInput.Current.GetKeyDown(PreviewKey))
        {
            if (preview != null)
            {
                ClosePreview();
            }
            else
            {
                OpenPreview(screen, Rows(log, withPretend: true));
            }
        }
    }

    internal void ClosePreview()
    {
        if (preview != null)
        {
            Object.Destroy(preview);
        }
        preview = null;
    }

    private static List<Row> Rows(ClimbLog<object> log, bool withPretend)
    {
        List<(object Scout, string Name, Color Color, bool IsLocal)> scouts =
            PlayerHandler.GetAllPlayerCharacters()
                .Where(character => character != null && character._refsInitialized)
                .Select(character => ((object)character, character.characterName ?? "",
                    character.refs.customization.PlayerColor, character.IsLocal))
                .ToList();
        for (int index = 0; withPretend && index < PretendFriend.Count; index++)
        {
            string name = PretendFriend.At(index, Time.time, CharacterAfflictions.NumStatusTypes).Name;
            scouts.Add((index, name, PretendColors[index], false));
        }

        List<string> awards = log.Awards(scouts.Select(scout => scout.Scout).ToList());
        return scouts
            .Select((scout, index) => new Row(scout.Name, scout.Color, scout.IsLocal, awards[index]))
            .Take(MostRows).ToList();
    }

    /// <summary>The game's end screen is switched off until the end, and so is its copy at first.</summary>
    private void OpenPreview(EndScreen original, List<Row> rows)
    {
        if (original.gameObject.activeSelf)
        {
            return;
        }

        preview = Object.Instantiate(original.gameObject, original.transform.parent);
        preview.name = "FriendsBar pretend end screen";
        EndScreen screen = preview.GetComponent<EndScreen>();
        screen.canvasGroup.alpha = 1f;
        screen.canvasGroup.interactable = screen.canvasGroup.blocksRaycasts = false;
        screen.buttons.SetActive(false);
        screen.WaitingForPlayersUI.gameObject.SetActive(false);
        for (int i = 0; i < screen.scoutWindows.Length; i++)
        {
            EndScreenScoutWindow window = screen.scoutWindows[i];
            window.gameObject.SetActive(i < rows.Count);
            if (i < rows.Count)
            {
                window.Init(rows[i].IsLocal, rows[i].Name, rows[i].Color);
            }
        }
        AddNote(screen, rows);

        // Its script ends the climb, so it has to be gone before the copy is switched on.
        Object.DestroyImmediate(screen);
        preview.SetActive(true);
    }

    private static void AddNote(EndScreen screen, List<Row> rows)
    {
        EndScreenScoutWindow window = screen.scoutWindows[0];
        // The report, which holds everything on the screen but the dark background.
        Transform report = window.transform;
        while (report.parent != screen.transform)
        {
            report = report.parent;
        }

        float height = 2f * Margin + TitleHeight + rows.Count * (RowHeight + RowGap) - RowGap;
        RectTransform note = CreateImage(NoteName, report, PaperOf(report));
        note.anchorMin = note.anchorMax = new Vector2(0.5f, 0.5f);
        note.anchoredPosition = new Vector2(NoteLeft, NoteTop);
        note.sizeDelta = new Vector2(NoteWidth, height);
        // Below the banner and what the game unlocks, which it shows on top of the report.
        Transform banner = report.Find("Banner");
        if (banner != null)
        {
            note.SetSiblingIndex(banner.GetSiblingIndex());
        }

        const float Width = NoteWidth - 2f * Margin;
        AddText(note, window.scoutName, "AWARDS", Margin, Margin, Width, TitleHeight, size: 12f);

        for (int i = 0; i < rows.Count; i++)
        {
            float top = Margin + TitleHeight + i * (RowHeight + RowGap);
            RectTransform back = CreateImage("Row", note, window.panel);
            Color color = rows[i].Color;
            color.a = window.panelAlpha;
            back.GetComponent<Image>().color = color;
            Place(back, Margin, top, Width, RowHeight);

            TMP_Text name = AddText(
                note, window.scoutName, rows[i].Name, Margin + 6f, top + 3f, Width - 12f, 12f, size: 10f);
            if (rows[i].IsLocal)
            {
                name.fontStyle = FontStyles.Underline;
            }
            AddText(
                note, window.scoutName, rows[i].Award, Margin + 6f, top + 16f, Width - 12f, 16f, size: 14f);
        }
    }

    /// <summary>The report's own background, so the note is the same paper.</summary>
    private static Image? PaperOf(Transform report)
    {
        Transform paper = report.Find("BG");
        return paper != null ? paper.GetComponent<Image>() : null;
    }

    private static RectTransform CreateImage(string name, Transform parent, Image? model)
    {
        var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, worldPositionStays: false);
        image.gameObject.layer = parent.gameObject.layer;
        image.raycastTarget = false;
        if (model != null)
        {
            image.sprite = model.sprite;
            image.type = model.type;
            image.pixelsPerUnitMultiplier = model.pixelsPerUnitMultiplier;
            image.material = model.material;
            image.color = model.color;
        }
        else
        {
            image.color = new Color(0.77f, 0.76f, 0.73f);
        }
        image.rectTransform.pivot = new Vector2(0f, 1f);
        return image.rectTransform;
    }

    private static TMP_Text AddText(
        Transform parent, TMP_Text model, string content, float left, float top, float width, float height,
        float size)
    {
        TMP_Text text = Object.Instantiate(model, parent);
        text.name = "Text";
        // Names are other people's text.
        text.richText = false;
        text.raycastTarget = false;
        text.fontStyle = FontStyles.Normal;
        text.alignment = TextAlignmentOptions.Left;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.overflowMode = TextOverflowModes.Overflow;
        text.enableAutoSizing = true;
        text.fontSizeMin = 6f;
        text.fontSizeMax = size;
        text.text = content;
        // Taller than its line, because text that is too tall for its box shrinks.
        Place(text.rectTransform, left, top - height / 2f, width, height * 2f);
        return text;
    }

    /// <param name="left">From the parent's left edge.</param>
    /// <param name="top">From the parent's top edge, downwards.</param>
    private static void Place(RectTransform rect, float left, float top, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(left, -top);
        rect.sizeDelta = new Vector2(width, height);
        rect.localScale = Vector3.one;
    }

    private sealed record Row(string Name, Color Color, bool IsLocal, string Award);
}
