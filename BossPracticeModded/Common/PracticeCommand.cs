using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>Chat command: /practice list [mod], /practice &lt;boss&gt; [health%] [phase n], /practice phase n, /practice clear, /practice records [boss], /practice resetrecords [boss].</summary>
public class PracticeCommand : ModCommand
{
    private static string L(string key, params object[] args)
        => Language.GetTextValue("Mods.BossPracticeModded." + key, args);

    public override string Command => "practice";
    public override CommandType Type => CommandType.Chat;
    public override string Usage => L("Command.Usage");
    public override string Description => L("Command.Description");

    public override void Action(CommandCaller caller, string input, string[] args)
    {
        PracticeRequest request = PracticeCommandParser.Parse(args);
        if (request.ErrorKey != null)
        {
            caller.Reply(L("Command.Errors." + request.ErrorKey, request.ErrorArgs), Color.OrangeRed);
            return;
        }

        var accent = new Color(255, 222, 150);
        BossCatalogSystem system = BossCatalogSystem.Instance;
        system.EnsureBuilt();
        switch (request.Kind)
        {
            case PracticeRequestKind.Help:
                caller.Reply(L("Command.Usage"), accent);
                break;
            case PracticeRequestKind.List:
                ListBosses(caller, system, request.SourceQuery);
                break;
            case PracticeRequestKind.Spawn:
                SpawnBoss(caller, system, request);
                break;
            case PracticeRequestKind.JumpPhase:
                caller.Reply(PracticeService.JumpToPhase(request.Percent ?? 100, true), accent);
                break;
            case PracticeRequestKind.Clear:
                caller.Reply(PracticeService.Clear(), accent);
                break;
            case PracticeRequestKind.Records:
                ShowRecords(caller, system, request.BossQuery);
                break;
            case PracticeRequestKind.ResetRecords:
                ResetRecords(caller, system, request.BossQuery);
                break;
        }
    }

    private static bool FindEntry(CommandCaller caller, BossCatalogSystem system, string? query, out BossEntry? entry)
    {
        entry = null;
        if (string.IsNullOrWhiteSpace(query))
            return true;
        BossLookupResult lookup = BossCatalog.FindBoss(system.Entries, query);
        if (lookup.Found)
        {
            entry = lookup.Entry;
            return true;
        }
        string names = string.Join(", ", lookup.Matches.Take(5).Select(e => e.Name));
        caller.Reply(lookup.Error == BossLookupError.Ambiguous
            ? L("Command.LookupAmbiguous", query, names)
            : L("Command.LookupNotFound", query), Color.OrangeRed);
        return false;
    }

    private static void ShowRecords(CommandCaller caller, BossCatalogSystem system, string? query)
    {
        if (!FindEntry(caller, system, query, out BossEntry? only))
            return;
        PracticeRecords records = Main.LocalPlayer.GetModPlayer<BossPracticePlayer>().Records;
        var color = new Color(200, 214, 240);
        int shown = 0;
        foreach (BossEntry entry in system.Entries)
        {
            if (only != null && entry != only)
                continue;
            BossRecord? record = records.Get(entry.Key);
            if (record == null)
                continue;
            shown++;
            caller.Reply(L("Command.RecordLine", entry.Name, record.Attempts, record.Clears, record.Deaths), new Color(255, 222, 150));
            foreach (PhasePreset preset in BossCatalog.PhasePresets)
            {
                int best = PracticeRecords.BestFor(record, preset.Number);
                if (best > 0)
                    caller.Reply("  " + L("Command.RecordBest", AttemptText.StartName(preset.Number), PracticeTime.Format(best)), color);
            }
        }
        if (shown == 0)
            caller.Reply(only == null ? L("Command.RecordsNone") : L("Command.RecordNone", only.Name), color);
    }

    private static void ResetRecords(CommandCaller caller, BossCatalogSystem system, string? query)
    {
        if (!FindEntry(caller, system, query, out BossEntry? only))
            return;
        PracticeRecords records = Main.LocalPlayer.GetModPlayer<BossPracticePlayer>().Records;
        var accent = new Color(255, 222, 150);
        if (only == null)
            caller.Reply(L("Command.RecordsReset", records.ResetAll()), accent);
        else
            caller.Reply(records.Reset(only.Key) ? L("Command.RecordReset", only.Name) : L("Command.RecordNone", only.Name), accent);
    }

    private static void ListBosses(CommandCaller caller, BossCatalogSystem system, string? sourceQuery)
    {
        Color color = new Color(200, 214, 240);
        string label = string.IsNullOrWhiteSpace(sourceQuery) ? L("Command.AllSources") : sourceQuery!;
        List<BossEntry> matches = string.IsNullOrWhiteSpace(sourceQuery)
            ? system.Entries
            : system.Entries.FindAll(e =>
                e.SourceDisplay.Contains(sourceQuery!, StringComparison.OrdinalIgnoreCase)
                || e.SourceId.Contains(sourceQuery!, StringComparison.OrdinalIgnoreCase));

        if (matches.Count == 0)
        {
            caller.Reply(L("Command.ListNone", label), Color.OrangeRed);
            return;
        }

        int shown = Math.Min(matches.Count, 24);
        caller.Reply(L("Command.ListHeader", label, matches.Count), new Color(255, 222, 150));
        for (int i = 0; i < shown; i++)
        {
            BossEntry entry = matches[i];
            caller.Reply("  " + (entry.IsVanilla ? entry.Name : L("Command.ListEntryMod", entry.Name, entry.SourceDisplay)), color);
        }
        if (matches.Count > shown)
            caller.Reply(L("Command.ListMore", matches.Count - shown), color);
    }

    private static void SpawnBoss(CommandCaller caller, BossCatalogSystem system, PracticeRequest request)
    {
        BossLookupResult lookup = BossCatalog.FindBoss(system.Entries, request.BossQuery);
        if (!lookup.Found)
        {
            if (lookup.Error == BossLookupError.Ambiguous)
            {
                string names = string.Join(", ", lookup.Matches.Take(5).Select(e => e.Name));
                caller.Reply(L("Command.LookupAmbiguous", request.BossQuery ?? "", names), Color.OrangeRed);
            }
            else if (lookup.Error == BossLookupError.NotFound)
            {
                caller.Reply(L("Command.LookupNotFound", request.BossQuery ?? ""), Color.OrangeRed);
            }
            else
            {
                caller.Reply(L("Command.Errors.BossMissing"), Color.OrangeRed);
            }
            return;
        }

        Player? player = caller.Player;
        if (player == null || !player.active)
        {
            caller.Reply(L("Messages.NoPlayer"), Color.OrangeRed);
            return;
        }

        int percent = request.Percent ?? 100;
        bool phaseMode = request.PhaseNumber.HasValue;
        string message;
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendSpawn(lookup.Entry!.Type, percent, phaseMode);
            message = L("UI.SpawnRequested", lookup.Entry!.Name);
        }
        else
        {
            message = PracticeService.Spawn(player, lookup.Entry!, percent, phaseMode);
        }
        caller.Reply(message, new Color(255, 222, 150));
    }
}
