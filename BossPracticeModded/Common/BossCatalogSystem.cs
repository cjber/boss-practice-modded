using System.Collections.Generic;
using System.Linq;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Localization;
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
    public PracticeAttempt Attempt { get; } = new();

    /// <summary>Set when a counted part of the fight dies, so the fight ends as cleared rather than left.</summary>
    public bool KillSeen { get; private set; }

    // Client mirror, kept in sync by StateSync packets and world data.
    public int ClientActiveWhoAmI { get; set; } = -1;
    public int ClientActiveType { get; set; } = -1;
    public bool ClientWaiting { get; set; }
    public int ClientLastType { get; set; } = -1;
    public int ClientLastPercent { get; set; } = 100;
    public bool ClientLastPhaseMode { get; set; }
    public bool ClientAttemptRunning { get; set; }
    public int ClientAttemptTicks { get; set; }
    public int ClientAttemptStartKey { get; set; }
    private uint clientAttemptSyncedAt;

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
            bool vanilla = type < NPCID.Count;
            if (vanilla && EncounterRules.IsPart(type))
                continue;
            bool extra = vanilla && EncounterRules.ExtraBosses.Contains(type);
            if (!extra && !sample.boss && !NPCID.Sets.ShouldBeCountedAsBoss[type])
                continue;
            ModNPC? modNpc = NPCLoader.GetNPC(type);
            string name = Lang.GetNPCNameValue(type);
            string? nameKey = vanilla ? EncounterRules.Get(type).NameKey : null;
            if (nameKey != null)
                name = Language.GetTextValue("Mods.BossPracticeModded.Bosses." + nameKey);
            if (string.IsNullOrWhiteSpace(name))
                name = "NPC " + type;
            string sourceId = modNpc?.Mod.Name ?? BossCatalog.VanillaSourceId;
            string sourceDisplay = modNpc?.Mod.DisplayNameClean ?? "Terraria";
            string key = modNpc != null ? modNpc.FullName : "Terraria/" + NPCID.Search.GetName(type);
            entries.Add(new BossEntry(type, name, sourceId, sourceDisplay, key));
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

    public bool TryGetEntryByKey(string key, out BossEntry entry)
    {
        entry = Entries.Find(e => e.Key == key)!;
        return entry != null;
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

    public bool AttemptRunning => Main.netMode == NetmodeID.MultiplayerClient ? ClientAttemptRunning : Attempt.Running;
    public int AttemptStartKey => Main.netMode == NetmodeID.MultiplayerClient ? ClientAttemptStartKey : Attempt.StartKey;

    /// <summary>Fight time in ticks; clients count forward from the last sync so the clock moves between packets.</summary>
    public int AttemptTicks
    {
        get
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                return Attempt.Ticks;
            if (!ClientAttemptRunning)
                return ClientAttemptTicks;
            return ClientAttemptTicks + (int)(Main.GameUpdateCount - clientAttemptSyncedAt);
        }
    }

    /// <summary>
    /// Whether an NPC belongs to the active fight. The server knows exactly (practice spawns and
    /// everything they spawn are tagged); clients only know which NPC types the encounter lists.
    /// </summary>
    public bool IsMember(NPC npc, bool requireActive = true)
    {
        int type = CurrentActiveType;
        if ((requireActive && !npc.active) || type < 0 || !TryGetEntry(type, out BossEntry entry))
            return false;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return entry.Rule.Includes(type, npc.type);
        if (!npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) || !tag.Practice)
            return false;
        return tag.Root || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type] || entry.Rule.Includes(type, npc.type);
    }

    /// <summary>A part with its own health pool: segments that mirror a shared pool are left out.</summary>
    public static bool OwnsLife(NPC npc) => npc.realLife < 0 || npc.realLife == npc.whoAmI;

    public bool TryGetActive(out NPC npc, out BossEntry entry)
    {
        npc = null!;
        entry = null!;
        int type = CurrentActiveType;
        if (CurrentActiveWhoAmI < 0 || !byType.TryGetValue(type, out BossEntry? found))
            return false;
        NPC? primary = null;
        foreach (NPC candidate in Main.npc)
        {
            if (candidate.life <= 0 || !IsMember(candidate))
                continue;
            if (candidate.whoAmI == CurrentActiveWhoAmI && candidate.type == type)
            {
                primary = candidate;
                break;
            }
            primary ??= candidate;
        }
        if (primary == null)
            return false;
        npc = primary;
        entry = found;
        return true;
    }

    /// <summary>Health of everything with its own pool, so both Twins and every Moon Lord part count.</summary>
    public bool TryGetEncounterHealth(out long life, out long lifeMax)
    {
        life = 0;
        lifeMax = 0;
        if (CurrentActiveWhoAmI < 0)
            return false;
        foreach (NPC npc in Main.npc)
        {
            if (npc.life <= 0 || !IsMember(npc) || !OwnsLife(npc))
                continue;
            life += npc.life;
            lifeMax += npc.lifeMax;
        }
        return lifeMax > 0;
    }

    /// <summary>The kill of the last living counted part marks the fight as cleared; a part that despawns does not.</summary>
    public void NoteKilled(NPC npc)
    {
        if (!IsMember(npc, requireActive: false))
            return;
        foreach (NPC other in Main.npc)
        {
            if (other.whoAmI != npc.whoAmI && other.life > 0 && IsMember(other))
                return;
        }
        KillSeen = true;
    }

    public void BeginAttempt(BossEntry entry, int percent, bool phaseMode)
    {
        Attempt.Start(entry.Key, BossCatalog.PhaseNumber(percent, phaseMode));
        KillSeen = false;
    }

    /// <summary>Stops the clock and hands the result to the player who started the fight.</summary>
    public void EndAttempt(AttemptResult result)
    {
        AttemptReport? report = Attempt.Finish(result);
        if (report != null)
            PracticeNet.ReportAttempt(TargetWhoAmI, report);
    }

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
            Attempt.Tick();
            bool alive = false;
            foreach (NPC npc in Main.npc)
            {
                if (npc.life > 0 && IsMember(npc))
                {
                    alive = true;
                    break;
                }
            }
            bool targetConnected = IsTargetConnected();
            bool targetDead = targetConnected && Main.player[TargetWhoAmI].dead;
            bool broadcast = false;

            if (!alive)
            {
                EndAttempt(KillSeen ? AttemptResult.Cleared : AttemptResult.Left);
                PracticeService.ClearMembers();
                ActiveWhoAmI = -1;
                ActiveType = -1;
                broadcast = true;
            }
            else if (!targetConnected)
            {
                PracticeService.ClearActive();
                broadcast = true;
            }
            else if (targetDead)
            {
                if (Attempt.Running)
                {
                    EndAttempt(AttemptResult.Died);
                    broadcast = true;
                }
                if (autoRespawn)
                {
                    PracticeService.ClearActive();
                    broadcast = true;
                }
            }

            if (broadcast)
            {
                if (ActiveWhoAmI < 0
                    && (!autoRespawn || config == null || !Session.RequestRespawn(BossCatalog.RespawnTicks(config.RespawnDelaySeconds))))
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

        string message = PracticeService.SpawnFor(target, entry, spec.Percent, spec.PhaseMode);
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
        writer.Write(Attempt.Running);
        writer.Write(Attempt.Ticks);
        writer.Write(Attempt.StartKey);
    }

    public void ReadState(BinaryReader reader)
    {
        ClientActiveWhoAmI = reader.ReadInt32();
        ClientActiveType = reader.ReadInt32();
        ClientWaiting = reader.ReadBoolean();
        ClientLastType = reader.ReadInt32();
        ClientLastPercent = reader.ReadInt32();
        ClientLastPhaseMode = reader.ReadBoolean();
        ClientAttemptRunning = reader.ReadBoolean();
        ClientAttemptTicks = reader.ReadInt32();
        ClientAttemptStartKey = reader.ReadInt32();
        clientAttemptSyncedAt = Main.GameUpdateCount;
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
        Attempt.Reset();
        KillSeen = false;
        ClientActiveWhoAmI = -1;
        ClientActiveType = -1;
        ClientWaiting = false;
        ClientLastType = -1;
        ClientLastPercent = 100;
        ClientLastPhaseMode = false;
        ClientAttemptRunning = false;
        ClientAttemptTicks = 0;
        ClientAttemptStartKey = 0;
    }
}
