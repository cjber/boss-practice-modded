#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;

namespace BossPracticeModded.Common;

public enum AttemptResult : byte
{
    Cleared = 0,
    Died = 1,
    Left = 2,
}

/// <summary>How one attempt ended: the boss, the phase it started from and the time it took.</summary>
public sealed class AttemptReport
{
    public string BossKey { get; }
    public int StartKey { get; }
    public int Ticks { get; }
    public AttemptResult Result { get; }

    public AttemptReport(string bossKey, int startKey, int ticks, AttemptResult result)
    {
        BossKey = bossKey ?? "";
        StartKey = Math.Max(0, startKey);
        Ticks = Math.Max(0, ticks);
        Result = Enum.IsDefined(result) ? result : AttemptResult.Left;
    }
}

/// <summary>The stopwatch for one fight, from spawn to the moment it ends.</summary>
public sealed class PracticeAttempt
{
    public string BossKey { get; private set; } = "";
    public int StartKey { get; private set; }
    public int Ticks { get; private set; }
    public bool Running { get; private set; }

    public void Start(string bossKey, int startKey)
    {
        BossKey = bossKey;
        StartKey = startKey;
        Ticks = 0;
        Running = true;
    }

    public void Tick()
    {
        if (Running && Ticks < int.MaxValue)
            Ticks++;
    }

    /// <summary>Stops the clock; null when no fight was running, so each fight reports once.</summary>
    public AttemptReport? Finish(AttemptResult result)
    {
        if (!Running)
            return null;
        Running = false;
        return new AttemptReport(BossKey, StartKey, Ticks, result);
    }

    public void Reset()
    {
        BossKey = "";
        StartKey = 0;
        Ticks = 0;
        Running = false;
    }
}

/// <summary>Everything a player has recorded against one boss.</summary>
public sealed class BossRecord
{
    public int Attempts { get; set; }
    public int Clears { get; set; }
    public int Deaths { get; set; }
    public AttemptResult LastResult { get; set; } = AttemptResult.Left;
    public int LastTicks { get; set; }
    public int LastStartKey { get; set; }

    /// <summary>Best clear time in ticks by start phase (1 to 4). Custom health starts have no best.</summary>
    public Dictionary<int, int> Best { get; } = new();
}

public readonly record struct RecordUpdate(bool NewBest, int PreviousBest, int Best);

/// <summary>A player's attempt records, keyed by boss.</summary>
public sealed class PracticeRecords
{
    private readonly Dictionary<string, BossRecord> byBoss = new();

    public IEnumerable<KeyValuePair<string, BossRecord>> All => byBoss;

    public BossRecord? Get(string bossKey) => byBoss.TryGetValue(bossKey, out BossRecord? record) ? record : null;

    public RecordUpdate Apply(AttemptReport report)
    {
        if (!byBoss.TryGetValue(report.BossKey, out BossRecord? record))
        {
            record = new BossRecord();
            byBoss[report.BossKey] = record;
        }
        record.Attempts++;
        record.LastResult = report.Result;
        record.LastTicks = report.Ticks;
        record.LastStartKey = report.StartKey;
        if (report.Result == AttemptResult.Died)
            record.Deaths++;
        if (report.Result != AttemptResult.Cleared)
            return new RecordUpdate(false, 0, BestFor(record, report.StartKey));

        record.Clears++;
        int previous = BestFor(record, report.StartKey);
        if (report.StartKey < 1 || report.Ticks < 1)
            return new RecordUpdate(false, previous, previous);
        bool better = previous == 0 || report.Ticks < previous;
        if (better)
            record.Best[report.StartKey] = report.Ticks;
        return new RecordUpdate(better, previous, better ? report.Ticks : previous);
    }

    public static int BestFor(BossRecord record, int startKey)
        => record.Best.TryGetValue(startKey, out int ticks) ? ticks : 0;

    /// <summary>Clears one boss's record; false when it had none.</summary>
    public bool Reset(string bossKey) => byBoss.Remove(bossKey);

    public int ResetAll()
    {
        int count = byBoss.Count;
        byBoss.Clear();
        return count;
    }

    /// <summary>Restores a saved record, dropping values a damaged save could hold.</summary>
    public void Restore(string bossKey, BossRecord record)
    {
        if (string.IsNullOrEmpty(bossKey))
            return;
        record.Attempts = Math.Max(0, record.Attempts);
        record.Clears = Math.Max(0, record.Clears);
        record.Deaths = Math.Max(0, record.Deaths);
        record.LastTicks = Math.Max(0, record.LastTicks);
        record.LastStartKey = Math.Max(0, record.LastStartKey);
        if (!Enum.IsDefined(record.LastResult))
            record.LastResult = AttemptResult.Left;
        foreach (int key in record.Best.Where(p => p.Key < 1 || p.Value < 1).Select(p => p.Key).ToList())
            record.Best.Remove(key);
        byBoss[bossKey] = record;
    }
}

public static class PracticeTime
{
    public const int TicksPerSecond = BossCatalog.TicksPerSecond;

    /// <summary>Minutes, seconds and tenths, rounded down: 83.4 seconds reads 1:23.4.</summary>
    public static string Format(int ticks)
    {
        long tenths = Math.Max(0L, ticks) * 10L / TicksPerSecond;
        long minutes = tenths / 600L;
        long seconds = tenths / 10L % 60L;
        return $"{minutes}:{seconds:00}.{tenths % 10L}";
    }
}
