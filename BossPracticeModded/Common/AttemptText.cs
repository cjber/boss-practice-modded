using Terraria.Localization;

namespace BossPracticeModded.Common;

/// <summary>Player-facing text for records and finished attempts.</summary>
public static class AttemptText
{
    private static string L(string key, params object[] args)
        => Language.GetTextValue("Mods.BossPracticeModded." + key, args);

    public static string StartName(int startKey) => startKey switch
    {
        1 => L("UI.Phase1"),
        2 => L("UI.Phase2"),
        3 => L("UI.Phase3"),
        4 => L("UI.Final"),
        _ => L("Attempts.StartCustom"),
    };

    public static string Line(string boss, AttemptReport report, RecordUpdate update)
    {
        string start = StartName(report.StartKey);
        string time = PracticeTime.Format(report.Ticks);
        if (report.Result == AttemptResult.Died)
            return L("Attempts.Died", boss, time, start);
        if (update.NewBest)
        {
            return update.PreviousBest > 0
                ? L("Attempts.ClearedNewBest", boss, start, time, PracticeTime.Format(update.PreviousBest))
                : L("Attempts.ClearedFirst", boss, start, time);
        }
        return update.Best > 0
            ? L("Attempts.Cleared", boss, start, time, PracticeTime.Format(update.Best))
            : L("Attempts.ClearedCustom", boss, start, time);
    }
}
