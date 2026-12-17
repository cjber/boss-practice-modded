#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace BossPracticeModded.Common;

/// <summary>One spawnable encounter in the loaded content, with the mod it comes from.</summary>
public sealed class BossEntry
{
    public int Type { get; }
    public string Name { get; }
    public string SourceId { get; }
    public string SourceDisplay { get; }

    /// <summary>Stable id used to save records; survives load order changes and renumbered NPC types.</summary>
    public string Key { get; }

    public EncounterRule Rule { get; }
    public bool IsVanilla => SourceId == BossCatalog.VanillaSourceId;

    public BossEntry(int type, string name, string sourceId, string sourceDisplay, string? key = null)
    {
        Type = type;
        Name = name ?? "";
        SourceId = string.IsNullOrEmpty(sourceId) ? BossCatalog.VanillaSourceId : sourceId;
        SourceDisplay = string.IsNullOrEmpty(sourceDisplay) ? SourceId : sourceDisplay;
        Key = string.IsNullOrEmpty(key) ? SourceId + "/" + type : key;
        Rule = IsVanilla ? EncounterRules.Get(type) : EncounterRule.Default;
    }
}

/// <summary>A starting phase preset expressed as the health threshold it sits below.</summary>
public sealed class PhasePreset
{
    public int Number { get; }
    public string Key { get; }
    public int Percent { get; }

    public PhasePreset(int number, string key, int percent)
    {
        Number = number;
        Key = key;
        Percent = percent;
    }
}

public enum BossLookupError
{
    None,
    EmptyQuery,
    NotFound,
    Ambiguous,
}

public sealed class BossLookupResult
{
    public BossEntry? Entry { get; init; }
    public BossLookupError Error { get; init; }
    public List<BossEntry> Matches { get; init; } = new();
    public bool Found => Entry != null;
}

public enum SpawnRequirement
{
    None,
    Underworld,
}

/// <summary>How one encounter differs from "spawn one NPC at the player".</summary>
public sealed class EncounterRule
{
    public static readonly EncounterRule Default = new();

    /// <summary>Localisation key under Bosses for a player-facing name that differs from the NPC name.</summary>
    public string? NameKey { get; init; }

    /// <summary>NPC types spawned alongside the entry's own type (the second Twin).</summary>
    public IReadOnlyList<int> Companions { get; init; } = Array.Empty<int>();

    /// <summary>NPC types that belong to the fight and keep it going while any of them is alive.</summary>
    public IReadOnlyList<int> Family { get; init; } = Array.Empty<int>();

    /// <summary>False when starting at a chosen phase is meaningless for the encounter.</summary>
    public bool Phases { get; init; } = true;

    public SpawnRequirement Requirement { get; init; }

    public bool Includes(int entryType, int npcType)
        => npcType == entryType || Companions.Contains(npcType) || Family.Contains(npcType);
}

/// <summary>
/// Vanilla encounters that are more than one NPC. Mods built on the same NPC parts are covered at
/// run time instead: any NPC spawned by a practice NPC belongs to the practice encounter.
/// </summary>
public static class EncounterRules
{
    private static readonly Dictionary<int, EncounterRule> Rules = new()
    {
        [13] = new EncounterRule { Family = new[] { 13, 14, 15 }, Phases = false },
        [113] = new EncounterRule { Requirement = SpawnRequirement.Underworld },
        [125] = new EncounterRule { NameKey = "TheTwins", Companions = new[] { 126 } },
        [134] = new EncounterRule { Family = new[] { 134, 135, 136 } },
        [398] = new EncounterRule { NameKey = "MoonLord", Family = new[] { 396, 397, 398 } },
    };

    /// <summary>Segments and limbs that tModLoader flags as bosses but that are not an encounter of their own.</summary>
    private static readonly HashSet<int> Parts = new() { 14, 15, 126, 135, 136, 396, 397 };

    /// <summary>Event bosses that vanilla does not flag as bosses: Mourning Wood, Pumpking, Everscream, Ice Queen, Santa-NK1, Betsy.</summary>
    public static readonly IReadOnlyList<int> ExtraBosses = new[] { 325, 327, 344, 345, 346, 551 };

    public static bool IsPart(int type) => Parts.Contains(type);

    public static EncounterRule Get(int type) => Rules.TryGetValue(type, out EncounterRule? rule) ? rule : EncounterRule.Default;
}

public sealed class PracticeSpawnSpec
{
    public int Type { get; }
    public int Percent { get; }
    public bool PhaseMode { get; }

    public PracticeSpawnSpec(int type, int percent, bool phaseMode)
    {
        Type = type;
        Percent = BossCatalog.ClampPercent(percent);
        PhaseMode = phaseMode;
    }
}

/// <summary>Server-side memory of the last requested boss and any pending automatic respawn.</summary>
public sealed class PracticeSession
{
    public PracticeSpawnSpec? Last { get; private set; }
    public bool Waiting { get; private set; }
    public int TicksLeft { get; private set; }

    public void Remember(PracticeSpawnSpec spec)
    {
        Last = spec;
        Waiting = false;
        TicksLeft = 0;
    }

    public void UpdatePreset(int percent, bool phaseMode)
    {
        if (Last == null)
            return;
        Last = new PracticeSpawnSpec(Last.Type, percent, phaseMode);
    }

    public void CancelRespawn()
    {
        Waiting = false;
        TicksLeft = 0;
    }

    public void Reset()
    {
        Last = null;
        CancelRespawn();
    }

    public bool RequestRespawn(int delayTicks)
    {
        if (Last == null)
            return false;
        Waiting = true;
        TicksLeft = Math.Max(0, delayTicks);
        return true;
    }

    /// <summary>Counts down one tick while the target player is alive; true when the respawn is due.</summary>
    public bool Advance(bool targetAlive)
    {
        if (!Waiting || !targetAlive)
            return false;
        if (TicksLeft > 0)
            TicksLeft--;
        if (TicksLeft > 0)
            return false;
        Waiting = false;
        return true;
    }
}

public enum PracticeRequestKind
{
    Help,
    List,
    Clear,
    Spawn,
    JumpPhase,
    Records,
    ResetRecords,
}

public sealed class PracticeRequest
{
    public PracticeRequestKind Kind { get; init; }
    public string? BossQuery { get; init; }
    public string? SourceQuery { get; init; }
    public int? Percent { get; init; }
    public int? PhaseNumber { get; init; }
    public string? ErrorKey { get; init; }
    public object[] ErrorArgs { get; init; } = Array.Empty<object>();
}

/// <summary>Terraria-free boss list, phase, health and command rules.</summary>
public static class BossCatalog
{
    public const string VanillaSourceId = "Terraria";
    public const int MinPercent = 1;
    public const int MaxPercent = 100;
    public const int MinRespawnDelaySeconds = 0;
    public const int MaxRespawnDelaySeconds = 10;
    public const int TicksPerSecond = 60;

    /// <summary>The phase preset a start belongs to (1 to 4), or 0 for a custom health percent.</summary>
    public static int PhaseNumber(int percent, bool phaseMode)
    {
        percent = ClampPercent(percent);
        if (percent >= MaxPercent)
            return 1;
        if (!phaseMode)
            return 0;
        foreach (PhasePreset preset in PhasePresets)
        {
            if (preset.Percent == percent)
                return preset.Number;
        }
        return 0;
    }

    /// <summary>Whether a spawn site meets the encounter's requirement; tiles are measured from the top of the world.</summary>
    public static bool SiteAllowed(SpawnRequirement requirement, int playerTileY, int underworldTopTile)
        => requirement != SpawnRequirement.Underworld || playerTileY >= underworldTopTile;

    public static int ClampPercent(int percent) => Math.Clamp(percent, MinPercent, MaxPercent);

    public static int RespawnTicks(int seconds)
        => Math.Clamp(seconds, MinRespawnDelaySeconds, MaxRespawnDelaySeconds) * TicksPerSecond;

    /// <summary>Whether an NPC is a hostile enemy that arena cleanup may remove.</summary>
    public static bool IsArenaEnemy(bool active, bool friendly, bool townNpc, bool critter, bool townPet, bool targetDummy)
        => active && !friendly && !townNpc && !critter && !townPet && !targetDummy;

    public static readonly IReadOnlyList<PhasePreset> PhasePresets = new[]
    {
        new PhasePreset(1, "Phase1", 100),
        new PhasePreset(2, "Phase2", 50),
        new PhasePreset(3, "Phase3", 25),
        new PhasePreset(4, "Final", 10),
    };

    public static List<BossEntry> Sort(IEnumerable<BossEntry> entries) => entries
        .OrderBy(e => e.IsVanilla ? 0 : 1)
        .ThenBy(e => e.SourceDisplay, StringComparer.OrdinalIgnoreCase)
        .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
        .ThenBy(e => e.Type)
        .ToList();

    public static List<string?> SourceOptions(IEnumerable<BossEntry> entries)
    {
        var list = entries.ToList();
        var options = new List<string?> { null };
        if (list.Any(e => e.IsVanilla))
            options.Add(VanillaSourceId);
        options.AddRange(list
            .Where(e => !e.IsVanilla)
            .GroupBy(e => e.SourceId)
            .OrderBy(g => g.First().SourceDisplay, StringComparer.OrdinalIgnoreCase)
            .ThenBy(g => g.Key, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.Key));
        return options;
    }

    public static List<BossEntry> Filter(IEnumerable<BossEntry> entries, string? sourceId, string? query)
    {
        string[] tokens = (query ?? "").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        var result = new List<BossEntry>();
        foreach (BossEntry entry in entries)
        {
            if (sourceId != null && entry.SourceId != sourceId)
                continue;
            bool matches = true;
            foreach (string token in tokens)
            {
                if (!Contains(entry.Name, token)
                    && !Contains(entry.SourceDisplay, token)
                    && !Contains(entry.SourceId, token))
                {
                    matches = false;
                    break;
                }
            }
            if (matches)
                result.Add(entry);
        }
        return result;
    }

    private static bool Contains(string value, string token)
        => value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;

    /// <summary>
    /// Starting life for a boss: an exact percent of max health, or for a phase preset the
    /// integer just under that threshold so "below 50%" checks trigger immediately.
    /// </summary>
    public static int CalcStartLife(int lifeMax, int percent, bool phaseThreshold)
    {
        if (lifeMax <= 1)
            return Math.Max(1, lifeMax);
        percent = ClampPercent(percent);
        if (percent >= MaxPercent)
            return lifeMax;
        long scaled = (long)lifeMax * percent / 100L;
        if (phaseThreshold)
            scaled -= 1L;
        return (int)Math.Clamp(scaled, 1L, (long)lifeMax);
    }

    /// <summary>Whole percent of max health, rounded down so 49.99% reads as 49%.</summary>
    public static int PercentOf(int life, int lifeMax)
    {
        if (lifeMax <= 0 || life <= 0)
            return 0;
        long percent = 100L * life / lifeMax;
        return (int)Math.Clamp(percent, 0L, 100L);
    }

    public static BossLookupResult FindBoss(IReadOnlyList<BossEntry> entries, string? query)
    {
        string q = (query ?? "").Trim();
        if (q.Length == 0)
            return new BossLookupResult { Error = BossLookupError.EmptyQuery };

        List<BossEntry> exact = entries
            .Where(e => string.Equals(e.Name, q, StringComparison.OrdinalIgnoreCase))
            .ToList();
        List<BossEntry> matches = exact;
        if (matches.Count == 0)
            matches = entries.Where(e => e.Name.StartsWith(q, StringComparison.OrdinalIgnoreCase)).ToList();
        if (matches.Count == 0)
            matches = Filter(entries, null, q);

        if (matches.Count == 1)
            return new BossLookupResult { Entry = matches[0], Error = BossLookupError.None, Matches = matches };
        return new BossLookupResult
        {
            Error = matches.Count == 0 ? BossLookupError.NotFound : BossLookupError.Ambiguous,
            Matches = matches,
        };
    }
}

/// <summary>Parses /practice arguments into a request or a localized error key.</summary>
public static class PracticeCommandParser
{
    public static PracticeRequest Parse(IReadOnlyList<string> args)
    {
        if (args.Count == 0)
            return new PracticeRequest { Kind = PracticeRequestKind.Help };

        string first = args[0].Trim().ToLowerInvariant();
        switch (first)
        {
            case "help":
                return new PracticeRequest { Kind = PracticeRequestKind.Help };
            case "list":
                return new PracticeRequest
                {
                    Kind = PracticeRequestKind.List,
                    SourceQuery = args.Count > 1 ? string.Join(" ", args.Skip(1)).Trim() : null,
                };
            case "records":
            case "resetrecords":
                return new PracticeRequest
                {
                    Kind = first == "records" ? PracticeRequestKind.Records : PracticeRequestKind.ResetRecords,
                    BossQuery = args.Count > 1 ? string.Join(" ", args.Skip(1)).Trim() : null,
                };
            case "clear":
                if (args.Count != 1)
                    return Error("ClearArgs");
                return new PracticeRequest { Kind = PracticeRequestKind.Clear };
            case "phase":
                if (args.Count != 2 || !int.TryParse(args[1], out int jumpPhase))
                    return Error("PhaseUsage");
                if (jumpPhase < 1 || jumpPhase > BossCatalog.PhasePresets.Count)
                    return Error("PhaseRange");
                return new PracticeRequest
                {
                    Kind = PracticeRequestKind.JumpPhase,
                    PhaseNumber = jumpPhase,
                    Percent = BossCatalog.PhasePresets[jumpPhase - 1].Percent,
                };
        }

        var tokens = args.Where(a => !string.IsNullOrWhiteSpace(a)).Select(a => a.Trim()).ToList();
        if (tokens.Count == 0)
            return Error("BossMissing");

        int? phase = null;
        int? percent = null;
        if (tokens.Count >= 2 && tokens[^2].Equals("phase", StringComparison.OrdinalIgnoreCase))
        {
            if (!int.TryParse(tokens[^1], out int phaseNumber))
                return Error("PhaseRange");
            if (phaseNumber < 1 || phaseNumber > BossCatalog.PhasePresets.Count)
                return Error("PhaseRange");
            phase = phaseNumber;
            tokens.RemoveRange(tokens.Count - 2, 2);
        }

        if (tokens.Count >= 2 && TryParsePercent(tokens[^1], out int parsedPercent))
        {
            if (phase != null)
                return Error("BothPercentAndPhase");
            if (parsedPercent < BossCatalog.MinPercent || parsedPercent > BossCatalog.MaxPercent)
                return Error("PercentRange");
            percent = parsedPercent;
            tokens.RemoveAt(tokens.Count - 1);
        }

        if (tokens.Count == 0)
            return Error("BossMissing");

        if (phase != null)
            percent = BossCatalog.PhasePresets[phase.Value - 1].Percent;

        return new PracticeRequest
        {
            Kind = PracticeRequestKind.Spawn,
            BossQuery = string.Join(" ", tokens),
            Percent = percent,
            PhaseNumber = phase,
        };
    }

    private static bool TryParsePercent(string token, out int percent)
    {
        percent = 0;
        string trimmed = token.EndsWith("%", StringComparison.Ordinal) ? token[..^1] : token;
        if (trimmed.Length == 0 || trimmed.Any(c => c < '0' || c > '9'))
            return false;
        return int.TryParse(trimmed, out percent);
    }

    private static PracticeRequest Error(string key) => new()
    {
        Kind = PracticeRequestKind.Help,
        ErrorKey = key,
    };
}
