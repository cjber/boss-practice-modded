using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>
/// Server-side checks run by scripts/smoke.sh when BOSS_PRACTICE_TEST=1. They log PASS/FAIL
/// lines that the smoke script reads; the normal game never sets the variable.
/// </summary>
public class BossPracticeTestSystem : ModSystem
{
    private const string Prefix = "BOSS_PRACTICE_TEST";

    private static readonly string[] LocalisationKeys =
    {
        "Keybinds.OpenMenu.DisplayName",
        "UI.Title",
        "UI.Subtitle",
        "UI.SearchPlaceholder",
        "UI.FilterAll",
        "UI.FilterVanilla",
        "UI.FilterMod",
        "UI.Count",
        "UI.Empty",
        "UI.SelectHint",
        "UI.SelectHintDetail",
        "UI.SourceVanilla",
        "UI.SourceMod",
        "UI.StartPhase",
        "UI.Phase1",
        "UI.Phase2",
        "UI.Phase3",
        "UI.Final",
        "UI.PercentFull",
        "UI.PercentBelow",
        "UI.PhaseButton",
        "UI.PhaseFullInfo",
        "UI.PhaseBelowInfo",
        "UI.Spawn",
        "UI.ActiveTitle",
        "UI.NoActiveBoss",
        "UI.Respawning",
        "UI.RespawningAt",
        "UI.RespawningBelow",
        "UI.ActiveHealth",
        "UI.JumpLabel",
        "UI.Despawn",
        "UI.SpawnRequested",
        "UI.JumpRequested",
        "UI.ClearRequested",
        "UI.NoActiveStatus",
        "Messages.NoPlayer",
        "Messages.UnknownBoss",
        "Messages.PlayerDead",
        "Messages.SpawnFailed",
        "Messages.Spawned",
        "Messages.Jumped",
        "Messages.Cleared",
        "Command.Usage",
        "Command.Description",
        "Command.AllSources",
        "Command.ListHeader",
        "Command.ListNone",
        "Command.ListEntryMod",
        "Command.ListMore",
        "Command.LookupNotFound",
        "Command.LookupAmbiguous",
        "Command.Errors.ClearArgs",
        "Command.Errors.PhaseUsage",
        "Command.Errors.PhaseRange",
        "Command.Errors.BothPercentAndPhase",
        "Command.Errors.PercentRange",
        "Command.Errors.BossMissing",
        "Configs.BossPracticeConfig.DisplayName",
        "Configs.BossPracticeConfig.AutoRespawn.Label",
        "Configs.BossPracticeConfig.AutoRespawn.Tooltip",
        "Configs.BossPracticeConfig.RespawnDelaySeconds.Label",
        "Configs.BossPracticeConfig.RespawnDelaySeconds.Tooltip",
        "Configs.BossPracticeConfig.ClearOtherEnemies.Label",
        "Configs.BossPracticeConfig.ClearOtherEnemies.Tooltip",
    };

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("BOSS_PRACTICE_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int passed = 0;
        int failed = 0;

        void Check(string name, bool ok, string detail = "")
        {
            if (ok)
                passed++;
            else
                failed++;
            Mod.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}{(ok || detail.Length == 0 ? "" : ": " + detail)}");
        }

        BossCatalogSystem system = BossCatalogSystem.Instance;
        Check("mod system loaded", system != null);
        if (system == null)
        {
            Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
            return;
        }

        system.EnsureBuilt();
        Check("boss catalog built", system.Built && system.Entries.Count > 0);
        Check("vanilla boss is listed", system.TryGetEntry(NPCID.EyeofCthulhu, out BossEntry eye) && eye.IsVanilla);
        Check("non-boss is excluded", !system.TryGetEntry(NPCID.Guide, out _));

        bool allBosses = true;
        foreach (BossEntry entry in system.Entries)
        {
            if (!ContentSamples.NpcsByNetId.TryGetValue(entry.Type, out NPC? sample) || sample == null)
            {
                allBosses = false;
                break;
            }
            if (!sample.boss && !NPCID.Sets.ShouldBeCountedAsBoss[entry.Type])
            {
                allBosses = false;
                break;
            }
        }
        Check("every catalog entry is a boss", allBosses);

        foreach (string key in LocalisationKeys)
            Check("text " + key, IsLocalised("Mods.BossPracticeModded." + key));

        BossPracticeConfig? config = BossPracticeConfig.Instance;
        Check("config defaults are valid",
            config != null && !config.AutoRespawn && config.RespawnDelaySeconds == 2 && !config.ClearOtherEnemies);
        if (config == null)
        {
            Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
            return;
        }

        Player testPlayer = Main.player[0];
        bool wasActive = testPlayer.active;
        testPlayer.active = true;
        testPlayer.dead = false;
        testPlayer.whoAmI = 0;
        testPlayer.width = 20;
        testPlayer.height = 42;
        testPlayer.position = new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f);

        PracticeService.Spawn(testPlayer, eye, 50, true);
        bool spawned = system.TryGetActive(out NPC boss, out BossEntry activeEntry)
            && boss.type == NPCID.EyeofCthulhu
            && activeEntry.Type == NPCID.EyeofCthulhu
            && boss.life == BossCatalog.CalcStartLife(boss.lifeMax, 50, true);
        Check("spawns the selected boss under the phase threshold", spawned);
        Check("spawned boss targets the player who spawned it", spawned && boss.target == testPlayer.whoAmI);
        PracticeGlobalNpc globalNpc = ModContent.GetInstance<PracticeGlobalNpc>();
        Check("practice boss skips loot, OnKill and boss flags", spawned && globalNpc != null && !globalNpc.PreKill(boss));

        PracticeService.JumpToPhase(25, true);
        bool jumped = system.TryGetActive(out NPC afterJump, out _)
            && afterJump.life == BossCatalog.CalcStartLife(afterJump.lifeMax, 25, true);
        Check("jump moves the active boss under the phase threshold", jumped);

        bool slimeListed = system.TryGetEntry(NPCID.KingSlime, out BossEntry slime);
        if (slimeListed)
            PracticeService.Spawn(testPlayer, slime, 10, false);
        int eyeCount = 0;
        int slimeCount = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC candidate = Main.npc[i];
            if (!candidate.active)
                continue;
            if (candidate.type == NPCID.EyeofCthulhu)
                eyeCount++;
            if (candidate.type == NPCID.KingSlime)
                slimeCount++;
        }
        Check("spawning another boss replaces the active practice boss",
            slimeListed && eyeCount == 0 && slimeCount == 1
            && system.TryGetActive(out NPC replacement, out BossEntry replacementEntry)
            && replacement.type == NPCID.KingSlime
            && replacementEntry.Type == NPCID.KingSlime
            && replacement.life == BossCatalog.CalcStartLife(replacement.lifeMax, 10, false));

        PracticeService.Clear();
        bool cleared = !system.TryGetActive(out _, out _);
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            if (Main.npc[i].active && Main.npc[i].type == NPCID.KingSlime)
                cleared = false;
        }
        Check("clear despawns the practice boss", cleared);
        Check("a non-practice boss keeps normal death behaviour",
            !spawned || globalNpc == null || globalNpc.PreKill(boss));

        PracticeService.Spawn(testPlayer, eye, 500, false);
        Check("out-of-range health clamps to full and is remembered",
            system.TryGetActive(out NPC clampedBoss, out _)
            && clampedBoss.life == clampedBoss.lifeMax
            && system.Session.Last != null
            && system.Session.Last.Percent == BossCatalog.MaxPercent);

        config.AutoRespawn = true;
        config.RespawnDelaySeconds = 0;
        config.ClearOtherEnemies = false;
        PracticeService.Spawn(testPlayer, eye, 25, true);
        if (system.TryGetActive(out NPC firstBoss, out _))
            firstBoss.active = false;
        system.PostUpdateEverything();
        Check("auto respawn restarts the same boss after it dies",
            system.TryGetActive(out NPC respawnedBoss, out BossEntry respawnedEntry)
            && respawnedBoss.type == eye.Type
            && respawnedEntry.Type == eye.Type
            && respawnedBoss.life == BossCatalog.CalcStartLife(respawnedBoss.lifeMax, 25, true)
            && respawnedBoss.target == testPlayer.whoAmI);

        config.RespawnDelaySeconds = 1;
        PracticeService.Spawn(testPlayer, slime, 40, false);
        if (system.TryGetActive(out NPC delayedBoss, out _))
            delayedBoss.active = false;
        system.PostUpdateEverything();
        bool waitingAfterDeath = system.Session.Waiting && !system.TryGetActive(out _, out _);
        testPlayer.dead = true;
        for (int i = 0; i < 120; i++)
            system.PostUpdateEverything();
        bool pausedWhileDead = system.Session.Waiting && !system.TryGetActive(out _, out _);
        testPlayer.dead = false;
        for (int i = 0; i < 60; i++)
            system.PostUpdateEverything();
        Check("auto respawn waits out its delay and pauses while the player is dead",
            waitingAfterDeath && pausedWhileDead
            && system.TryGetActive(out NPC resumedBoss, out BossEntry resumedEntry)
            && resumedEntry.Type == slime.Type
            && resumedBoss.life == BossCatalog.CalcStartLife(resumedBoss.lifeMax, 40, false));

        config.RespawnDelaySeconds = 0;
        PracticeService.Spawn(testPlayer, eye, 60, false);
        testPlayer.dead = true;
        system.PostUpdateEverything();
        bool clearedOnDeath = !system.TryGetActive(out _, out _) && system.Session.Waiting;
        testPlayer.dead = false;
        system.PostUpdateEverything();
        Check("dying clears the boss and restarts it after you respawn",
            clearedOnDeath
            && system.TryGetActive(out NPC afterDeath, out _)
            && afterDeath.type == eye.Type
            && afterDeath.life == BossCatalog.CalcStartLife(afterDeath.lifeMax, 60, false));

        config.RespawnDelaySeconds = 5;
        PracticeService.Spawn(testPlayer, eye, 30, false);
        if (system.TryGetActive(out NPC pendingGone, out _))
            pendingGone.active = false;
        system.PostUpdateEverything();
        bool scheduled = system.Session.Waiting;
        PracticeService.Clear();
        for (int i = 0; i < 400; i++)
            system.PostUpdateEverything();
        Check("despawning cancels a pending respawn",
            scheduled && !system.Session.Waiting && !system.TryGetActive(out _, out _));

        config.RespawnDelaySeconds = 0;
        PracticeService.Spawn(testPlayer, eye, 50, true);
        PracticeService.JumpToPhase(10, true);
        bool jumpedPreset = system.Session.Last != null
            && system.Session.Last.Percent == 10
            && system.Session.Last.PhaseMode;
        if (system.TryGetActive(out NPC jumpedGone, out _))
            jumpedGone.active = false;
        system.PostUpdateEverything();
        Check("phase jumps update the preset used by auto respawn",
            jumpedPreset
            && system.TryGetActive(out NPC jumpedRespawn, out _)
            && jumpedRespawn.life == BossCatalog.CalcStartLife(jumpedRespawn.lifeMax, 10, true));

        config.AutoRespawn = false;
        config.ClearOtherEnemies = true;
        PracticeService.Clear();
        int px = (int)testPlayer.Center.X;
        int py = (int)testPlayer.Center.Y - 100;
        int slimeIndex = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), px, py, NPCID.GreenSlime);
        int slimeType = Main.npc[slimeIndex].type;
        int bunnyIndex = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), px + 32, py, NPCID.Bunny);
        int guideIndex = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), px - 32, py, NPCID.Guide);
        int dummyIndex = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), px + 64, py, NPCID.TargetDummy);
        bool helpersSpawned = Main.npc[slimeIndex].active
            && Main.npc[bunnyIndex].active
            && Main.npc[guideIndex].active
            && Main.npc[dummyIndex].active;
        PracticeService.Spawn(testPlayer, eye, 100, false);
        Check("clearing other enemies removes hostile NPCs",
            helpersSpawned && (!Main.npc[slimeIndex].active || Main.npc[slimeIndex].type != slimeType));
        Check("clearing other enemies keeps critters, town NPCs and target dummies",
            helpersSpawned
            && Main.npc[bunnyIndex].active
            && Main.npc[guideIndex].active
            && Main.npc[dummyIndex].active);
        int slimeAgain = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), px, py, NPCID.GreenSlime);
        PracticeService.Clear();
        Check("despawning with clear other enemies removes remaining hostiles",
            !Main.npc[slimeAgain].active
            && Main.npc[bunnyIndex].active
            && Main.npc[guideIndex].active
            && Main.npc[dummyIndex].active);
        Main.npc[bunnyIndex].active = false;
        Main.npc[guideIndex].active = false;
        Main.npc[dummyIndex].active = false;

        config.ClearOtherEnemies = true;
        config.AutoRespawn = false;
        bool everyBossSpawned = true;
        string spawnFailure = "";
        foreach (BossEntry entry in system.Entries)
        {
            string reply = PracticeService.Spawn(testPlayer, entry, 100, false);
            if (!system.TryGetActive(out NPC spawnedEntryNpc, out BossEntry spawnedEntry)
                || spawnedEntryNpc.type != entry.Type
                || spawnedEntry.Type != entry.Type)
            {
                everyBossSpawned = false;
                spawnFailure = entry.Name + ": " + reply;
                break;
            }
        }
        PracticeService.Clear();
        config.ClearOtherEnemies = false;
        Check("every catalog boss spawns and becomes the active practice boss", everyBossSpawned, spawnFailure);

        system.Session.Reset();
        system.Session.Remember(new PracticeSpawnSpec(NPCID.KingSlime, 45, true));
        system.Session.RequestRespawn(0);
        system.ActiveWhoAmI = 7;
        system.ActiveType = NPCID.EyeofCthulhu;
        using (MemoryStream stream = new())
        {
            using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
            {
                system.NetSend(writer);
                writer.Flush();
            }
            stream.Position = 0;
            using BinaryReader reader = new(stream);
            system.NetReceive(reader);
        }
        Check("active boss, waiting state and respawn preset sync over the network",
            system.ClientActiveWhoAmI == 7
            && system.ClientActiveType == NPCID.EyeofCthulhu
            && system.ClientWaiting
            && system.ClientLastType == NPCID.KingSlime
            && system.ClientLastPercent == 45
            && system.ClientLastPhaseMode);
        system.ActiveWhoAmI = -1;
        system.ActiveType = -1;
        system.TargetWhoAmI = -1;
        system.Session.Reset();

        config.AutoRespawn = true;
        config.RespawnDelaySeconds = 5;
        PracticeService.Spawn(testPlayer, eye, 20, true);
        if (system.TryGetActive(out NPC unloadGone, out _))
            unloadGone.active = false;
        system.PostUpdateEverything();
        bool waitingBeforeUnload = system.Session.Waiting;
        system.OnWorldUnload();
        bool unloaded = waitingBeforeUnload
            && system.ActiveWhoAmI == -1
            && system.ActiveType == -1
            && system.TargetWhoAmI == -1
            && system.Session.Last == null
            && !system.Session.Waiting
            && system.ClientActiveWhoAmI == -1
            && system.ClientActiveType == -1
            && !system.ClientWaiting;
        for (int i = 0; i < 400; i++)
            system.PostUpdateEverything();
        Check("world unload clears the active boss and cancels pending respawns",
            unloaded && !system.TryGetActive(out _, out _));

        config.AutoRespawn = false;
        config.RespawnDelaySeconds = 2;
        config.ClearOtherEnemies = false;
        testPlayer.dead = false;
        testPlayer.active = wasActive;

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
