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

// Encounters: one entry per fight, parts folded in.
Check("Spazmatism and Moon Lord parts are parts, not bosses", EncounterRules.IsPart(126) && EncounterRules.IsPart(396) && EncounterRules.IsPart(397) && EncounterRules.IsPart(14) && EncounterRules.IsPart(135));
Check("the Twins entry spawns both eyes", EncounterRules.Get(125).Companions.SequenceEqual(new[] { 126 }) && EncounterRules.Get(125).NameKey == "TheTwins");
Check("the Twins fight includes both eyes", EncounterRules.Get(125).Includes(125, 126) && EncounterRules.Get(125).Includes(125, 125) && !EncounterRules.Get(125).Includes(125, 4));
Check("the Moon Lord fight includes core, head and hands", EncounterRules.Get(398).Includes(398, 396) && EncounterRules.Get(398).Includes(398, 397) && EncounterRules.Get(398).NameKey == "MoonLord");
Check("worms keep the fight alive through every segment but have no phases", EncounterRules.Get(13).Includes(13, 14) && EncounterRules.Get(13).Includes(13, 15) && !EncounterRules.Get(13).Phases);
Check("The Destroyer fight includes its segments", EncounterRules.Get(134).Includes(134, 135) && EncounterRules.Get(134).Includes(134, 136) && EncounterRules.Get(134).Phases);
Check("a plain boss is its own encounter with phases", EncounterRules.Get(50).Phases && EncounterRules.Get(50).Includes(50, 50) && !EncounterRules.Get(50).Includes(50, 4));
Check("a modded boss uses the default rule", new BossEntry(2000, "Desert Wraith", "CalamityMod", "Calamity Mod").Rule.Phases);
CheckEqual("the Wall of Flesh needs the Underworld", EncounterRules.Get(113).Requirement, SpawnRequirement.Underworld);
Check("underworld sites need the player below the layer", !BossCatalog.SiteAllowed(SpawnRequirement.Underworld, 300, 1800) && BossCatalog.SiteAllowed(SpawnRequirement.Underworld, 1900, 1800) && BossCatalog.SiteAllowed(SpawnRequirement.None, 0, 1800));
CheckEqual("an entry key defaults to source and type", new BossEntry(4, "Eye of Cthulhu", "Terraria", "Terraria").Key, "Terraria/4");
CheckEqual("an entry key can be given", new BossEntry(4, "Eye of Cthulhu", "Terraria", "Terraria", "Terraria/EyeofCthulhu").Key, "Terraria/EyeofCthulhu");

CheckEqual("full health starts at phase 1", BossCatalog.PhaseNumber(100, false), 1);
CheckEqual("a phase preset in phase mode gives its number", BossCatalog.PhaseNumber(BossCatalog.PhasePresets[2].Percent, true), 3);
CheckEqual("a custom health start has no phase", BossCatalog.PhaseNumber(BossCatalog.PhasePresets[2].Percent, false), 0);
CheckEqual("an odd percent in phase mode has no phase", BossCatalog.PhaseNumber(37, true), 0);

// Records.
CheckEqual("ticks format as minutes, seconds and tenths", PracticeTime.Format(4994), "1:23.2");
CheckEqual("short times format with a leading zero second", PracticeTime.Format(65), "0:01.0");
CheckEqual("negative ticks format as zero", PracticeTime.Format(-5), "0:00.0");
var attempt = new PracticeAttempt();
Check("an idle stopwatch reports nothing", attempt.Finish(AttemptResult.Cleared) == null);
attempt.Start("Terraria/4", 2);
for (int i = 0; i < 90; i++)
    attempt.Tick();
AttemptReport? finished = attempt.Finish(AttemptResult.Cleared);
Check("a stopwatch reports its boss, phase and time once", finished != null && finished.BossKey == "Terraria/4" && finished.StartKey == 2 && finished.Ticks == 90 && attempt.Finish(AttemptResult.Died) == null);
attempt.Tick();
CheckEqual("a stopped stopwatch stays put", attempt.Ticks, 90);

var records = new PracticeRecords();
RecordUpdate first = records.Apply(new AttemptReport("Terraria/4", 2, 3000, AttemptResult.Cleared));
Check("a first clear is a new best with no previous", first.NewBest && first.PreviousBest == 0 && first.Best == 3000);
RecordUpdate slower = records.Apply(new AttemptReport("Terraria/4", 2, 3500, AttemptResult.Cleared));
Check("a slower clear keeps the best", !slower.NewBest && slower.PreviousBest == 3000 && slower.Best == 3000);
RecordUpdate faster = records.Apply(new AttemptReport("Terraria/4", 2, 2800, AttemptResult.Cleared));
Check("a faster clear replaces the best", faster.NewBest && faster.PreviousBest == 3000 && faster.Best == 2800);
records.Apply(new AttemptReport("Terraria/4", 1, 4000, AttemptResult.Cleared));
Check("bests are kept per start phase", PracticeRecords.BestFor(records.Get("Terraria/4")!, 1) == 4000 && PracticeRecords.BestFor(records.Get("Terraria/4")!, 2) == 2800);
records.Apply(new AttemptReport("Terraria/4", 2, 500, AttemptResult.Died));
records.Apply(new AttemptReport("Terraria/4", 2, 100, AttemptResult.Left));
BossRecord eyeRecord = records.Get("Terraria/4")!;
Check("deaths and left attempts count but never set a best", eyeRecord.Attempts == 6 && eyeRecord.Clears == 4 && eyeRecord.Deaths == 1 && PracticeRecords.BestFor(eyeRecord, 2) == 2800 && eyeRecord.LastResult == AttemptResult.Left);
RecordUpdate custom = records.Apply(new AttemptReport("Terraria/50", 0, 900, AttemptResult.Cleared));
Check("a custom health clear counts but has no best", !custom.NewBest && records.Get("Terraria/50")!.Clears == 1 && records.Get("Terraria/50")!.Best.Count == 0);
Check("resetting one boss leaves the others", records.Reset("Terraria/4") && records.Get("Terraria/4") == null && records.Get("Terraria/50") != null && !records.Reset("Terraria/4"));
CheckEqual("resetting everything reports how many", records.ResetAll(), 1);
var damaged = new BossRecord { Attempts = -3, LastResult = (AttemptResult)9 };
damaged.Best[0] = 100;
damaged.Best[2] = -5;
damaged.Best[3] = 200;
records.Restore("Terraria/4", damaged);
Check("a damaged save is sanitised on load", damaged.Attempts == 0 && damaged.LastResult == AttemptResult.Left && damaged.Best.Count == 1 && damaged.Best[3] == 200);
records.Restore("", new BossRecord());
CheckEqual("a record with no boss key is dropped", records.All.Count(), 1);

// Records commands.
PracticeRequest recordsAll = PracticeCommandParser.Parse(new[] { "records" });
Check("records parses with no boss", recordsAll.Kind == PracticeRequestKind.Records && recordsAll.BossQuery == null);
PracticeRequest recordsBoss = PracticeCommandParser.Parse(new[] { "records", "eye", "of", "cthulhu" });
Check("records parses a boss name", recordsBoss.Kind == PracticeRequestKind.Records && recordsBoss.BossQuery == "eye of cthulhu");
PracticeRequest resetAll = PracticeCommandParser.Parse(new[] { "resetrecords" });
Check("resetrecords parses", resetAll.Kind == PracticeRequestKind.ResetRecords && resetAll.BossQuery == null);

// Arena layout.
IReadOnlyList<ArenaCell> arena = ArenaLayout.Cells();
Check("the arena has three tiers of platforms", arena.Where(c => c.Piece == ArenaPiece.Platform).Select(c => c.Dy).Distinct().Count() == ArenaLayout.Tiers);
Check("every tier is the same width and the tiers are evenly spaced",
    arena.Where(c => c.Piece == ArenaPiece.Platform).GroupBy(c => c.Dy).All(g => g.Count() == ArenaLayout.HalfWidth * 2 + 2)
    && ArenaLayout.TierRow(2) - ArenaLayout.TierRow(1) == -ArenaLayout.TierGap);
Check("the arena has two campfires and two heart lanterns, mirrored about the beacon",
    arena.Count(c => c.Piece == ArenaPiece.Campfire) == 2 && arena.Count(c => c.Piece == ArenaPiece.HeartLantern) == 2
    && arena.Where(c => c.Piece != ArenaPiece.Platform).GroupBy(c => c.Piece).All(g => g.Sum(c => c.Dx) == 0));
Check("no piece overlaps the beacon's own tiles", arena.All(c => !(c.Dx is >= 0 and <= 1 && c.Dy is >= -2 and <= 0)));
Check("no two pieces share a tile", arena.Select(c => (c.Dx, c.Dy)).Distinct().Count() == arena.Count);
Check("campfires stand on the lowest tier and lanterns hang under the middle one",
    arena.Where(c => c.Piece == ArenaPiece.Campfire).All(c => c.Dy == ArenaLayout.TierRow(1) - 1)
    && arena.Where(c => c.Piece == ArenaPiece.HeartLantern).All(c => c.Dy == ArenaLayout.TierRow(2) + 1));

Console.WriteLine($"{passed} passed, {failures} failed");
return failures == 0 ? 0 : 1;
