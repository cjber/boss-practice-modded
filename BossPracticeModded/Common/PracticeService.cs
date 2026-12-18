using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>Server-side spawning, phase jumping and despawn for practice bosses.</summary>
public static class PracticeService
{
    private static string Msg(string key, params object[] args)
        => Language.GetTextValue("Mods.BossPracticeModded." + key, args);

    public static string SpawnForPlayer(Player player, int npcType, int percent, bool phaseMode)
    {
        BossCatalogSystem system = BossCatalogSystem.Instance;
        if (!system.TryGetEntry(npcType, out BossEntry entry))
            return Msg("Messages.UnknownBoss");
        return Spawn(player, entry, percent, phaseMode);
    }

    public static string Spawn(Player player, BossEntry entry, int percent, bool phaseMode)
    {
        if (player == null || !player.active || player.dead)
            return Msg("Messages.PlayerDead");

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendSpawn(entry.Type, BossCatalog.ClampPercent(percent), phaseMode);
            return Msg("UI.SpawnRequested", entry.Name);
        }

        return SpawnFor(player, entry, percent, phaseMode);
    }

    public static string SpawnFor(Player player, BossEntry entry, int percent, bool phaseMode)
    {
        if (player == null || !player.active || player.dead)
            return Msg("Messages.PlayerDead");

        EncounterRule rule = entry.Rule;
        int clampedPercent = BossCatalog.ClampPercent(percent);
        if (!BossCatalog.SiteAllowed(rule.Requirement, (int)(player.Center.Y / 16f), Main.UnderworldLayer))
            return Msg("Messages.NeedsUnderworld", entry.Name);
        if (!rule.Phases && clampedPercent < BossCatalog.MaxPercent)
            return Msg("Messages.NoPhases", entry.Name);

        BossCatalogSystem system = BossCatalogSystem.Instance;
        ClearActive();
        ClearHostiles(system);

        Vector2 position = FindSpawnPosition(player, 0f);
        int index = SpawnPart(player, entry.Type, position);
        if (index < 0)
            return Msg("Messages.SpawnFailed", entry.Name);

        for (int i = 0; i < rule.Companions.Count; i++)
        {
            float side = i % 2 == 0 ? 14f : -14f;
            if (SpawnPart(player, rule.Companions[i], FindSpawnPosition(player, side)) < 0)
            {
                ClearMembers();
                return Msg("Messages.SpawnFailed", entry.Name);
            }
        }

        system.ActiveWhoAmI = index;
        system.ActiveType = entry.Type;
        system.TargetWhoAmI = player.whoAmI;
        system.Session.Remember(new PracticeSpawnSpec(entry.Type, clampedPercent, phaseMode));
        ApplyHealth(clampedPercent, phaseMode);
        system.BeginAttempt(entry, clampedPercent, phaseMode);
        PracticeNet.BroadcastState();

        return Msg("Messages.Spawned", entry.Name, HealthPercent(system, clampedPercent));
    }

    private static int HealthPercent(BossCatalogSystem system, int fallback)
        => system.TryGetEncounterHealth(out long life, out long lifeMax)
            ? BossCatalog.PercentOf((int)Math.Min(life, int.MaxValue), (int)Math.Min(lifeMax, int.MaxValue))
            : fallback;

    private static int SpawnPart(Player player, int npcType, Vector2 position)
    {
        int index = NPC.NewNPC(
            new EntitySource_Misc(PracticeGlobalNpc.SourceContext),
            (int)position.X,
            (int)position.Y,
            npcType,
            Target: player.whoAmI);
        if (index < 0 || index >= Main.maxNPCs || !Main.npc[index].active)
            return -1;
        Main.npc[index].target = player.whoAmI;
        Main.npc[index].netUpdate = true;
        SyncNPC(index);
        return index;
    }

    /// <summary>Sets every part with its own health pool to the start percent: both Twins, each Moon Lord part, a Destroyer's head.</summary>
    public static void ApplyHealth(int percent, bool phaseMode)
    {
        foreach (NPC npc in Main.npc)
        {
            if (npc.active && npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) && tag.Practice && HasOwnPool(npc, tag))
                SetLife(npc, percent, phaseMode);
        }
    }

    /// <summary>Parts that appear after the spawn (Moon Lord's hands) start at the same health as the rest.</summary>
    public static void ApplyStartHealth(NPC npc)
    {
        PracticeSpawnSpec? spec = BossCatalogSystem.Instance.Session.Last;
        if (spec != null && npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) && HasOwnPool(npc, tag))
            SetLife(npc, spec.Percent, spec.PhaseMode);
    }

    private static bool HasOwnPool(NPC npc, PracticeGlobalNpc tag)
        => BossCatalogSystem.OwnsLife(npc) && (tag.Root || npc.boss || NPCID.Sets.ShouldBeCountedAsBoss[npc.type]);

    private static void SetLife(NPC npc, int percent, bool phaseMode)
    {
        npc.life = Math.Max(1, BossCatalog.CalcStartLife(npc.lifeMax, percent, phaseMode));
        npc.netUpdate = true;
        SyncNPC(npc.whoAmI);
    }

    public static string JumpToPhase(int percent, bool phaseMode)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendJump(BossCatalog.ClampPercent(percent), phaseMode);
            return Msg("UI.JumpRequested");
        }

        BossCatalogSystem system = BossCatalogSystem.Instance;
        if (!system.TryGetActive(out _, out BossEntry entry))
            return Msg("UI.NoActiveStatus");
        if (!entry.Rule.Phases)
            return Msg("Messages.NoPhases", entry.Name);

        int clampedPercent = BossCatalog.ClampPercent(percent);
        ApplyHealth(clampedPercent, phaseMode);
        system.Session.UpdatePreset(clampedPercent, phaseMode);
        // A jump starts a new attempt, so a best time is always filed under the phase the clear began from.
        system.BeginAttempt(entry, clampedPercent, phaseMode);
        PracticeNet.BroadcastState();
        return Msg("Messages.Jumped", entry.Name, HealthPercent(system, clampedPercent));
    }

    /// <summary>Builds the arena around a beacon and reports what stands. Server or singleplayer only.</summary>
    public static string BuildArena(int left, int bottom)
    {
        int standing = PracticeArena.Build(left, bottom);
        int total = ArenaLayout.Cells().Count;
        return standing == total
            ? Msg("Messages.ArenaBuilt")
            : Msg("Messages.ArenaPartial", standing, total);
    }

    /// <summary>A client's build request: only a beacon the player is standing near builds an arena.</summary>
    public static string BuildArenaFor(Player player, int left, int bottom)
    {
        bool beacon = WorldGen.InWorld(left, bottom, 10)
            && Main.tile[left, bottom].HasTile
            && Main.tile[left, bottom].TileType == ModContent.TileType<Content.Tiles.PracticeBeaconTile>();
        bool near = player != null && player.active && Vector2.Distance(player.Center, new Vector2(left * 16f, bottom * 16f)) < 16f * 12f;
        return beacon && near ? BuildArena(left, bottom) : Msg("Messages.ArenaRefused");
    }

    public static string Clear()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendClear();
            return Msg("UI.ClearRequested");
        }

        BossCatalogSystem system = BossCatalogSystem.Instance;
        bool hadBoss = system.ActiveWhoAmI >= 0;
        bool hadWaiting = system.Session.Waiting;
        ClearActive();
        system.Session.CancelRespawn();
        if (BossPracticeConfig.Instance != null && BossPracticeConfig.Instance.ClearOtherEnemies)
            ClearHostiles(system);
        if (hadBoss || hadWaiting)
            PracticeNet.BroadcastState();
        return hadBoss || hadWaiting ? Msg("Messages.Cleared") : Msg("UI.NoActiveStatus");
    }

    /// <summary>Ends the fight in progress, removing every part of it, without cancelling the stored respawn preset.</summary>
    public static void ClearActive()
    {
        BossCatalogSystem system = BossCatalogSystem.Instance;
        system.EndAttempt(AttemptResult.Left);
        ClearMembers();
        system.ActiveWhoAmI = -1;
        system.ActiveType = -1;
    }

    /// <summary>Removes every NPC that belongs to the practice fight, including parts that outlive the boss.</summary>
    public static void ClearMembers()
    {
        foreach (NPC npc in Main.npc)
        {
            if (!npc.active || !npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) || !tag.Practice)
                continue;
            npc.active = false;
            SyncNPC(npc.whoAmI);
        }
        if (Main.wofNPCIndex >= 0 && !Main.npc[Main.wofNPCIndex].active)
            Main.wofNPCIndex = -1;
    }

    private static void ClearHostiles(BossCatalogSystem system)
    {
        if (BossPracticeConfig.Instance == null || !BossPracticeConfig.Instance.ClearOtherEnemies)
            return;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            int type = npc.type;
            bool critter = type >= 0 && type < NPCID.Sets.CountsAsCritter.Length && NPCID.Sets.CountsAsCritter[type];
            bool townPet = type >= 0 && type < NPCID.Sets.IsTownPet.Length && NPCID.Sets.IsTownPet[type];
            if (!BossCatalog.IsArenaEnemy(npc.active, npc.friendly, npc.townNPC, critter, townPet, type == NPCID.TargetDummy))
                continue;
            if (npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) && tag.Practice)
                continue;
            npc.active = false;
            SyncNPC(npc.whoAmI);
        }
    }

    private static void SyncNPC(int whoAmI)
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, whoAmI);
    }

    private static Vector2 FindSpawnPosition(Player player, float tilesRight)
    {
        Vector2 origin = player.Center + new Vector2(tilesRight * 16f, 0f);
        int[] heights = { 12, 16, 20, 24, 9, 28 };
        int[] offsets = { 0, -8, 8, -16, 16, -24, 24 };
        foreach (int dy in heights)
        {
            foreach (int dx in offsets)
            {
                Vector2 pos = origin + new Vector2(dx * 16f, -dy * 16f);
                if (pos.X < 64f || pos.Y < 64f
                    || pos.X > Main.maxTilesX * 16f - 64f
                    || pos.Y > Main.maxTilesY * 16f - 64f)
                    continue;
                if (!Collision.SolidCollision(pos - new Vector2(32f, 32f), 64, 64))
                    return pos;
            }
        }

        Vector2 fallback = origin + new Vector2(0f, -16f * 16f);
        fallback.X = Math.Clamp(fallback.X, 64f, Main.maxTilesX * 16f - 64f);
        fallback.Y = Math.Clamp(fallback.Y, 64f, Main.maxTilesY * 16f - 64f);
        return fallback;
    }
}
