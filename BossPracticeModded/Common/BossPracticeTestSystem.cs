using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;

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
        "UI.NoPhasesInfo",
        "UI.NoPhasesJump",
        "UI.ActiveTimer",
        "UI.ActiveTimerOver",
        "UI.NoBest",
        "UI.RecordsTitle",
        "UI.ResetRecord",
        "UI.RecordsNone",
        "UI.RecordsSummary",
        "UI.RecordsBestEntry",
        "UI.RecordsBest",
        "UI.RecordsNoBest",
        "Items.PracticeBeacon.DisplayName",
        "Items.PracticeBeacon.Tooltip",
        "Tiles.PracticeBeaconTile.MapEntry",
        "Messages.ArenaBuilt",
        "Messages.ArenaPartial",
        "Messages.ArenaRefused",
        "Messages.BeaconSetRequested",
        "Bosses.TheTwins",
        "Bosses.MoonLord",
        "Attempts.StartCustom",
        "Attempts.Died",
        "Attempts.Cleared",
        "Attempts.ClearedNewBest",
        "Attempts.ClearedFirst",
        "Attempts.ClearedCustom",
        "Messages.NeedsUnderworld",
        "Messages.NoPhases",
        "Command.RecordLine",
        "Command.RecordBest",
        "Command.RecordsNone",
        "Command.RecordNone",
        "Command.RecordsReset",
        "Command.RecordReset",
        "Configs.BossPracticeClientConfig.DisplayName",
        "Configs.BossPracticeClientConfig.ChatLines.Label",
        "Configs.BossPracticeClientConfig.ChatLines.Tooltip",
        "Configs.BossPracticeConfig.DisplayName",
        "Configs.BossPracticeConfig.AutoRespawn.Label",
        "Configs.BossPracticeConfig.AutoRespawn.Tooltip",
        "Configs.BossPracticeConfig.RespawnDelaySeconds.Label",
        "Configs.BossPracticeConfig.RespawnDelaySeconds.Tooltip",
        "Configs.BossPracticeConfig.ClearOtherEnemies.Label",
        "Configs.BossPracticeConfig.ClearOtherEnemies.Tooltip",
    };

    private int passed;
    private int failed;

    private void Check(string name, bool ok, string detail = "")
    {
        if (ok)
            passed++;
        else
            failed++;
        Mod.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}{(ok || detail.Length == 0 ? "" : ": " + detail)}");
    }

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("BOSS_PRACTICE_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        passed = 0;
        failed = 0;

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
            if (!sample.boss && !NPCID.Sets.ShouldBeCountedAsBoss[entry.Type] && !EncounterRules.ExtraBosses.Contains(entry.Type))
            {
                allBosses = false;
                break;
            }
        }
        Check("every catalog entry is a boss or a listed event boss", allBosses);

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

        // A fresh player so it carries this mod's ModPlayer, which idle server slots do not.
        Player originalPlayer = Main.player[0];
        Player testPlayer = new();
        Main.player[0] = testPlayer;
        bool wasActive = false;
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
        Check("a practice boss kill adds no Bestiary kill", spawned && !AddsBestiaryKill(boss));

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
        int plainIndex = NPC.NewNPC(new EntitySource_Misc("BossPracticeTest"), (int)testPlayer.Center.X, (int)testPlayer.Center.Y - 100, NPCID.GreenSlime);
        Check("a non-practice NPC kill adds a Bestiary kill", AddsBestiaryKill(Main.npc[plainIndex]));
        Main.npc[plainIndex].active = false;
        // Later checks count items on the ground.
        foreach (Item drop in Main.item)
            drop.TurnToAir();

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
        Vector2 surface = testPlayer.position;
        bool everyBossSpawned = true;
        string spawnFailure = "";
        foreach (BossEntry entry in system.Entries)
        {
            testPlayer.position = entry.Rule.Requirement == SpawnRequirement.Underworld ? UnderworldPosition() : surface;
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
        testPlayer.position = surface;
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

        RunEncounterChecks(system, config, testPlayer, surface);
        RunRecordChecks(system, config, testPlayer, eye);
        RunArenaChecks();
        RunMenuChecks(testPlayer);

        config.AutoRespawn = false;
        config.RespawnDelaySeconds = 2;
        config.ClearOtherEnemies = false;
        testPlayer.dead = false;
        testPlayer.active = wasActive;
        Main.player[0] = originalPlayer;

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    private static Vector2 UnderworldPosition() => new(Main.spawnTileX * 16f, (Main.UnderworldLayer + 10) * 16f);

    private static int ActiveCount(params int[] types)
    {
        int count = 0;
        foreach (NPC npc in Main.npc)
        {
            if (npc.active && Array.IndexOf(types, npc.type) >= 0)
                count++;
        }
        return count;
    }

    private static int UntaggedCount(params int[] types)
    {
        int count = 0;
        foreach (NPC npc in Main.npc)
        {
            if (npc.active && Array.IndexOf(types, npc.type) >= 0 && !npc.GetGlobalNPC<PracticeGlobalNpc>().Practice)
                count++;
        }
        return count;
    }

    /// <summary>Idle server worlds do not tick, so run the AI by hand for the few ticks it takes bosses to spawn their parts.</summary>
    private static void TickNpcs(int ticks)
    {
        for (int t = 0; t < ticks; t++)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active)
                    Main.npc[i].UpdateNPC(i);
            }
        }
    }

    private static bool AddsBestiaryKill(NPC npc)
    {
        int before = Main.BestiaryTracker.Kills.GetKillCount(npc);
        npc.playerInteraction[0] = true;
        npc.NPCLoot();
        return Main.BestiaryTracker.Kills.GetKillCount(npc) > before;
    }

    private static void Kill(NPC npc)
    {
        npc.life = 0;
        npc.checkDead();
    }

    private void RunEncounterChecks(BossCatalogSystem system, BossPracticeConfig config, Player player, Vector2 surface)
    {
        config.AutoRespawn = false;
        config.ClearOtherEnemies = false;
        bool wasDay = Main.dayTime;
        Main.dayTime = false;
        Main.time = 1000;

        // The Twins are one encounter that brings both eyes.
        Check("the catalog lists Spazmatism and the Moon Lord parts inside their encounters, not as bosses",
            !system.TryGetEntry(NPCID.Spazmatism, out _) && !system.TryGetEntry(NPCID.MoonLordHead, out _)
            && !system.TryGetEntry(NPCID.MoonLordHand, out _));
        bool twinsListed = system.TryGetEntry(NPCID.Retinazer, out BossEntry twins);
        Check("The Twins are one entry with the name players know", twinsListed && twins.Name == Language.GetTextValue("Mods.BossPracticeModded.Bosses.TheTwins"));
        if (twinsListed)
        {
            int phaseTwo = BossCatalog.PhasePresets[1].Percent;
            PracticeService.Spawn(player, twins, phaseTwo, true);
            NPC? retinazer = null;
            NPC? spazmatism = null;
            foreach (NPC npc in Main.npc)
            {
                if (npc.active && npc.type == NPCID.Retinazer)
                    retinazer = npc;
                if (npc.active && npc.type == NPCID.Spazmatism)
                    spazmatism = npc;
            }
            Check("spawning The Twins brings both eyes, tagged as practice",
                retinazer != null && spazmatism != null
                && retinazer.GetGlobalNPC<PracticeGlobalNpc>().Practice && spazmatism.GetGlobalNPC<PracticeGlobalNpc>().Practice);
            Check("both Twins start at the chosen phase health",
                retinazer != null && spazmatism != null
                && retinazer.life == BossCatalog.CalcStartLife(retinazer.lifeMax, phaseTwo, true)
                && spazmatism.life == BossCatalog.CalcStartLife(spazmatism.lifeMax, phaseTwo, true));
            PracticeService.JumpToPhase(25, true);
            Check("a phase jump moves both Twins",
                retinazer != null && spazmatism != null
                && retinazer.life == BossCatalog.CalcStartLife(retinazer.lifeMax, 25, true)
                && spazmatism.life == BossCatalog.CalcStartLife(spazmatism.lifeMax, 25, true));
            if (retinazer != null && spazmatism != null)
            {
                Kill(retinazer);
                system.PostUpdateEverything();
                bool stillRunning = system.ActiveWhoAmI >= 0 && system.Attempt.Running && spazmatism.active;
                Kill(spazmatism);
                system.PostUpdateEverything();
                BossRecord? twinsRecord = player.GetModPlayer<BossPracticePlayer>().Records.Get(twins.Key);
                Check("killing one Twin does not end the fight, killing both clears it",
                    stillRunning && system.ActiveWhoAmI < 0 && twinsRecord != null && twinsRecord.Clears >= 1);
                Check("a practice kill of the Twins drops nothing and sets no flags", !NPC.downedMechBoss2 && !NPC.downedMechBoss1 && ItemsOnGround() == 0);
            }
            PracticeService.Clear();
        }

        // A worm that splits rebuilds its NPCs in place, and they stay part of the practice fight.
        if (system.TryGetEntry(NPCID.EaterofWorldsHead, out BossEntry worm))
        {
            PracticeService.Spawn(player, worm, 100, false);
            TickNpcs(5);
            var segments = new System.Collections.Generic.List<NPC>();
            foreach (NPC npc in Main.npc)
            {
                if (npc.active && npc.type == NPCID.EaterofWorldsBody)
                    segments.Add(npc);
            }
            if (segments.Count > 2)
                Kill(segments[segments.Count / 2]);
            TickNpcs(5);
            int untagged = UntaggedCount(NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail);
            Check("a split worm stays tagged as practice", segments.Count > 2 && untagged == 0, "untagged=" + untagged);
            PracticeService.Clear();
        }

        // Some bosses spawn their adds through a projectile.
        if (system.TryGetEntry(NPCID.DukeFishron, out BossEntry duke))
        {
            PracticeService.Spawn(player, duke, 100, false);
            if (system.TryGetActive(out NPC fishron, out _))
            {
                int index = Projectile.NewProjectile(fishron.GetSource_FromAI(), fishron.Center, Vector2.Zero, ProjectileID.SharknadoBolt, 0, 0f);
                NPC.NewNPC(Main.projectile[index].GetSource_FromThis(), (int)fishron.Center.X, (int)fishron.Center.Y, NPCID.Sharkron);
                Main.projectile[index].active = false;
            }
            Check("an add spawned by a practice projectile is tagged", ActiveCount(NPCID.Sharkron) == 1 && UntaggedCount(NPCID.Sharkron) == 0);
            PracticeService.Clear();
        }

        // Every other multi-part fight: all parts are tagged, none escape the despawn.
        CheckEncounter(system, player, NPCID.EaterofWorldsHead, "Eater of Worlds", NPCID.EaterofWorldsHead, NPCID.EaterofWorldsBody, NPCID.EaterofWorldsTail);
        CheckEncounter(system, player, NPCID.TheDestroyer, "The Destroyer", NPCID.TheDestroyer, NPCID.TheDestroyerBody, NPCID.TheDestroyerTail, NPCID.Probe);
        CheckEncounter(system, player, NPCID.SkeletronHead, "Skeletron", NPCID.SkeletronHead, NPCID.SkeletronHand);
        CheckEncounter(system, player, NPCID.SkeletronPrime, "Skeletron Prime", NPCID.SkeletronPrime, NPCID.PrimeCannon, NPCID.PrimeLaser, NPCID.PrimeSaw, NPCID.PrimeVice);
        CheckEncounter(system, player, NPCID.Golem, "Golem", NPCID.Golem, NPCID.GolemHead, NPCID.GolemFistLeft, NPCID.GolemFistRight, NPCID.GolemHeadFree);
        CheckEncounter(system, player, NPCID.MoonLordCore, "Moon Lord", NPCID.MoonLordCore, NPCID.MoonLordHead, NPCID.MoonLordHand, NPCID.MoonLordLeechBlob);
        CheckEncounter(system, player, NPCID.BrainofCthulhu, "Brain of Cthulhu", NPCID.BrainofCthulhu, NPCID.Creeper);
        CheckEncounter(system, player, NPCID.CultistBoss, "Lunatic Cultist", NPCID.CultistBoss, NPCID.CultistBossClone);
        CheckEncounter(system, player, NPCID.MartianSaucerCore, "Martian Saucer", NPCID.MartianSaucerCore, NPCID.MartianSaucerCannon, NPCID.MartianSaucerTurret, NPCID.MartianSaucer);
        foreach (int type in EncounterRules.ExtraBosses)
            Check("event boss " + type + " is in the catalog", system.TryGetEntry(type, out _));
        CheckEncounter(system, player, NPCID.Pumpking, "Pumpkin Moon boss", NPCID.Pumpking, NPCID.PumpkingBlade);
        CheckEncounter(system, player, NPCID.IceQueen, "Frost Moon boss", NPCID.IceQueen);
        CheckEncounter(system, player, NPCID.LunarTowerSolar, "Solar Pillar", NPCID.LunarTowerSolar);

        // The Wall of Flesh only spawns in the Underworld; elsewhere the player is told why.
        bool wofListed = system.TryGetEntry(NPCID.WallofFlesh, out BossEntry wall);
        if (wofListed)
        {
            player.position = surface;
            string refusal = PracticeService.Spawn(player, wall, 100, false);
            Check("Wall of Flesh refuses to spawn on the surface with a clear message",
                ActiveCount(NPCID.WallofFlesh) == 0 && !system.TryGetActive(out _, out _)
                && refusal == Language.GetTextValue("Mods.BossPracticeModded.Messages.NeedsUnderworld", wall.Name));
            player.position = UnderworldPosition();
            PracticeService.Spawn(player, wall, 100, false);
            TickNpcs(3);
            Check("Wall of Flesh spawns in the Underworld and every part is tagged",
                ActiveCount(NPCID.WallofFlesh) == 1 && UntaggedCount(NPCID.WallofFlesh, NPCID.WallofFleshEye, NPCID.TheHungry, NPCID.TheHungryII, NPCID.LeechHead, NPCID.LeechBody, NPCID.LeechTail) == 0);
            PracticeService.Clear();
            Check("clearing the Wall of Flesh removes it and frees its index", ActiveCount(NPCID.WallofFlesh, NPCID.WallofFleshEye, NPCID.TheHungry, NPCID.TheHungryII) == 0 && Main.wofNPCIndex < 0);
            player.position = surface;
        }

        // Worms have one shared pool, so phases make no sense there.
        bool eowListed = system.TryGetEntry(NPCID.EaterofWorldsHead, out BossEntry eow);
        if (eowListed)
        {
            string refusal = PracticeService.Spawn(player, eow, 50, true);
            Check("Eater of Worlds refuses a phase start with a clear message",
                !system.TryGetActive(out _, out _) && refusal == Language.GetTextValue("Mods.BossPracticeModded.Messages.NoPhases", eow.Name));
        }

        Main.dayTime = wasDay;
        PracticeService.Clear();
    }

    private static int ItemsOnGround()
    {
        int count = 0;
        foreach (Item item in Main.item)
        {
            if (item.active)
                count++;
        }
        return count;
    }

    private void CheckEncounter(BossCatalogSystem system, Player player, int entryType, string name, params int[] family)
    {
        if (!system.TryGetEntry(entryType, out BossEntry entry))
        {
            Check(name + " is in the catalog", false);
            return;
        }
        string reply = PracticeService.Spawn(player, entry, 100, false);
        TickNpcs(5);
        Check(name + " spawns", ActiveCount(entryType) >= 1, reply);
        Check(name + ": every part it spawns is tagged as practice", UntaggedCount(family) == 0, "untagged=" + UntaggedCount(family));
        PracticeService.Clear();
        Check(name + ": despawn removes every part", ActiveCount(family) == 0, "left=" + ActiveCount(family));
    }

    private void RunRecordChecks(BossCatalogSystem system, BossPracticeConfig config, Player player, BossEntry eye)
    {
        config.AutoRespawn = false;
        config.ClearOtherEnemies = false;
        BossPracticePlayer practicePlayer = player.GetModPlayer<BossPracticePlayer>();
        practicePlayer.Records.ResetAll();

        // Kill timing: spawn at Phase 2, run 90 ticks, kill.
        int phaseTwo = BossCatalog.PhasePresets[1].Percent;
        PracticeService.Spawn(player, eye, phaseTwo, true);
        for (int i = 0; i < 90; i++)
            system.PostUpdateEverything();
        bool running = system.Attempt.Running && system.Attempt.Ticks == 90 && system.Attempt.StartKey == 2;
        if (system.TryGetActive(out NPC boss, out _))
            Kill(boss);
        system.PostUpdateEverything();
        BossRecord? record = practicePlayer.Records.Get(eye.Key);
        Check("a practice kill records its time, start phase and result",
            running && record != null && record.Attempts == 1 && record.Clears == 1
            && record.LastResult == AttemptResult.Cleared && record.LastTicks >= 90 && record.LastTicks <= 92
            && PracticeRecords.BestFor(record, 2) == record.LastTicks && !system.Attempt.Running);
        Check("a practice kill sets no boss flags", !NPC.downedBoss1);

        // A death ends the attempt without a best time.
        PracticeService.Spawn(player, eye, 100, false);
        for (int i = 0; i < 30; i++)
            system.PostUpdateEverything();
        player.dead = true;
        system.PostUpdateEverything();
        player.dead = false;
        record = practicePlayer.Records.Get(eye.Key);
        Check("dying ends the attempt and counts a death",
            record != null && record.Attempts == 2 && record.Deaths == 1 && record.LastResult == AttemptResult.Died
            && PracticeRecords.BestFor(record, 1) == 0 && !system.Attempt.Running);

        // Despawning mid-fight counts as an attempt left, with no chat line.
        PracticeService.Clear();
        PracticeService.Spawn(player, eye, 100, false);
        PracticeService.Clear();
        record = practicePlayer.Records.Get(eye.Key);
        Check("despawning a fight counts it as left", record != null && record.Attempts == 3 && record.LastResult == AttemptResult.Left);

        // Records survive a save and reload of the character.
        var saved = new Terraria.ModLoader.IO.TagCompound();
        practicePlayer.SaveData(saved);
        using var stream = new MemoryStream();
        Terraria.ModLoader.IO.TagIO.ToStream(saved, stream);
        stream.Position = 0;
        Terraria.ModLoader.IO.TagCompound loaded = Terraria.ModLoader.IO.TagIO.FromStream(stream);
        int bestBefore = PracticeRecords.BestFor(record!, 2);
        practicePlayer.Records.ResetAll();
        practicePlayer.LoadData(loaded);
        BossRecord? reloaded = practicePlayer.Records.Get(eye.Key);
        Check("records save and load with the character",
            reloaded != null && reloaded.Attempts == 3 && reloaded.Clears == 1 && reloaded.Deaths == 1 && PracticeRecords.BestFor(reloaded, 2) == bestBefore && bestBefore > 0);
        practicePlayer.LoadData(new Terraria.ModLoader.IO.TagCompound());
        Check("a character saved without the mod loads cleanly", practicePlayer.Records.Get(eye.Key) == null);

        // Chat lines.
        var report = new AttemptReport(eye.Key, 2, 5400, AttemptResult.Cleared);
        string line = AttemptText.Line(eye.Name, report, new RecordUpdate(true, 4200, 5400));
        Check("the clear line names the boss, phase, time and previous best",
            line.Contains(eye.Name) && line.Contains("Phase 2") && line.Contains("1:30.0") && line.Contains("1:10.0"), line);

        // State sync carries the attempt clock.
        system.Attempt.Start(eye.Key, 3);
        for (int i = 0; i < 120; i++)
            system.Attempt.Tick();
        system.ActiveWhoAmI = 3;
        using (MemoryStream sync = new())
        {
            using (BinaryWriter writer = new(sync, Encoding.UTF8, leaveOpen: true))
            {
                system.NetSend(writer);
                writer.Flush();
            }
            sync.Position = 0;
            using BinaryReader reader = new(sync);
            system.NetReceive(reader);
        }
        Check("the attempt clock syncs to clients",
            system.ClientAttemptRunning && system.ClientAttemptTicks == 120 && system.ClientAttemptStartKey == 3);
        system.Attempt.Reset();
        system.ActiveWhoAmI = -1;
        practicePlayer.Records.ResetAll();
    }

    private void RunArenaChecks()
    {
        int beaconTile = ModContent.TileType<Content.Tiles.PracticeBeaconTile>();
        int beaconItem = ModContent.ItemType<Content.Items.PracticeBeacon>();

        // Work in empty sky so no world feature is in the way.
        int left = Main.maxTilesX / 2;
        int bottom = 200;
        for (int x = left - 40; x <= left + 40; x++)
        {
            for (int y = bottom - 40; y <= bottom + 4; y++)
                WorldGen.KillTile(x, y, noItem: true);
        }
        for (int x = left - 1; x <= left + 3; x++)
            WorldGen.PlaceTile(x, bottom + 1, TileID.Stone, mute: true, forced: true);
        WorldGen.PlaceObject(left, bottom, beaconTile, mute: true);
        Check("the beacon places as a 2 by 3 tile", Main.tile[left, bottom].HasTile && Main.tile[left, bottom].TileType == beaconTile
            && Main.tile[left + 1, bottom - 2].TileType == beaconTile);
        Check("the beacon item places the beacon tile", ContentSamples.ItemsByType[beaconItem].createTile == beaconTile);
        Check("the beacon is craftable", Main.recipe.Any(r => r.createItem.type == beaconItem));

        Check("the arena stands nowhere before it is built", PracticeArena.StandingCount(left, bottom) == 0);
        int total = ArenaLayout.Cells().Count;
        string built = PracticeService.BuildArena(left, bottom);
        Check("building places every arena piece", PracticeArena.StandingCount(left, bottom) == total, "standing=" + PracticeArena.StandingCount(left, bottom) + " of " + total);
        Check("a full build says the arena stands", built == Language.GetTextValue("Mods.BossPracticeModded.Messages.ArenaBuilt"), built);

        // A tile already in the way is kept and reported; a repair restores a removed platform.
        int tierY = bottom + ArenaLayout.TierRow(2);
        WorldGen.KillTile(left + 5, tierY, noItem: true);
        WorldGen.PlaceTile(left + 5, tierY, TileID.Stone, mute: true, forced: true);
        string partial = PracticeService.BuildArena(left, bottom);
        Check("a blocked piece is kept and the message counts what stands",
            Main.tile[left + 5, tierY].TileType == TileID.Stone && PracticeArena.StandingCount(left, bottom) == total - 1
            && partial == Language.GetTextValue("Mods.BossPracticeModded.Messages.ArenaPartial", total - 1, total), partial);
        WorldGen.KillTile(left + 5, tierY, noItem: true);
        PracticeService.BuildArena(left, bottom);
        Check("building again repairs the arena", PracticeArena.StandingCount(left, bottom) == total);

        Player player = Main.player[0];
        BossPracticePlayer practice = player.GetModPlayer<BossPracticePlayer>();
        player.position = new Vector2((left + 60) * 16f, (bottom - 30) * 16f);
        practice.SetBeacon(left, bottom);
        practice.ReturnToBeacon();
        Check("respawning puts the player at the beacon",
            Math.Abs(player.Center.X - (left + 1) * 16f) < 16f && Math.Abs(player.Bottom.Y - (bottom + 1) * 16f) < 2f,
            "at " + player.Center + " bottom " + player.Bottom.Y);
        var beaconSave = new Terraria.ModLoader.IO.TagCompound();
        practice.SaveData(beaconSave);
        practice.BeaconX = -1;
        practice.LoadData(beaconSave);
        Check("the beacon respawn point saves with the character", practice.BeaconX == left && practice.BeaconBottom == bottom);

        // A request from a player far from the beacon is refused.
        Vector2 where = player.position;
        player.position = new Vector2((left + 200) * 16f, bottom * 16f);
        string refused = PracticeService.BuildArenaFor(player, left, bottom);
        player.position = where;
        Check("a build request from a distant player is refused", refused == Language.GetTextValue("Mods.BossPracticeModded.Messages.ArenaRefused"), refused);

        // Mining the beacon takes the arena down but not a tile of the player's own.
        WorldGen.PlaceTile(left + 20, bottom, TileID.Stone, mute: true, forced: true);
        WorldGen.KillTile(left, bottom - 2, noItem: true);
        Check("mining the beacon removes the arena", PracticeArena.StandingCount(left, bottom) == 0, "standing=" + PracticeArena.StandingCount(left, bottom));
        player.position = new Vector2((left + 60) * 16f, (bottom - 30) * 16f);
        practice.ReturnToBeacon();
        Check("a mined beacon no longer pulls the player back", player.position.X == (left + 60) * 16f && practice.BeaconX < 0);
        Check("mining the beacon leaves other tiles", Main.tile[left + 20, bottom].TileType == TileID.Stone && Main.tile[left, bottom + 1].HasTile);
        for (int x = left - 40; x <= left + 40; x++)
        {
            for (int y = bottom - 40; y <= bottom + 4; y++)
                WorldGen.KillTile(x, y, noItem: true);
        }
    }

    private void RunMenuChecks(Player player)
    {
        BossPracticeUiSystem uiSystem = BossPracticeUiSystem.Instance;
        FieldInfo uiField = typeof(BossPracticeUiSystem).GetField("ui", BindingFlags.Instance | BindingFlags.NonPublic)!;
        UserInterface? previousUi = uiField.GetValue(uiSystem) as UserInterface;
        UIState? previousState = previousUi?.CurrentState;
        bool wasDedServ = Main.dedServ;
        bool wasReleaseInventory = player.releaseInventory;
        UserInterface ui = previousUi ?? new UserInterface();
        uiField.SetValue(uiSystem, ui);
        try
        {
            Main.dedServ = false;
            ui.SetState(new UIState());
            player.releaseInventory = true;
            player.GetModPlayer<BossPracticePlayer>().ProcessTriggers(new TriggersSet { Inventory = true });
            Check("the inventory trigger closes the practice menu and suppresses the vanilla inventory toggle",
                !uiSystem.IsOpen && !player.releaseInventory);
        }
        finally
        {
            ui.SetState(previousState);
            if (previousUi == null)
                uiField.SetValue(uiSystem, null);
            Main.dedServ = wasDedServ;
            player.releaseInventory = wasReleaseInventory;
        }
    }

    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
