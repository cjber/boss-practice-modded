using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>
/// Builds the loaded boss catalog from vanilla and modded NPC templates, and tracks the single
/// active practice boss on the server (and its mirror on multiplayer clients).
/// </summary>
public class BossCatalogSystem : ModSystem
{
    public static BossCatalogSystem Instance => ModContent.GetInstance<BossCatalogSystem>();

    public List<BossEntry> Entries { get; private set; } = new();
    private readonly Dictionary<int, BossEntry> byType = new();
    public bool Built { get; private set; }

    // Server and singleplayer tracking.
    public int ActiveWhoAmI { get; set; } = -1;
    public int ActiveType { get; set; } = -1;

    // Client mirror, kept in sync by StateSync packets and world data.
    public int ClientActiveWhoAmI { get; set; } = -1;
    public int ClientActiveType { get; set; } = -1;

    public override void OnWorldLoad()
    {
        if (!Built)
            Build();
    }

    public void EnsureBuilt()
    {
        if (!Built)
            Build();
    }

    public override void Unload()
    {
        Entries = new List<BossEntry>();
        byType.Clear();
        Built = false;
        ActiveWhoAmI = -1;
        ActiveType = -1;
        ClientActiveWhoAmI = -1;
        ClientActiveType = -1;
    }

    public void Build()
    {
        var entries = new List<BossEntry>();
        for (int type = 0; type < NPCLoader.NPCCount; type++)
        {
            if (!ContentSamples.NpcsByNetId.TryGetValue(type, out NPC? sample) || sample == null)
                continue;
            if (!sample.boss && !NPCID.Sets.ShouldBeCountedAsBoss[type])
                continue;
            ModNPC? modNpc = NPCLoader.GetNPC(type);
            string name = Lang.GetNPCNameValue(type);
            if (string.IsNullOrWhiteSpace(name))
                name = "NPC " + type;
            string sourceId = modNpc?.Mod.Name ?? BossCatalog.VanillaSourceId;
            string sourceDisplay = modNpc?.Mod.DisplayNameClean ?? "Terraria";
            entries.Add(new BossEntry(type, name, sourceId, sourceDisplay));
        }

        Entries = BossCatalog.Sort(entries);
        byType.Clear();
        foreach (BossEntry entry in Entries)
            byType[entry.Type] = entry;
        Built = true;
        int modded = 0;
        foreach (BossEntry entry in Entries)
        {
            if (!entry.IsVanilla)
                modded++;
        }
        Mod.Logger.Info($"Boss Practice Modded catalog built with {Entries.Count} bosses ({modded} modded)");
    }

    public bool TryGetEntry(int type, out BossEntry entry)
    {
        if (byType.TryGetValue(type, out BossEntry? found))
        {
            entry = found;
            return true;
        }
        entry = null!;
        return false;
    }

    public int CurrentActiveWhoAmI => Main.netMode == NetmodeID.MultiplayerClient ? ClientActiveWhoAmI : ActiveWhoAmI;
    public int CurrentActiveType => Main.netMode == NetmodeID.MultiplayerClient ? ClientActiveType : ActiveType;

    public bool TryGetActive(out NPC npc, out BossEntry entry)
    {
        npc = null!;
        entry = null!;
        int whoAmI = CurrentActiveWhoAmI;
        int type = CurrentActiveType;
        if (whoAmI < 0 || whoAmI >= Main.maxNPCs || type < 0)
            return false;
        NPC candidate = Main.npc[whoAmI];
        if (!candidate.active || candidate.type != type || candidate.life <= 0)
            return false;
        if (!byType.TryGetValue(type, out BossEntry? found))
            return false;
        npc = candidate;
        entry = found;
        return true;
    }

    public bool IsPracticeBoss(NPC npc)
        => ActiveWhoAmI >= 0 && npc.whoAmI == ActiveWhoAmI && npc.type == ActiveType;

    public override void PostUpdateEverything()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;
        if (ActiveWhoAmI < 0)
            return;
        bool gone = ActiveWhoAmI >= Main.maxNPCs
            || !Main.npc[ActiveWhoAmI].active
            || Main.npc[ActiveWhoAmI].life <= 0
            || Main.npc[ActiveWhoAmI].type != ActiveType;
        if (!gone)
            return;
        ActiveWhoAmI = -1;
        ActiveType = -1;
        PracticeNet.BroadcastState();
    }

    public override void NetSend(BinaryWriter writer)
    {
        writer.Write(ActiveWhoAmI);
        writer.Write(ActiveType);
    }

    public override void NetReceive(BinaryReader reader)
    {
        ClientActiveWhoAmI = reader.ReadInt32();
        ClientActiveType = reader.ReadInt32();
    }

    public override void OnWorldUnload()
    {
        ActiveWhoAmI = -1;
        ActiveType = -1;
        ClientActiveWhoAmI = -1;
        ClientActiveType = -1;
    }

    public override void ClearWorld()
    {
        ActiveWhoAmI = -1;
        ActiveType = -1;
        ClientActiveWhoAmI = -1;
        ClientActiveType = -1;
    }
}
