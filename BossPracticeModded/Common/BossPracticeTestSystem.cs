using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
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
    };

    public override void OnWorldLoad()
    {
        if (Environment.GetEnvironmentVariable("BOSS_PRACTICE_TEST") != "1")
            return;
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int passed = 0;
        int failed = 0;

        void Check(string name, bool ok)
        {
            if (ok)
                passed++;
            else
                failed++;
            Mod.Logger.Info($"{Prefix} {(ok ? "PASS" : "FAIL")} {name}");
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

        Player testPlayer = new()
        {
            active = true,
            dead = false,
            whoAmI = 0,
            width = 20,
            height = 42,
            position = new Vector2(Main.spawnTileX * 16f, Main.spawnTileY * 16f),
        };

        PracticeService.Spawn(testPlayer, eye, 50, true);
        bool spawned = system.TryGetActive(out NPC boss, out BossEntry activeEntry)
            && boss.type == NPCID.EyeofCthulhu
            && activeEntry.Type == NPCID.EyeofCthulhu
            && boss.life == BossCatalog.CalcStartLife(boss.lifeMax, 50, true);
        Check("spawns the selected boss under the phase threshold", spawned);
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
        Check("active boss state syncs over the network",
            system.ClientActiveWhoAmI == 7 && system.ClientActiveType == NPCID.EyeofCthulhu);
        system.ActiveWhoAmI = -1;
        system.ActiveType = -1;

        Mod.Logger.Info($"{Prefix} DONE pass={passed} fail={failed}");
    }

    private static bool IsLocalised(string key)
    {
        string text = Language.GetTextValue(key);
        return !string.IsNullOrWhiteSpace(text) && text != key;
    }
}
