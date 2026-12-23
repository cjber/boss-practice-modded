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

    private const string BeaconTag = "beacon";

    private bool boundDefaults;

    /// <summary>Left column of the beacon this player respawns at, or -1. Vanilla spawn points need a walled room, so the beacon keeps its own.</summary>
    public int BeaconX { get; set; } = -1;
    public int BeaconBottom { get; private set; }
    private int beaconWorld;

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
        else if (BossPracticeUiSystem.Instance.IsOpen && triggersSet.Inventory)
        {
            BossPracticeUiSystem.Instance.Close();
            Player.releaseInventory = false;
        }
    }

    public void SetBeacon(int left, int bottom)
    {
        BeaconX = left;
        BeaconBottom = bottom;
        beaconWorld = Main.worldID;
    }

    /// <summary>Moves the player to their beacon when it is still standing in this world; forgets it when its tile is loaded and gone.</summary>
    public void ReturnToBeacon()
    {
        if (BeaconX < 0)
            return;
        // A multiplayer client only has the tiles the server has sent: an unloaded section says nothing about the beacon.
        if (beaconWorld == Main.worldID && WorldGen.InWorld(BeaconX, BeaconBottom, 10) && Main.netMode == Terraria.ID.NetmodeID.MultiplayerClient
            && !Main.sectionManager.SectionLoaded(Netplay.GetSectionX(BeaconX), Netplay.GetSectionY(BeaconBottom)))
            return;
        bool standing = beaconWorld == Main.worldID && WorldGen.InWorld(BeaconX, BeaconBottom, 10)
            && Main.tile[BeaconX, BeaconBottom].HasTile
            && Main.tile[BeaconX, BeaconBottom].TileType == ModContent.TileType<Content.Tiles.PracticeBeaconTile>();
        if (!standing)
        {
            BeaconX = -1;
            return;
        }
        Player.velocity = Vector2.Zero;
        Player.Bottom = new Vector2((BeaconX + 1) * 16f, (BeaconBottom + 1) * 16f);
        Player.fallStart = (int)(Player.position.Y / 16f);
        if (Main.netMode != Terraria.ID.NetmodeID.SinglePlayer)
            NetMessage.SendData(Terraria.ID.MessageID.PlayerControls, number: Player.whoAmI);
    }

    public override void OnRespawn()
    {
        ReturnToBeacon();
    }

    public override void SaveData(TagCompound tag)
    {
        if (BeaconX >= 0)
            tag[BeaconTag] = new TagCompound { ["x"] = BeaconX, ["bottom"] = BeaconBottom, ["world"] = beaconWorld };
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
        BeaconX = -1;
        if (tag.ContainsKey(BeaconTag))
        {
            TagCompound beacon = tag.GetCompound(BeaconTag);
            BeaconX = beacon.GetInt("x");
            BeaconBottom = beacon.GetInt("bottom");
            beaconWorld = beacon.GetInt("world");
        }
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
