using BossPracticeModded.Common;

int passed = 0;
int failures = 0;

void Check(string name, bool condition, string detail = "")
{
    if (condition)
    {
        Console.WriteLine($"ok   {name}");
        passed++;
        return;
    }
    Console.WriteLine($"FAIL {name}{(detail.Length > 0 ? ": " + detail : "")}");
    failures++;
}

void CheckEqual<T>(string name, T actual, T expected)
{
    Check(name, EqualityComparer<T>.Default.Equals(actual, expected), $"expected {expected}, got {actual}");
}

var entries = new List<BossEntry>
{
    new(4, "Eye of Cthulhu", "Terraria", "Terraria"),
    new(13, "Eater of Worlds", "Terraria", "Terraria"),
    new(50, "King Slime", "Terraria", "Terraria"),
    new(1000, "Clockwork Warden", "TestBosses", "Test Bosses"),
    new(1001, "Glass Serpent", "TestBosses", "Test Bosses"),
    new(2000, "Desert Wraith", "CalamityMod", "Calamity Mod"),
    new(2001, "Eye of the Storm", "CalamityMod", "Calamity Mod"),
};

// Sorting: vanilla first alphabetically, then modded by source display name then boss name.
List<BossEntry> sorted = BossCatalog.Sort(entries);
CheckEqual("sort vanilla first", sorted[0].Name, "Eater of Worlds");
CheckEqual("sort vanilla alphabetical", sorted[1].Name, "Eye of Cthulhu");
CheckEqual("sort vanilla last before mods", sorted[2].Name, "King Slime");
CheckEqual("sort mods by source display", sorted[3].SourceDisplay, "Calamity Mod");
CheckEqual("sort within source by boss name", sorted[3].Name, "Desert Wraith");
CheckEqual("sort second source first boss", sorted[5].Name, "Clockwork Warden");

// Filtering by source.
CheckEqual("all sources keeps every boss", BossCatalog.Filter(sorted, null, null).Count, 7);
CheckEqual("vanilla filter", BossCatalog.Filter(sorted, BossCatalog.VanillaSourceId, null).Count, 3);
CheckEqual("mod filter", BossCatalog.Filter(sorted, "TestBosses", null).Count, 2);
CheckEqual("missing source filter", BossCatalog.Filter(sorted, "NoSuchMod", null).Count, 0);

// Search is case-insensitive and matches boss names, mod names and multi-token queries.
CheckEqual("search name case-insensitive", BossCatalog.Filter(sorted, null, "eye OF cthulhu").Count, 1);
CheckEqual("search mod display name", BossCatalog.Filter(sorted, null, "calamity").Count, 2);
CheckEqual("search tokens across boss and mod", BossCatalog.Filter(sorted, null, "eye storm").Count, 1);
CheckEqual("search token matches display not internal id", BossCatalog.Filter(sorted, null, "test bosses warden").Count, 1);
CheckEqual("search combines source filter and query", BossCatalog.Filter(sorted, "TestBosses", "eye").Count, 0);
CheckEqual("empty query returns all", BossCatalog.Filter(sorted, null, "   ").Count, 7);
CheckEqual("unknown query returns none", BossCatalog.Filter(sorted, null, "zzz").Count, 0);

// Filter source cycle starts with All, then vanilla, then mods alphabetically.
List<string?> options = BossCatalog.SourceOptions(entries);
CheckEqual("filter option count", options.Count, 4);
CheckEqual("filter option 0 is all", options[0], null);
CheckEqual("filter option 1 is vanilla", options[1], BossCatalog.VanillaSourceId);
CheckEqual("filter option 2 is first mod", options[2], "CalamityMod");
CheckEqual("filter option 3 is second mod", options[3], "TestBosses");
List<string?> modOnly = BossCatalog.SourceOptions(entries.Where(e => !e.IsVanilla));
CheckEqual("no vanilla option without vanilla bosses", modOnly.Count, 3);
Check("no vanilla option without vanilla bosses", modOnly[0] == null && modOnly[1] == "CalamityMod");

// Phase presets.
CheckEqual("four phase presets", BossCatalog.PhasePresets.Count, 4);
CheckEqual("phase 1 is full health", BossCatalog.PhasePresets[0].Percent, 100);
CheckEqual("phase 2 threshold", BossCatalog.PhasePresets[1].Percent, 50);
CheckEqual("phase 3 threshold", BossCatalog.PhasePresets[2].Percent, 25);
CheckEqual("final phase threshold", BossCatalog.PhasePresets[3].Percent, 10);
CheckEqual("phase numbers are 1-based", BossCatalog.PhasePresets[3].Number, 4);

// Starting health math.
CheckEqual("full health stays full", BossCatalog.CalcStartLife(12000, 100, true), 12000);
CheckEqual("exact 50 percent", BossCatalog.CalcStartLife(12000, 50, false), 6000);
CheckEqual("phase 2 starts under threshold", BossCatalog.CalcStartLife(12000, 50, true), 5999);
CheckEqual("exact 10 percent", BossCatalog.CalcStartLife(12000, 10, false), 1200);
CheckEqual("final phase starts under 10 percent", BossCatalog.CalcStartLife(12000, 10, true), 1199);
CheckEqual("odd max rounds down", BossCatalog.CalcStartLife(101, 50, false), 50);
CheckEqual("odd max phase below half", BossCatalog.CalcStartLife(101, 50, true), 49);
CheckEqual("tiny max clamps to one", BossCatalog.CalcStartLife(1, 10, true), 1);
CheckEqual("low percent clamps to one", BossCatalog.CalcStartLife(50, 1, true), 1);
CheckEqual("zero percent clamps to 1 then one life", BossCatalog.CalcStartLife(1000, 0, false), 10);
CheckEqual("percent over 100 clamps to full", BossCatalog.CalcStartLife(1000, 150, true), 1000);
CheckEqual("percent of full health", BossCatalog.PercentOf(12000, 12000), 100);
CheckEqual("percent floors below threshold", BossCatalog.PercentOf(5999, 12000), 49);
CheckEqual("percent of zero life", BossCatalog.PercentOf(0, 12000), 0);
CheckEqual("percent of zero max", BossCatalog.PercentOf(50, 0), 0);

// Boss lookup.
BossLookupResult exact = BossCatalog.FindBoss(sorted, "eye of cthulhu");
Check("exact lookup ignores case", exact.Found && exact.Entry!.Name == "Eye of Cthulhu");
CheckEqual("exact lookup keeps vanilla source", exact.Entry!.SourceId, "Terraria");
BossLookupResult prefix = BossCatalog.FindBoss(sorted, "Clock");
Check("unique prefix finds modded boss", prefix.Found && prefix.Entry!.Name == "Clockwork Warden");
BossLookupResult combined = BossCatalog.FindBoss(sorted, "test serpent");
Check("tokens across boss and mod find modded boss", combined.Found && combined.Entry!.Name == "Glass Serpent");
BossLookupResult ambiguous = BossCatalog.FindBoss(sorted, "Eye");
CheckEqual("ambiguous prefix is flagged", ambiguous.Error, BossLookupError.Ambiguous);
Check("ambiguous prefix lists matches", ambiguous.Matches.Count == 2);
BossLookupResult missing = BossCatalog.FindBoss(sorted, "Moon Lord");
CheckEqual("missing boss is flagged", missing.Error, BossLookupError.NotFound);
CheckEqual("empty lookup query", BossCatalog.FindBoss(sorted, "  ").Error, BossLookupError.EmptyQuery);
var sameName = new List<BossEntry>
{
    new(1, "Twin Wyrm", "ModA", "Mod A"),
    new(2, "Twin Wyrm", "ModB", "Mod B"),
};
CheckEqual("same boss name in two mods is ambiguous", BossCatalog.FindBoss(sameName, "twin wyrm").Error, BossLookupError.Ambiguous);

// Command parsing.
PracticeRequest help = PracticeCommandParser.Parse(Array.Empty<string>());
CheckEqual("empty command is help", help.Kind, PracticeRequestKind.Help);
CheckEqual("help keyword is help", PracticeCommandParser.Parse(new[] { "help" }).Kind, PracticeRequestKind.Help);
PracticeRequest list = PracticeCommandParser.Parse(new[] { "list" });
Check("list has no source filter", list.Kind == PracticeRequestKind.List && list.SourceQuery == null);
PracticeRequest listMod = PracticeCommandParser.Parse(new[] { "list", "Test", "Bosses" });
Check("list keeps multi-word source", listMod.Kind == PracticeRequestKind.List && listMod.SourceQuery == "Test Bosses");
CheckEqual("clear command", PracticeCommandParser.Parse(new[] { "clear" }).Kind, PracticeRequestKind.Clear);
PracticeRequest badClear = PracticeCommandParser.Parse(new[] { "clear", "all" });
Check("clear rejects extra args", badClear.ErrorKey == "ClearArgs");
PracticeRequest jump = PracticeCommandParser.Parse(new[] { "phase", "2" });
Check("phase command jumps to phase 2", jump.Kind == PracticeRequestKind.JumpPhase && jump.PhaseNumber == 2 && jump.Percent == 50);
Check("phase command needs a number", PracticeCommandParser.Parse(new[] { "phase" }).ErrorKey == "PhaseUsage");
Check("phase command rejects text", PracticeCommandParser.Parse(new[] { "phase", "two" }).ErrorKey == "PhaseUsage");
Check("phase command rejects zero", PracticeCommandParser.Parse(new[] { "phase", "0" }).ErrorKey == "PhaseRange");
Check("phase command rejects five", PracticeCommandParser.Parse(new[] { "phase", "5" }).ErrorKey == "PhaseRange");

PracticeRequest spawn = PracticeCommandParser.Parse(new[] { "eye", "of", "cthulhu" });
Check("spawn keeps full boss name", spawn.Kind == PracticeRequestKind.Spawn && spawn.BossQuery == "eye of cthulhu" && spawn.Percent == null);
PracticeRequest percentWithSign = PracticeCommandParser.Parse(new[] { "eye", "of", "cthulhu", "50%" });
Check("spawn parses percent with sign", percentWithSign.BossQuery == "eye of cthulhu" && percentWithSign.Percent == 50 && percentWithSign.PhaseNumber == null);
PracticeRequest percentBare = PracticeCommandParser.Parse(new[] { "Clockwork", "Warden", "30" });
Check("spawn parses bare percent", percentBare.BossQuery == "Clockwork Warden" && percentBare.Percent == 30);
PracticeRequest phaseSpawn = PracticeCommandParser.Parse(new[] { "Eye", "of", "Cthulhu", "phase", "3" });
Check("spawn phase maps to preset percent", phaseSpawn.Kind == PracticeRequestKind.Spawn && phaseSpawn.BossQuery == "Eye of Cthulhu" && phaseSpawn.PhaseNumber == 3 && phaseSpawn.Percent == 25);
PracticeRequest moddedPhase = PracticeCommandParser.Parse(new[] { "Clockwork", "Warden", "phase", "2" });
Check("modded boss phase parses", moddedPhase.BossQuery == "Clockwork Warden" && moddedPhase.PhaseNumber == 2 && moddedPhase.Percent == 50);
Check("percent and phase together rejected", PracticeCommandParser.Parse(new[] { "Eye", "of", "Cthulhu", "50%", "phase", "2" }).ErrorKey == "BothPercentAndPhase");
Check("percent below one rejected", PracticeCommandParser.Parse(new[] { "Eye", "of", "Cthulhu", "0%" }).ErrorKey == "PercentRange");
Check("percent above 100 rejected", PracticeCommandParser.Parse(new[] { "Eye", "of", "Cthulhu", "101" }).ErrorKey == "PercentRange");
Check("spawn phase out of range rejected", PracticeCommandParser.Parse(new[] { "Eye", "of", "Cthulhu", "phase", "9" }).ErrorKey == "PhaseRange");
CheckEqual("a lone percent stays part of the boss query", PracticeCommandParser.Parse(new[] { "50%" }).BossQuery, "50%");
PracticeRequest emptyBoss = PracticeCommandParser.Parse(new[] { "", "  " });
Check("blank spawn args ask for a boss", emptyBoss.ErrorKey == "BossMissing");

// Health and config bounds.
CheckEqual("clamp low percent", BossCatalog.ClampPercent(-5), BossCatalog.MinPercent);
CheckEqual("clamp high percent", BossCatalog.ClampPercent(250), BossCatalog.MaxPercent);
CheckEqual("clamp keeps valid percent", BossCatalog.ClampPercent(37), 37);
CheckEqual("respawn ticks for two seconds", BossCatalog.RespawnTicks(2), 120);
CheckEqual("respawn ticks for zero seconds", BossCatalog.RespawnTicks(0), 0);
CheckEqual("respawn ticks clamp low", BossCatalog.RespawnTicks(-3), 0);
CheckEqual("respawn ticks clamp high", BossCatalog.RespawnTicks(99), BossCatalog.MaxRespawnDelaySeconds * 60);

// Arena cleanup rules keep passive NPCs and target dummies.
Check("active hostile enemy can be cleared", BossCatalog.IsArenaEnemy(active: true, friendly: false, townNpc: false, critter: false, townPet: false, targetDummy: false));
Check("inactive NPC is not cleared", !BossCatalog.IsArenaEnemy(active: false, friendly: false, townNpc: false, critter: false, townPet: false, targetDummy: false));
Check("friendly NPC is not cleared", !BossCatalog.IsArenaEnemy(active: true, friendly: true, townNpc: false, critter: false, townPet: false, targetDummy: false));
Check("town NPC is not cleared", !BossCatalog.IsArenaEnemy(active: true, friendly: false, townNpc: true, critter: false, townPet: false, targetDummy: false));
Check("critter is not cleared", !BossCatalog.IsArenaEnemy(active: true, friendly: false, townNpc: false, critter: true, townPet: false, targetDummy: false));
Check("town pet is not cleared", !BossCatalog.IsArenaEnemy(active: true, friendly: false, townNpc: false, critter: false, townPet: true, targetDummy: false));
Check("target dummy is not cleared", !BossCatalog.IsArenaEnemy(active: true, friendly: false, townNpc: false, critter: false, townPet: false, targetDummy: true));

// Practice session: remembers presets and drives the respawn countdown.
PracticeSession session = new();
Check("new session has no preset and cannot respawn", session.Last == null && !session.Waiting && !session.RequestRespawn(10));
PracticeSpawnSpec spec = new(1000, 150, true);
session.Remember(spec);
Check("remember clamps stored percent", session.Last != null && session.Last.Type == 1000 && session.Last.Percent == 100 && session.Last.PhaseMode);
Check("request respawn starts the countdown", session.RequestRespawn(2) && session.Waiting && session.TicksLeft == 2);
Check("respawn countdown pauses while the target is dead", !session.Advance(false) && session.Waiting && session.TicksLeft == 2);
Check("respawn countdown first tick is not due", !session.Advance(true) && session.Waiting && session.TicksLeft == 1);
Check("respawn countdown fires on its last tick", session.Advance(true) && !session.Waiting && session.TicksLeft == 0);
Check("respawn does not fire twice", !session.Advance(true));

session.Remember(new PracticeSpawnSpec(1001, 40, false));
session.UpdatePreset(10, true);
Check("update preset keeps boss type and changes phase",
    session.Last != null && session.Last.Type == 1001 && session.Last.Percent == 10 && session.Last.PhaseMode);

Check("zero delay respawns on the first live tick", session.RequestRespawn(0) && !session.Advance(false) && session.Advance(true));
session.RequestRespawn(5);
session.Remember(new PracticeSpawnSpec(1001, 25, false));
Check("a new spawn cancels a pending respawn", !session.Waiting && session.Last != null && session.Last.Percent == 25);

session.RequestRespawn(8);
session.CancelRespawn();
Check("cancel stops the countdown but keeps the preset", !session.Waiting && session.Last != null && session.Last.Type == 1001);
session.Reset();
Check("reset clears the preset and countdown", session.Last == null && !session.Waiting && session.TicksLeft == 0);

Console.WriteLine($"{passed} passed, {failures} failed");
return failures == 0 ? 0 : 1;
