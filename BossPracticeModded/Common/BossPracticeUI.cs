using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

namespace BossPracticeModded.Common;

/// <summary>A flat panel button with hover and selected colouring.</summary>
public class UiButton : UITextPanel<string>
{
    public Color BaseColor { get; set; } = new Color(46, 72, 128) * 0.94f;
    public Color HoverColor { get; set; } = new Color(72, 106, 174) * 0.97f;
    public Color SelectedColor { get; set; } = new Color(52, 112, 84) * 0.97f;
    public bool IsSelected { get; set; }

    public UiButton(string text, float scale = 0.76f) : base(text, scale)
    {
        PaddingLeft = 6f;
        PaddingRight = 6f;
        PaddingTop = 0f;
        PaddingBottom = 0f;
        BackgroundColor = BaseColor;
        BorderColor = new Color(122, 158, 224);
        TextColor = Color.White;
    }

    public override void Update(GameTime gameTime)
    {
        BackgroundColor = IsSelected ? SelectedColor : (IsMouseHovering ? HoverColor : BaseColor);
        base.Update(gameTime);
    }
}

/// <summary>Boss picker menu: search and mod filter on the left, phase and spawn controls on the right.</summary>
public class BossPracticeUI : UIState
{
    private const float DetailInnerWidth = 516f;

    private static string L(string key) => Language.GetTextValue("Mods.BossPracticeModded." + key);
    private static string L(string key, params object[] args) => Language.GetTextValue("Mods.BossPracticeModded." + key, args);

    private readonly BossCatalogSystem catalog = BossCatalogSystem.Instance;
    private readonly List<string?> sourceOptions;
    private readonly Dictionary<int, UiButton> rows = new();

    private UIPanel root = null!;
    private UISearchBar search = null!;
    private UIList list = null!;
    private UIScrollbar scroll = null!;
    private UIText filterText = null!;
    private UIText countText = null!;
    private UIPanel detail = null!;
    private UIText statusText = null!;
    private UIText activeName = null!;
    private UIText activeHealth = null!;

    private BossEntry? selected;
    private int selectedPhase;
    private string? sourceFilter;
    private string query = "";
    private int filterIndex;
    private string status = "";

    public BossPracticeUI()
    {
        catalog.EnsureBuilt();
        sourceOptions = BossCatalog.SourceOptions(catalog.Entries);
        Build();
        RebuildList();
        RebuildDetail();
    }

    private void Build()
    {
        root = new UIPanel
        {
            Width = new StyleDimension(1000f, 0f),
            Height = new StyleDimension(640f, 0f),
            HAlign = 0.5f,
            VAlign = 0.5f,
            BackgroundColor = new Color(26, 36, 66) * 0.95f,
            BorderColor = new Color(92, 130, 196),
        };
        Append(root);

        var title = new UIText(L("UI.Title"), 0.95f, true)
        {
            Left = new StyleDimension(8f, 0f),
            Top = new StyleDimension(0f, 0f),
            TextColor = new Color(255, 228, 160),
        };
        root.Append(title);

        var subtitle = new UIText(L("UI.Subtitle"), 0.68f)
        {
            Left = new StyleDimension(10f, 0f),
            Top = new StyleDimension(38f, 0f),
            Width = new StyleDimension(-120f, 1f),
            TextColor = new Color(188, 206, 236),
        };
        root.Append(subtitle);

        var close = new UiButton("X", 0.8f)
        {
            Width = new StyleDimension(34f, 0f),
            Height = new StyleDimension(32f, 0f),
            HAlign = 1f,
            Top = new StyleDimension(2f, 0f),
        };
        close.OnLeftClick += (_, _) => BossPracticeUiSystem.Instance.Close();
        root.Append(close);

        var left = new UIPanel
        {
            Left = new StyleDimension(0f, 0f),
            Top = new StyleDimension(68f, 0f),
            Width = new StyleDimension(420f, 0f),
            Height = new StyleDimension(-76f, 1f),
            BackgroundColor = new Color(18, 26, 50) * 0.92f,
            BorderColor = new Color(58, 82, 132),
        };
        root.Append(left);

        var searchBackdrop = new UIPanel
        {
            Width = new StyleDimension(0f, 1f),
            Height = new StyleDimension(34f, 0f),
            Left = new StyleDimension(0f, 0f),
            Top = new StyleDimension(0f, 0f),
            BackgroundColor = new Color(12, 18, 36) * 0.95f,
            BorderColor = new Color(72, 100, 154),
        };
        left.Append(searchBackdrop);

        search = new UISearchBar(Language.GetText("Mods.BossPracticeModded.UI.SearchPlaceholder"), 0.75f)
        {
            Width = new StyleDimension(0f, 1f),
            Height = new StyleDimension(34f, 0f),
            Left = new StyleDimension(0f, 0f),
            Top = new StyleDimension(0f, 0f),
        };
        search.SetContents("", forced: true);
        search.OnLeftClick += (_, _) =>
        {
            if (!search.IsWritingText)
                search.ToggleTakingText();
        };
        search.OnContentsChanged += text =>
        {
            query = text ?? "";
            RebuildList();
        };
        left.Append(search);

        var previous = new UiButton("<", 0.8f)
        {
            Width = new StyleDimension(34f, 0f),
            Height = new StyleDimension(30f, 0f),
            Left = new StyleDimension(0f, 0f),
            Top = new StyleDimension(42f, 0f),
        };
        previous.OnLeftClick += (_, _) => CycleFilter(-1);
        left.Append(previous);

        var next = new UiButton(">", 0.8f)
        {
            Width = new StyleDimension(34f, 0f),
            Height = new StyleDimension(30f, 0f),
            HAlign = 1f,
            Top = new StyleDimension(42f, 0f),
        };
        next.OnLeftClick += (_, _) => CycleFilter(1);
        left.Append(next);

        filterText = new UIText("", 0.72f)
        {
            Left = new StyleDimension(40f, 0f),
            Top = new StyleDimension(42f, 0f),
            Width = new StyleDimension(-84f, 1f),
            Height = new StyleDimension(30f, 0f),
            TextOriginX = 0.5f,
            TextOriginY = 0.5f,
            TextColor = new Color(240, 224, 170),
        };
        left.Append(filterText);

        countText = new UIText("", 0.64f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(74f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(150, 170, 205),
        };
        left.Append(countText);

        list = new UIList
        {
            Left = new StyleDimension(0f, 0f),
            Top = new StyleDimension(94f, 0f),
            Width = new StyleDimension(-24f, 1f),
            Height = new StyleDimension(-96f, 1f),
            ListPadding = 4f,
        };
        list.ManualSortMethod = _ => { };
        left.Append(list);

        scroll = new UIScrollbar
        {
            HAlign = 1f,
            Top = new StyleDimension(94f, 0f),
            Height = new StyleDimension(-96f, 1f),
        };
        scroll.SetView(100f, 1000f);
        left.Append(scroll);
        list.SetScrollbar(scroll);

        detail = new UIPanel
        {
            Left = new StyleDimension(436f, 0f),
            Top = new StyleDimension(68f, 0f),
            Width = new StyleDimension(-436f, 1f),
            Height = new StyleDimension(-76f, 1f),
            BackgroundColor = new Color(20, 29, 55) * 0.94f,
            BorderColor = new Color(58, 82, 132),
        };
        root.Append(detail);
    }

    private void CycleFilter(int delta)
    {
        if (sourceOptions.Count == 0)
            return;
        filterIndex = ((filterIndex + delta) % sourceOptions.Count + sourceOptions.Count) % sourceOptions.Count;
        sourceFilter = sourceOptions[filterIndex];
        RebuildList();
    }

    private string FilterLabel()
    {
        if (sourceFilter == null)
            return L("UI.FilterAll");
        if (sourceFilter == BossCatalog.VanillaSourceId)
            return L("UI.FilterVanilla");
        BossEntry? sample = catalog.Entries.Find(e => e.SourceId == sourceFilter);
        return L("UI.FilterMod", sample?.SourceDisplay ?? sourceFilter);
    }

    private void RebuildList()
    {
        list.Clear();
        rows.Clear();
        List<BossEntry> shown = BossCatalog.Filter(catalog.Entries, sourceFilter, query);
        foreach (BossEntry entry in shown)
        {
            var row = new UiButton(entry.Name, 0.76f)
            {
                Width = new StyleDimension(-4f, 1f),
                Height = new StyleDimension(34f, 0f),
                TextHAlign = 0f,
                IsSelected = selected != null && selected.Type == entry.Type,
            };
            row.PaddingLeft = 10f;
            row.PaddingRight = 10f;
            BossEntry captured = entry;
            row.OnLeftClick += (_, _) => Select(captured);
            list.Add(row);
            rows[entry.Type] = row;
        }
        if (shown.Count == 0)
        {
            list.Add(new UIText(L("UI.Empty"), 0.72f)
            {
                Width = new StyleDimension(0f, 1f),
                Height = new StyleDimension(30f, 0f),
                TextOriginX = 0.5f,
                TextColor = new Color(180, 190, 210),
            });
        }
        filterText.SetText(FilterLabel());
        countText.SetText(L("UI.Count", shown.Count, catalog.Entries.Count));
        scroll.ViewPosition = 0f;
    }

    private void Select(BossEntry entry)
    {
        selected = entry;
        selectedPhase = 0;
        status = "";
        foreach (KeyValuePair<int, UiButton> row in rows)
            row.Value.IsSelected = row.Key == entry.Type;
        RebuildDetail();
    }

    private string PresetLabel(PhasePreset preset)
    {
        string label = L("UI." + preset.Key);
        string percent = preset.Percent >= 100
            ? L("UI.PercentFull", preset.Percent)
            : L("UI.PercentBelow", preset.Percent);
        return L("UI.PhaseButton", label, percent);
    }

    private void RebuildDetail()
    {
        detail.RemoveAllChildren();
        if (selected == null)
        {
            var hint = new UIText(L("UI.SelectHint"), 0.84f)
            {
                Left = new StyleDimension(8f, 0f),
                Top = new StyleDimension(190f, 0f),
                Width = new StyleDimension(-16f, 1f),
                Height = new StyleDimension(30f, 0f),
                TextOriginX = 0.5f,
                TextColor = new Color(238, 226, 190),
            };
            detail.Append(hint);

            var hint2 = new UIText(L("UI.SelectHintDetail"), 0.7f)
            {
                Left = new StyleDimension(8f, 0f),
                Top = new StyleDimension(228f, 0f),
                Width = new StyleDimension(-16f, 1f),
                Height = new StyleDimension(24f, 0f),
                TextOriginX = 0.5f,
                TextColor = new Color(158, 178, 212),
            };
            detail.Append(hint2);
            detail.Recalculate();
            return;
        }

        BossEntry entry = selected;
        var nameText = new UIText(entry.Name, 1.0f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(2f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(255, 228, 160),
        };
        detail.Append(nameText);

        string sourceLine = entry.IsVanilla
            ? L("UI.SourceVanilla")
            : L("UI.SourceMod", entry.SourceDisplay);
        var sourceText = new UIText(sourceLine, 0.7f)
        {
            Left = new StyleDimension(3f, 0f),
            Top = new StyleDimension(30f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(156, 180, 220),
        };
        detail.Append(sourceText);

        var phaseLabel = new UIText(L("UI.StartPhase"), 0.76f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(60f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(214, 224, 244),
        };
        detail.Append(phaseLabel);

        const float gap = 8f;
        float buttonWidth = (DetailInnerWidth - gap * 3f) / 4f;
        for (int i = 0; i < BossCatalog.PhasePresets.Count; i++)
        {
            int index = i;
            PhasePreset preset = BossCatalog.PhasePresets[i];
            var button = new UiButton(PresetLabel(preset), 0.66f)
            {
                Left = new StyleDimension(i * (buttonWidth + gap), 0f),
                Top = new StyleDimension(84f, 0f),
                Width = new StyleDimension(buttonWidth, 0f),
                Height = new StyleDimension(42f, 0f),
                IsSelected = i == selectedPhase,
            };
            button.OnLeftClick += (_, _) =>
            {
                selectedPhase = index;
                RebuildDetail();
            };
            detail.Append(button);
        }

        PhasePreset current = BossCatalog.PhasePresets[selectedPhase];
        string info = current.Percent >= 100
            ? L("UI.PhaseFullInfo")
            : L("UI.PhaseBelowInfo", L("UI." + current.Key), current.Percent);
        var phaseInfo = new UIText(info, 0.7f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(132f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(178, 196, 228),
        };
        detail.Append(phaseInfo);

        var spawn = new UiButton(L("UI.Spawn"), 0.84f)
        {
            HAlign = 0.5f,
            Top = new StyleDimension(168f, 0f),
            Width = new StyleDimension(220f, 0f),
            Height = new StyleDimension(46f, 0f),
            BaseColor = new Color(43, 114, 86) * 0.96f,
            HoverColor = new Color(58, 148, 110) * 0.98f,
            SelectedColor = new Color(58, 148, 110) * 0.98f,
            BorderColor = new Color(132, 214, 170),
        };
        spawn.OnLeftClick += (_, _) => SpawnSelected();
        detail.Append(spawn);

        statusText = new UIText(status, 0.68f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(224f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(255, 226, 150),
        };
        detail.Append(statusText);

        var activeLabel = new UIText(L("UI.ActiveTitle"), 0.76f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(274f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(214, 224, 244),
        };
        detail.Append(activeLabel);

        activeName = new UIText("", 0.82f)
        {
            Left = new StyleDimension(3f, 0f),
            Top = new StyleDimension(302f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = Color.White,
        };
        detail.Append(activeName);

        activeHealth = new UIText("", 0.68f)
        {
            Left = new StyleDimension(3f, 0f),
            Top = new StyleDimension(328f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(170, 190, 220),
        };
        detail.Append(activeHealth);

        var jumpLabel = new UIText(L("UI.JumpLabel"), 0.68f)
        {
            Left = new StyleDimension(2f, 0f),
            Top = new StyleDimension(366f, 0f),
            Width = new StyleDimension(0f, 1f),
            TextOriginX = 0f,
            TextColor = new Color(180, 198, 228),
        };
        detail.Append(jumpLabel);

        for (int i = 0; i < BossCatalog.PhasePresets.Count; i++)
        {
            int index = i;
            PhasePreset preset = BossCatalog.PhasePresets[i];
            var jump = new UiButton(PresetLabel(preset), 0.66f)
            {
                Left = new StyleDimension(i * (buttonWidth + gap), 0f),
                Top = new StyleDimension(390f, 0f),
                Width = new StyleDimension(buttonWidth, 0f),
                Height = new StyleDimension(38f, 0f),
            };
            jump.OnLeftClick += (_, _) => JumpActive(index);
            detail.Append(jump);
        }

        var despawn = new UiButton(L("UI.Despawn"), 0.78f)
        {
            HAlign = 0.5f,
            Top = new StyleDimension(442f, 0f),
            Width = new StyleDimension(180f, 0f),
            Height = new StyleDimension(40f, 0f),
            BaseColor = new Color(118, 52, 58) * 0.95f,
            HoverColor = new Color(158, 70, 76) * 0.98f,
            SelectedColor = new Color(158, 70, 76) * 0.98f,
            BorderColor = new Color(222, 142, 142),
        };
        despawn.OnLeftClick += (_, _) => ClearActive();
        detail.Append(despawn);

        RefreshActiveTexts();
        detail.Recalculate();
    }

    private void RefreshActiveTexts()
    {
        if (activeName == null || activeHealth == null)
            return;
        if (catalog.TryGetActive(out NPC npc, out BossEntry entry))
        {
            activeName.SetText(entry.Name);
            activeName.TextColor = new Color(255, 228, 160);
            activeHealth.SetText(L("UI.ActiveHealth", npc.life, npc.lifeMax, BossCatalog.PercentOf(npc.life, npc.lifeMax)));
        }
        else if (catalog.TryGetRespawnInfo(out BossEntry respawnEntry, out int percent, out bool phaseMode))
        {
            activeName.SetText(L("UI.Respawning", respawnEntry.Name));
            activeName.TextColor = new Color(255, 228, 160);
            activeHealth.SetText(phaseMode
                ? L("UI.RespawningBelow", percent)
                : L("UI.RespawningAt", percent));
        }
        else
        {
            activeName.SetText(L("UI.NoActiveBoss"));
            activeName.TextColor = new Color(170, 185, 210);
            activeHealth.SetText("");
        }
    }

    private void SetStatus(string message)
    {
        status = message;
        if (statusText != null)
            statusText.SetText(message);
    }

    private void SpawnSelected()
    {
        if (selected == null)
            return;
        PhasePreset preset = BossCatalog.PhasePresets[selectedPhase];
        string message;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendSpawn(selected.Type, preset.Percent, true);
            message = L("UI.SpawnRequested", selected.Name);
        }
        else
        {
            message = PracticeService.Spawn(Main.LocalPlayer, selected, preset.Percent, true);
        }
        SetStatus(message);
        RefreshActiveTexts();
    }

    private void JumpActive(int phaseIndex)
    {
        PhasePreset preset = BossCatalog.PhasePresets[phaseIndex];
        string message = PracticeService.JumpToPhase(preset.Percent, true);
        SetStatus(message);
        RefreshActiveTexts();
    }

    private void ClearActive()
    {
        string message = PracticeService.Clear();
        SetStatus(message);
        RefreshActiveTexts();
    }

    public override void LeftClick(UIMouseEvent evt)
    {
        if (search != null && search.IsWritingText && !search.ContainsPoint(evt.MousePosition))
            search.ToggleTakingText();
        base.LeftClick(evt);
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (Main.LocalPlayer != null && root.ContainsPoint(Main.MouseScreen))
            Main.LocalPlayer.mouseInterface = true;
        RefreshActiveTexts();
    }
}
