using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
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
    public int TargetWhoAmI { get; set; } = -1;
    public PracticeSession Session { get; } = new();

    // Client mirror, kept in sync by StateSync packets and world data.
    public int ClientActiveWhoAmI { get; set; } = -1;
    public int ClientActiveType { get; set; } = -1;
    public bool ClientWaiting { get; set; }
    public int ClientLastType { get; set; } = -1;
    public int ClientLastPercent { get; set; } = 100;
    public bool ClientLastPhaseMode { get; set; }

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
        ResetRuntimeState();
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

    public bool TryGetTargetPlayer(out Player player)
    {
        player = null!;
        if (TargetWhoAmI < 0 || TargetWhoAmI >= Main.maxPlayers)
            return false;
        Player candidate = Main.player[TargetWhoAmI];
        if (candidate == null || !candidate.active || candidate.dead)
            return false;
        player = candidate;
        return true;
    }

    private bool IsTargetConnected()
    {
        if (TargetWhoAmI < 0 || TargetWhoAmI >= Main.maxPlayers)
            return false;
        Player candidate = Main.player[TargetWhoAmI];
        return candidate != null && candidate.active;
    }

    public bool TryGetRespawnInfo(out BossEntry entry, out int percent, out bool phaseMode)
    {
        entry = null!;
        percent = CurrentLastPercent;
        phaseMode = CurrentLastPhaseMode;
        if (!IsWaiting)
            return false;
        int type = CurrentLastType;
        if (type < 0 || !byType.TryGetValue(type, out BossEntry? found))
            return false;
        entry = found;
        return true;
    }

    public bool IsWaiting => Main.netMode == NetmodeID.MultiplayerClient ? ClientWaiting : Session.Waiting;
    public int CurrentLastType => Main.netMode == NetmodeID.MultiplayerClient ? ClientLastType : Session.Last?.Type ?? -1;
    public int CurrentLastPercent => Main.netMode == NetmodeID.MultiplayerClient ? ClientLastPercent : Session.Last?.Percent ?? 100;
    public bool CurrentLastPhaseMode => Main.netMode == NetmodeID.MultiplayerClient ? ClientLastPhaseMode : Session.Last?.PhaseMode ?? false;

    public override void PostUpdateEverything()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        BossPracticeConfig? config = BossPracticeConfig.Instance;
        bool autoRespawn = config != null && config.AutoRespawn;

        if (ActiveWhoAmI >= 0)
        {
            bool gone = ActiveWhoAmI >= Main.maxNPCs
                || !Main.npc[ActiveWhoAmI].active
                || Main.npc[ActiveWhoAmI].life <= 0
                || Main.npc[ActiveWhoAmI].type != ActiveType;
            bool targetDead = autoRespawn && !TryGetTargetPlayer(out _);
            if (gone || targetDead)
            {
                if (gone)
                {
                    ActiveWhoAmI = -1;
                    ActiveType = -1;
                }
                else
                {
                    PracticeService.ClearActive();
                }
                if (!autoRespawn || config == null || !Session.RequestRespawn(BossCatalog.RespawnTicks(config.RespawnDelaySeconds)))
                    TargetWhoAmI = -1;
                PracticeNet.BroadcastState();
            }
        }

        if (!Session.Waiting)
            return;

        if (!autoRespawn)
        {
            Session.CancelRespawn();
            PracticeNet.BroadcastState();
            return;
        }

        if (!IsTargetConnected())
        {
            Session.CancelRespawn();
            TargetWhoAmI = -1;
            PracticeNet.BroadcastState();
            return;
        }

        bool targetAlive = TryGetTargetPlayer(out Player target);
        if (!Session.Advance(targetAlive))
            return;

        PracticeSpawnSpec? spec = Session.Last;
        if (spec == null || !TryGetEntry(spec.Type, out BossEntry entry) || !targetAlive)
        {
            Session.CancelRespawn();
            PracticeNet.BroadcastState();
            return;
        }

        string message = PracticeService.SpawnAutoRespawn(target, entry, spec.Percent, spec.PhaseMode);
        PracticeNet.NotifyAll(message, new Color(255, 222, 150));
    }

    public void WriteState(BinaryWriter writer)
    {
        writer.Write(ActiveWhoAmI);
        writer.Write(ActiveType);
        writer.Write(Session.Waiting);
        if (Session.Last == null)
        {
            writer.Write(-1);
            writer.Write(100);
            writer.Write(false);
        }
        else
        {
            writer.Write(Session.Last.Type);
            writer.Write(Session.Last.Percent);
            writer.Write(Session.Last.PhaseMode);
        }
    }

    public void ReadState(BinaryReader reader)
    {
        ClientActiveWhoAmI = reader.ReadInt32();
        ClientActiveType = reader.ReadInt32();
        ClientWaiting = reader.ReadBoolean();
        ClientLastType = reader.ReadInt32();
        ClientLastPercent = reader.ReadInt32();
        ClientLastPhaseMode = reader.ReadBoolean();
    }

    public override void NetSend(BinaryWriter writer) => WriteState(writer);

    public override void NetReceive(BinaryReader reader) => ReadState(reader);

    public override void OnWorldUnload() => ResetRuntimeState();

    public override void ClearWorld() => ResetRuntimeState();

    private void ResetRuntimeState()
    {
        ActiveWhoAmI = -1;
        ActiveType = -1;
        TargetWhoAmI = -1;
        Session.Reset();
        ClientActiveWhoAmI = -1;
        ClientActiveType = -1;
        ClientWaiting = false;
        ClientLastType = -1;
        ClientLastPercent = 100;
        ClientLastPhaseMode = false;
    }
}
