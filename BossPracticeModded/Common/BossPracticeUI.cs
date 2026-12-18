using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.GameContent;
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
    public bool Disabled { get; set; }
    private bool textCentred;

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
        // UITextPanel draws its text at the top of the padded area. Once the button has its laid-out height
        // (not before: it is zero until the first Recalculate), pad the top once to centre the text.
        float height = GetDimensions().Height;
        if (!textCentred && height > 0f)
        {
            textCentred = true;
            float lineHeight = FontAssets.MouseText.Value.MeasureString("Ag").Y * TextScale;
            PaddingTop = Math.Max(0f, (height - lineHeight) / 2f + 2f * TextScale);
            Recalculate();
        }
        BackgroundColor = Disabled ? new Color(52, 56, 70) * 0.9f : IsSelected ? SelectedColor : (IsMouseHovering ? HoverColor : BaseColor);
        TextColor = Disabled ? new Color(130, 136, 150) : Color.White;
        base.Update(gameTime);
    }

    public override void LeftClick(UIMouseEvent evt)
    {
        if (!Disabled)
            base.LeftClick(evt);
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
    private UIText activeTimer = null!;
    private UIText jumpLabel = null!;
    private UIText recordSummary = null!;
    private UIText recordBest = null!;
    private readonly List<UiButton> jumpButtons = new();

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
        bool phases = entry.Rule.Phases;
        if (!phases)
            selectedPhase = 0;

        detail.Append(Label(entry.Name, 1.0f, 2f, 2f, new Color(255, 228, 160)));
        detail.Append(Label(entry.IsVanilla ? L("UI.SourceVanilla") : L("UI.SourceMod", entry.SourceDisplay), 0.7f, 3f, 30f, new Color(156, 180, 220)));
        detail.Append(Label(L("UI.StartPhase"), 0.76f, 2f, 56f, new Color(214, 224, 244)));

        const float gap = 8f;
        float buttonWidth = (DetailInnerWidth - gap * 3f) / 4f;
        for (int i = 0; i < BossCatalog.PhasePresets.Count; i++)
        {
            int index = i;
            PhasePreset preset = BossCatalog.PhasePresets[i];
            var button = new UiButton(PresetLabel(preset), 0.66f)
            {
                Left = new StyleDimension(i * (buttonWidth + gap), 0f),
                Top = new StyleDimension(78f, 0f),
                Width = new StyleDimension(buttonWidth, 0f),
                Height = new StyleDimension(42f, 0f),
                IsSelected = i == selectedPhase,
                Disabled = !phases && i > 0,
            };
            button.OnLeftClick += (_, _) =>
            {
                selectedPhase = index;
                RebuildDetail();
            };
            detail.Append(button);
        }

        PhasePreset current = BossCatalog.PhasePresets[selectedPhase];
        string info = !phases
            ? L("UI.NoPhasesInfo", entry.Name)
            : current.Percent >= 100
                ? L("UI.PhaseFullInfo")
                : L("UI.PhaseBelowInfo", L("UI." + current.Key), current.Percent);
        detail.Append(Label(info, 0.7f, 2f, 126f, new Color(178, 196, 228)));

        var spawn = new UiButton(L("UI.Spawn"), 0.84f)
        {
            HAlign = 0.5f,
            Top = new StyleDimension(154f, 0f),
            Width = new StyleDimension(220f, 0f),
            Height = new StyleDimension(44f, 0f),
            BaseColor = new Color(43, 114, 86) * 0.96f,
            HoverColor = new Color(58, 148, 110) * 0.98f,
            SelectedColor = new Color(58, 148, 110) * 0.98f,
            BorderColor = new Color(132, 214, 170),
        };
        spawn.OnLeftClick += (_, _) => SpawnSelected();
        detail.Append(spawn);

        statusText = Label(status, 0.68f, 2f, 204f, new Color(255, 226, 150));
        detail.Append(statusText);

        detail.Append(Label(L("UI.ActiveTitle"), 0.76f, 2f, 238f, new Color(214, 224, 244)));
        activeName = Label("", 0.82f, 3f, 262f, Color.White);
        detail.Append(activeName);
        activeHealth = Label("", 0.68f, 3f, 286f, new Color(170, 190, 220));
        detail.Append(activeHealth);
        activeTimer = Label("", 0.68f, 3f, 308f, new Color(255, 226, 150));
        detail.Append(activeTimer);

        jumpLabel = Label(L("UI.JumpLabel"), 0.68f, 2f, 338f, new Color(180, 198, 228));
        detail.Append(jumpLabel);
        jumpButtons.Clear();
        for (int i = 0; i < BossCatalog.PhasePresets.Count; i++)
        {
            int index = i;
            PhasePreset preset = BossCatalog.PhasePresets[i];
            var jump = new UiButton(PresetLabel(preset), 0.66f)
            {
                Left = new StyleDimension(i * (buttonWidth + gap), 0f),
                Top = new StyleDimension(360f, 0f),
                Width = new StyleDimension(buttonWidth, 0f),
                Height = new StyleDimension(36f, 0f),
            };
            jump.OnLeftClick += (_, _) => JumpActive(index);
            jumpButtons.Add(jump);
            detail.Append(jump);
        }

        var despawn = new UiButton(L("UI.Despawn"), 0.78f)
        {
            HAlign = 0.5f,
            Top = new StyleDimension(404f, 0f),
            Width = new StyleDimension(180f, 0f),
            Height = new StyleDimension(38f, 0f),
            BaseColor = new Color(118, 52, 58) * 0.95f,
            HoverColor = new Color(158, 70, 76) * 0.98f,
            SelectedColor = new Color(158, 70, 76) * 0.98f,
            BorderColor = new Color(222, 142, 142),
        };
        despawn.OnLeftClick += (_, _) => ClearActive();
        detail.Append(despawn);

        detail.Append(Label(L("UI.RecordsTitle"), 0.76f, 2f, 454f, new Color(214, 224, 244)));
        var reset = new UiButton(L("UI.ResetRecord"), 0.66f)
        {
            HAlign = 1f,
            Top = new StyleDimension(450f, 0f),
            Width = new StyleDimension(150f, 0f),
            Height = new StyleDimension(28f, 0f),
        };
        reset.OnLeftClick += (_, _) => ResetSelectedRecord();
        detail.Append(reset);
        recordSummary = Label("", 0.68f, 3f, 482f, new Color(170, 190, 220));
        detail.Append(recordSummary);
        recordBest = Label("", 0.68f, 3f, 504f, new Color(255, 226, 150));
        detail.Append(recordBest);

        RefreshActiveTexts();
        detail.Recalculate();
    }

    private static UIText Label(string text, float scale, float left, float top, Color color) => new(text, scale)
    {
        Left = new StyleDimension(left, 0f),
        Top = new StyleDimension(top, 0f),
        Width = new StyleDimension(0f, 1f),
        TextOriginX = 0f,
        TextColor = color,
    };

    private PracticeRecords LocalRecords => Main.LocalPlayer.GetModPlayer<BossPracticePlayer>().Records;

    private void ResetSelectedRecord()
    {
        if (selected == null)
            return;
        SetStatus(LocalRecords.Reset(selected.Key) ? L("Command.RecordReset", selected.Name) : L("Command.RecordNone", selected.Name));
        RefreshActiveTexts();
    }

    private void RefreshActiveTexts()
    {
        if (activeName == null || activeHealth == null)
            return;
        bool noPhases = false;
        if (catalog.TryGetActive(out _, out BossEntry entry))
        {
            noPhases = !entry.Rule.Phases;
            activeName.SetText(entry.Name);
            activeName.TextColor = new Color(255, 228, 160);
            if (catalog.TryGetEncounterHealth(out long life, out long lifeMax))
            {
                int percent = BossCatalog.PercentOf((int)System.Math.Min(life, int.MaxValue), (int)System.Math.Min(lifeMax, int.MaxValue));
                activeHealth.SetText(L("UI.ActiveHealth", life, lifeMax, percent));
            }
            activeTimer.SetText(ActiveTimerText(entry));
        }
        else if (catalog.TryGetRespawnInfo(out BossEntry respawnEntry, out int percent, out bool phaseMode))
        {
            activeName.SetText(L("UI.Respawning", respawnEntry.Name));
            activeName.TextColor = new Color(255, 228, 160);
            activeHealth.SetText(phaseMode
                ? L("UI.RespawningBelow", percent)
                : L("UI.RespawningAt", percent));
            activeTimer.SetText("");
        }
        else
        {
            activeName.SetText(L("UI.NoActiveBoss"));
            activeName.TextColor = new Color(170, 185, 210);
            activeHealth.SetText("");
            activeTimer.SetText("");
        }

        jumpLabel.SetText(noPhases ? L("UI.NoPhasesJump") : L("UI.JumpLabel"));
        foreach (UiButton jump in jumpButtons)
            jump.Disabled = noPhases;
        RefreshRecordTexts();
    }

    private string ActiveTimerText(BossEntry entry)
    {
        BossRecord? record = LocalRecords.Get(entry.Key);
        int best = record == null ? 0 : PracticeRecords.BestFor(record, catalog.AttemptStartKey);
        string bestText = best > 0 ? PracticeTime.Format(best) : L("UI.NoBest");
        if (catalog.AttemptRunning)
        {
            int attempt = (record?.Attempts ?? 0) + 1;
            return L("UI.ActiveTimer", attempt, PracticeTime.Format(catalog.AttemptTicks), bestText);
        }
        return L("UI.ActiveTimerOver", PracticeTime.Format(catalog.AttemptTicks), bestText);
    }

    private void RefreshRecordTexts()
    {
        if (recordSummary == null || selected == null)
            return;
        BossRecord? record = LocalRecords.Get(selected.Key);
        if (record == null)
        {
            recordSummary.SetText(L("UI.RecordsNone"));
            recordBest.SetText("");
            return;
        }
        recordSummary.SetText(L("UI.RecordsSummary", record.Attempts, record.Clears, record.Deaths));
        var bests = new List<string>();
        foreach (PhasePreset preset in BossCatalog.PhasePresets)
        {
            int best = PracticeRecords.BestFor(record, preset.Number);
            if (best > 0)
                bests.Add(L("UI.RecordsBestEntry", AttemptText.StartName(preset.Number), PracticeTime.Format(best)));
        }
        recordBest.SetText(bests.Count > 0 ? L("UI.RecordsBest", string.Join(", ", bests)) : L("UI.RecordsNoBest"));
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
