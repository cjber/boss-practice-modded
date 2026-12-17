#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace BossPracticeModded.Common;

/// <summary>One spawnable boss in the loaded content, with the mod it comes from.</summary>
public sealed class BossEntry
{
    public int Type { get; }
    public string Name { get; }
    public string SourceId { get; }
    public string SourceDisplay { get; }
    public bool IsVanilla => SourceId == BossCatalog.VanillaSourceId;

    public BossEntry(int type, string name, string sourceId, string sourceDisplay)
    {
        Type = type;
        Name = name ?? "";
        SourceId = string.IsNullOrEmpty(sourceId) ? BossCatalog.VanillaSourceId : sourceId;
        SourceDisplay = string.IsNullOrEmpty(sourceDisplay) ? SourceId : sourceDisplay;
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
