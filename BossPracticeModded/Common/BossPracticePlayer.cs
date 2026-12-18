using System.Collections.Generic;
using Terraria;
using Terraria.GameInput;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;

namespace BossPracticeModded.Common;

public class BossPracticePlayer : ModPlayer
{
    private const string RecordsTag = "records";

    private bool boundDefaults;

    /// <summary>Attempt records, saved with the character so they follow the player between worlds and servers.</summary>
    public PracticeRecords Records { get; } = new();

    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if (Main.dedServ)
            return;
        if (!boundDefaults)
        {
            boundDefaults = true;
            BossPracticeModded.EnsureKeybindDefaults();
        }
        if (BossPracticeModded.OpenMenuKeybind?.JustPressed == true)
            BossPracticeUiSystem.Instance.Toggle();
    }

    public override void SaveData(TagCompound tag)
    {
        var list = new List<TagCompound>();
        foreach (KeyValuePair<string, BossRecord> pair in Records.All)
        {
            BossRecord record = pair.Value;
            var bestStarts = new List<int>();
            var bestTicks = new List<int>();
            foreach (KeyValuePair<int, int> best in record.Best)
            {
                bestStarts.Add(best.Key);
                bestTicks.Add(best.Value);
            }
            list.Add(new TagCompound
            {
                ["boss"] = pair.Key,
                ["attempts"] = record.Attempts,
                ["clears"] = record.Clears,
                ["deaths"] = record.Deaths,
                ["lastResult"] = (int)record.LastResult,
                ["lastTicks"] = record.LastTicks,
                ["lastStart"] = record.LastStartKey,
                ["bestStarts"] = bestStarts,
                ["bestTicks"] = bestTicks,
            });
        }
        if (list.Count > 0)
            tag[RecordsTag] = list;
    }

    public override void LoadData(TagCompound tag)
    {
        Records.ResetAll();
        foreach (TagCompound entry in tag.GetList<TagCompound>(RecordsTag))
        {
            var record = new BossRecord
            {
                Attempts = entry.GetInt("attempts"),
                Clears = entry.GetInt("clears"),
                Deaths = entry.GetInt("deaths"),
                LastResult = (AttemptResult)entry.GetInt("lastResult"),
                LastTicks = entry.GetInt("lastTicks"),
                LastStartKey = entry.GetInt("lastStart"),
            };
            IList<int> starts = entry.GetList<int>("bestStarts");
            IList<int> ticks = entry.GetList<int>("bestTicks");
            for (int i = 0; i < starts.Count && i < ticks.Count; i++)
                record.Best[starts[i]] = ticks[i];
            Records.Restore(entry.GetString("boss"), record);
        }
    }

    /// <summary>Records a finished attempt and, unless turned off, says how it went in chat.</summary>
    public void ReceiveAttempt(AttemptReport report)
    {
        RecordUpdate update = Records.Apply(report);
        if (Main.dedServ || Player.whoAmI != Main.myPlayer || report.Result == AttemptResult.Left)
            return;
        BossPracticeClientConfig? config = BossPracticeClientConfig.Instance;
        if (config == null || !config.ChatLines)
            return;
        if (BossCatalogSystem.Instance.TryGetEntryByKey(report.BossKey, out BossEntry entry))
            Main.NewText(AttemptText.Line(entry.Name, report, update), new Color(255, 222, 150));
    }
}
