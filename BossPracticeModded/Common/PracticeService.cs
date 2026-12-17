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

        return SpawnInternal(player, entry, percent, phaseMode);
    }

    public static string SpawnAutoRespawn(Player player, BossEntry entry, int percent, bool phaseMode)
        => SpawnInternal(player, entry, percent, phaseMode);

    private static string SpawnInternal(Player player, BossEntry entry, int percent, bool phaseMode)
    {
        if (player == null || !player.active || player.dead)
            return Msg("Messages.PlayerDead");

        BossCatalogSystem system = BossCatalogSystem.Instance;
        int clampedPercent = BossCatalog.ClampPercent(percent);
        ClearActive();
        ClearHostiles(system);

        Vector2 position = FindSpawnPosition(player);
        int index = NPC.NewNPC(
            new EntitySource_Misc("BossPracticeModded"),
            (int)position.X,
            (int)position.Y,
            entry.Type,
            Target: player.whoAmI);
        if (index < 0 || index >= Main.maxNPCs || !Main.npc[index].active)
            return Msg("Messages.SpawnFailed", entry.Name);

        NPC npc = Main.npc[index];
        npc.target = player.whoAmI;
        npc.life = Math.Max(1, BossCatalog.CalcStartLife(npc.lifeMax, clampedPercent, phaseMode));
        npc.netUpdate = true;
        SyncNPC(index);

        system.ActiveWhoAmI = index;
        system.ActiveType = entry.Type;
        system.TargetWhoAmI = player.whoAmI;
        system.Session.Remember(new PracticeSpawnSpec(entry.Type, clampedPercent, phaseMode));
        PracticeNet.BroadcastState();

        return Msg("Messages.Spawned", entry.Name, BossCatalog.PercentOf(npc.life, npc.lifeMax));
    }

    public static string JumpToPhase(int percent, bool phaseMode)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendJump(BossCatalog.ClampPercent(percent), phaseMode);
            return Msg("UI.JumpRequested");
        }

        BossCatalogSystem system = BossCatalogSystem.Instance;
        if (!system.TryGetActive(out NPC npc, out BossEntry entry))
            return Msg("UI.NoActiveStatus");

        int clampedPercent = BossCatalog.ClampPercent(percent);
        npc.life = Math.Max(1, BossCatalog.CalcStartLife(npc.lifeMax, clampedPercent, phaseMode));
        npc.netUpdate = true;
        SyncNPC(npc.whoAmI);
        system.Session.UpdatePreset(clampedPercent, phaseMode);
        return Msg("Messages.Jumped", entry.Name, BossCatalog.PercentOf(npc.life, npc.lifeMax));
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

    /// <summary>Removes the active practice boss without cancelling the stored respawn preset.</summary>
    public static void ClearActive()
    {
        BossCatalogSystem system = BossCatalogSystem.Instance;
        if (system.ActiveWhoAmI >= 0 && system.ActiveWhoAmI < Main.maxNPCs)
        {
            NPC old = Main.npc[system.ActiveWhoAmI];
            if (old.active)
            {
                old.active = false;
                SyncNPC(old.whoAmI);
            }
        }
        system.ActiveWhoAmI = -1;
        system.ActiveType = -1;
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
            if (system.IsPracticeBoss(npc))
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

    private static Vector2 FindSpawnPosition(Player player)
    {
        Vector2 origin = player.Center;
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
