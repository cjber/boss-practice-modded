using System;
using System.Linq;
using System.Collections;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameInput;
using Terraria.Graphics;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;
using Terraria.UI;

namespace BossPracticeModdedCapture.Common;

/// <summary>
/// Test-only client screenshot helper for scripts/capture.sh. It stages fixed scenes in a freshly
/// generated world, drives the real Boss Practice menu and saves the game backbuffer as PNGs.
/// It only runs when BOSS_PRACTICE_CAPTURE=1 is set and is never part of the mod package.
/// The mod is reached by reflection so the helper builds without a reference to it.
/// </summary>
public class CaptureSystem : ModSystem
{
    private const string Prefix = "BOSS_PRACTICE_CAPTURE";
    private const string CapturePlayerName = "Capture";
    private const string Namespace = "BossPracticeModded.Common.";

    private static readonly string[] ShotFiles =
    {
        "arena-fight.png",
        "beacon.png",
        "menu.png",
        "active-boss.png",
        "search.png",
        "custom-health.png",
        "config.png",
        "client-config.png",
    };

    private const int ShotWorld = 0;
    private const int ShotBeacon = 1;
    private const int ShotMenu = 2;
    private const int ShotActive = 3;
    private const int ShotSearch = 4;
    private const int ShotCustomHealth = 5;
    private const int ShotConfig = 6;
    private const int ShotClientConfig = 7;

    // Eye of Cthulhu stands in for any boss; its Phase 2 preset is the second preset button.
    private const int EyeType = NPCID.EyeofCthulhu;
    private const int KingSlimeType = NPCID.KingSlime;
    private const int SkeletronType = NPCID.SkeletronHead;
    private const int PhaseTwoButton = 1;
    private const int CustomHealthPercent = 37;
    private const string CustomHealthCommand = "/practice king slime 37%";
    private const int FirstClearTicks = 5004;
    private const int SecondAttemptTicks = 1850;

    private bool active;
    private bool playerOnly;
    private bool playerDone;
    private int playerFrames;
    private bool done;
    private string captureDir = "";

    // Shots to take this run: all of them, or the names in BOSS_PRACTICE_CAPTURE_SHOTS (comma separated) to redo rejected frames.
    private int[] order = Array.Empty<int>();
    private int shotIndex = -1;
    private int savedCount;
    private int phase;
    private int timer;
    private int drawTimer;
    private bool waitingForSave;
    private string pendingFile = "";

    private int baseX;
    private int groundY;
    private Vector2 cameraFocus;
    private float zoom = 1f;
    private bool hasCameraFocus;

    private Mod? practice;
    private Assembly? practiceCode;

    public override void Load()
    {
        active = Environment.GetEnvironmentVariable("BOSS_PRACTICE_CAPTURE") == "1" && !Main.dedServ;
        if (!active)
            return;
        playerOnly = Environment.GetEnvironmentVariable("BOSS_PRACTICE_CAPTURE_PLAYER_ONLY") == "1";
        captureDir = Environment.GetEnvironmentVariable("BOSS_PRACTICE_CAPTURE_DIR") ?? "";
        if (string.IsNullOrEmpty(captureDir))
            captureDir = Path.Combine(Directory.GetCurrentDirectory(), ".cache", "capture", "out");
        Directory.CreateDirectory(captureDir);
        string wanted = Environment.GetEnvironmentVariable("BOSS_PRACTICE_CAPTURE_SHOTS") ?? "";
        order = Enumerable.Range(0, ShotFiles.Length)
            .Where(i => wanted.Length == 0 || wanted.Split(',').Contains(Path.GetFileNameWithoutExtension(ShotFiles[i])))
            .ToArray();
        Main.OnPostDraw += OnPostDraw;
        On_Main.DrawCursor += HideCursor;
        On_Main.DrawThickCursor += HideThickCursor;
        Mod.Logger.Info($"{Prefix} START dir={captureDir}");
    }

    public override void Unload()
    {
        if (active)
        {
            Main.OnPostDraw -= OnPostDraw;
            On_Main.DrawCursor -= HideCursor;
            On_Main.DrawThickCursor -= HideThickCursor;
        }
    }

    // The mouse only drives the menu; the pointer must not show in a frame.
    private static void HideCursor(On_Main.orig_DrawCursor orig, Vector2 bonus, bool smart)
    {
    }

    private static Vector2 HideThickCursor(On_Main.orig_DrawThickCursor orig, bool smart) => Vector2.Zero;

    public override void PostSetupContent()
    {
        if (!active || Main.dedServ)
            return;
        practice = ModLoader.GetMod("BossPracticeModded");
        practiceCode = practice.Code;
        EnsureCapturePlayer();
    }

    private void EnsureCapturePlayer()
    {
        string players = Main.PlayerPath;
        if (string.IsNullOrEmpty(players))
            players = Path.Combine(Main.SavePath, "Players");
        string path = Path.Combine(players, CapturePlayerName + ".plr");
        if (File.Exists(path))
            return;
        Directory.CreateDirectory(players);
        Player player = new();
        player.name = CapturePlayerName;
        player.difficulty = 0;
        player.statLifeMax = 400;
        player.statLife = 400;
        player.statManaMax = 200;
        player.statMana = 200;
        PlayerFileData.CreateAndSave(player);
        Mod.Logger.Info($"{Prefix} created capture player");
    }

    public override void OnWorldLoad()
    {
        if (!active || Main.dedServ)
            return;
        done = false;
        savedCount = 0;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        waitingForSave = false;
        hasCameraFocus = false;
    }

    public override void ModifyScreenPosition()
    {
        if (!active || done || Main.dedServ || Main.gameMenu || !hasCameraFocus)
            return;
        Main.screenPosition = cameraFocus - new Vector2(Main.screenWidth / 2f, Main.screenHeight / 2f);
    }

    // The zoom slider (Main.GameZoomTarget) tops out at 2x, so the capture scales the world view itself.
    public override void ModifyTransformMatrix(ref SpriteViewMatrix transform)
    {
        if (active && !done && !Main.dedServ && !Main.gameMenu && hasCameraFocus)
            transform.Zoom = new Vector2(Main.ForcedMinimumZoom * zoom);
    }

    public override void PostUpdateEverything()
    {
        if (!active || done || Main.dedServ || Main.gameMenu)
            return;
        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;

        if (shotIndex < 0)
        {
            if (savedCount >= order.Length)
                return;
            StartShot(order[savedCount]);
            return;
        }

        ApplyAmbientState();
        StageLights();
        KeepPlayer(player);
        KeepBoss(player);
        timer++;

        switch (shotIndex)
        {
            case ShotMenu:
                UpdateMenuShot();
                break;
            case ShotWorld:
                UpdateWorldShot();
                break;
            case ShotBeacon:
                UpdateBeaconShot();
                break;
            case ShotActive:
                UpdateActiveShot();
                break;
            case ShotSearch:
                UpdateSearchShot();
                break;
            case ShotCustomHealth:
                UpdateCustomHealthShot();
                break;
            case ShotConfig:
                UpdateConfigShot("BossPracticeConfig");
                break;
            case ShotClientConfig:
                UpdateConfigShot("BossPracticeClientConfig");
                break;
            default:
                Fail($"unknown shot index {shotIndex}");
                break;
        }
    }

    // Scenes.

    private static bool IsConfigShot(int index) => index == ShotConfig || index == ShotClientConfig;

    private static void CloseConfigUi()
    {
        if (Main.inFancyUI)
            IngameFancyUI.Close();
        Main.playerInventory = false;
    }

    private void StartShot(int index)
    {
        shotIndex = index;
        phase = 0;
        timer = 0;
        drawTimer = 0;
        waitingForSave = false;
        CloseConfigUi();
        Main.HoverItem = new Item();
        Main.hoverItemName = "";
        Main.mouseText = false;
        SetMouse(5, Main.screenHeight - 5);
        CloseMenu();
        ClearPractice();
        ClearWorldActors();
        Main.chatMonitor.Clear();
        Main.hardMode = false;
        NPC.downedBoss1 = false;

        Player player = Main.LocalPlayer;
        ClearPlayer(player);
        baseX = Math.Clamp(Main.spawnTileX, 60, Main.maxTilesX - 60);
        groundY = FindGroundY(baseX);
        BuildCamp();
        Lighting.Clear();

        player.armor[0].SetDefaults(ItemID.HallowedHelmet);
        player.armor[1].SetDefaults(ItemID.HallowedPlateMail);
        player.armor[2].SetDefaults(ItemID.HallowedGreaves);
        player.inventory[0].SetDefaults(ItemID.Meowmere);
        player.selectedItem = 0;
        PlacePlayer(player);
        // Zoom and the tiles the focus sits above the floor put the floor on the lower third and the subject mid-frame.
        // The config shots open a paused fancy UI, so their frame keeps the floor near the bottom where daylight still lights it.
        zoom = shotIndex switch
        {
            ShotWorld => 2.2f,
            ShotCustomHealth => 2.4f,
            ShotBeacon or ShotConfig or ShotClientConfig => 3.2f,
            ShotActive => 1.6f,
            _ => 2f,
        };
        float focusRise = shotIndex switch
        {
            ShotWorld => 7f,
            ShotCustomHealth => 4.5f,
            ShotBeacon => 2.5f,
            ShotConfig or ShotClientConfig => 5.2f,
            _ => 3f,
        };
        cameraFocus = new Vector2(baseX * 16f + 8f, (groundY - focusRise) * 16f);
        hasCameraFocus = true;
        Mod.Logger.Info($"{Prefix} STAGED {ShotFiles[index]}");
    }

    private void UpdateMenuShot()
    {
        if (phase == 0 && timer >= 20)
        {
            OpenMenu();
            SelectBoss(EyeType, PhaseTwoButton);
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 30)
        {
            RequestSave();
        }
    }

    private void UpdateWorldShot()
    {
        if (phase == 0 && timer >= 20)
        {
            // The same call the menu's Spawn button makes, so the chat line is the real status text.
            string message = SpawnBoss(EyeType, PhaseTwoButton);
            Main.NewText(message, new Color(255, 222, 150));
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 60)
            RequestSave();
    }

    private void UpdateBeaconShot()
    {
        if (phase == 0 && timer >= 40)
            RequestSave();
    }

    private void UpdateActiveShot()
    {
        if (phase == 0 && timer >= 15)
        {
            OpenMenu();
            SelectBoss(EyeType, PhaseTwoButton);
            SpawnFromMenu();
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 10)
        {
            // Script a clear: run the fight clock to a fixed time, then kill the boss.
            TickAttempt(FirstClearTicks);
            KillBoss(EyeType);
            phase = 2;
            timer = 0;
        }
        else if (phase == 2 && timer >= 20)
        {
            SpawnFromMenu();
            phase = 3;
            timer = 0;
        }
        else if (phase == 3 && timer >= 10)
        {
            TickAttempt(SecondAttemptTicks);
            // The earlier clear line is long enough to run across the boss bar; the panel carries the result.
            Main.chatMonitor.Clear();
            phase = 4;
            timer = 0;
        }
        else if (phase == 4 && timer >= 40)
        {
            RequestSave();
        }
    }

    private void UpdateSearchShot()
    {
        if (phase == 0 && timer >= 20)
        {
            OpenMenu();
            SetSearch("skel");
            SelectBoss(SkeletronType, 2);
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 30)
        {
            RequestSave();
        }
    }

    private void UpdateCustomHealthShot()
    {
        if (phase == 0 && timer >= 20)
        {
            RunPracticeCommand(CustomHealthCommand);
            if (done)
                return;
            if (!HasActiveBossAtPercent(KingSlimeType, CustomHealthPercent))
            {
                Fail($"practice command did not spawn King Slime at {CustomHealthPercent}% health");
                return;
            }
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 60)
        {
            RequestSave();
        }
    }

    private void UpdateConfigShot(string configName)
    {
        if (phase == 0 && timer >= 30)
        {
            ModConfig? config = practice?.GetConfig(configName);
            if (config == null)
            {
                Fail($"{configName} not found");
                return;
            }
            config.Open(null, null, true, false);
            Mod.Logger.Info($"{Prefix} opened {configName} UI");
            drawTimer = 0;
            phase = 1;
            timer = 0;
        }
    }

    // Driving the mod.

    private object? Instance(string typeName)
        => practiceCode?.GetType(Namespace + typeName)?.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);

    private static object? Invoke(object target, string name, params object?[] args)
    {
        for (Type? type = target.GetType(); type != null; type = type.BaseType)
        {
            MethodInfo? method = type.GetMethod(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (method != null)
                return method.Invoke(target, args);
        }
        throw new MissingMethodException(target.GetType().FullName, name);
    }

    private static object? Field(object target, string name)
        => target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.GetValue(target);

    private object? EntryFor(int type)
    {
        object? catalog = Instance("BossCatalogSystem");
        if (catalog == null)
            return null;
        IEnumerable entries = (IEnumerable)catalog.GetType().GetProperty("Entries")!.GetValue(catalog)!;
        foreach (object entry in entries)
        {
            if ((int)entry.GetType().GetProperty("Type")!.GetValue(entry)! == type)
                return entry;
        }
        return null;
    }

    private void OpenMenu()
    {
        object? system = Instance("BossPracticeUiSystem");
        if (system != null)
            Invoke(system, "Open");
    }

    private void CloseMenu()
    {
        object? system = Instance("BossPracticeUiSystem");
        if (system != null)
            Invoke(system, "Close");
    }

    private object? MenuState()
    {
        object? system = Instance("BossPracticeUiSystem");
        return system?.GetType().GetProperty("State")?.GetValue(system);
    }

    private void SelectBoss(int type, int presetIndex)
    {
        object? state = MenuState();
        object? entry = EntryFor(type);
        if (state == null || entry == null)
        {
            Fail($"menu or boss {type} not available");
            return;
        }
        Invoke(state, "Select", entry);
        state.GetType().GetField("selectedPhase", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(state, presetIndex);
        Invoke(state, "RebuildDetail");
    }

    private void SetSearch(string text)
    {
        object? state = MenuState();
        if (state == null)
            return;
        object search = Field(state, "search")!;
        Invoke(search, "SetContents", text, true);
        state.GetType().GetField("query", BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(state, text);
        Invoke(state, "RebuildList");
    }

    private void SpawnFromMenu()
    {
        object? state = MenuState();
        if (state != null)
            Invoke(state, "SpawnSelected");
    }

    private string SpawnBoss(int type, int presetIndex)
    {
        object? entry = EntryFor(type);
        Type presets = practiceCode!.GetType(Namespace + "BossCatalog")!;
        IList list = (IList)presets.GetField("PhasePresets")!.GetValue(null)!;
        int percent = (int)list[presetIndex]!.GetType().GetProperty("Percent")!.GetValue(list[presetIndex])!;
        Type service = practiceCode.GetType(Namespace + "PracticeService")!;
        return (string)service.GetMethod("Spawn")!.Invoke(null, new[] { Main.LocalPlayer, entry, percent, true })!;
    }

    private void RunPracticeCommand(string input)
    {
        ModCommand? command = practice?.GetContent<ModCommand>()
            .FirstOrDefault(c => c.Command.Equals("practice", StringComparison.OrdinalIgnoreCase));
        if (command == null)
        {
            Fail("practice command not found");
            return;
        }
        string[] parts = input.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        string[] args = parts.Length > 1 ? parts[1..] : Array.Empty<string>();
        command.Action(new CaptureCommandCaller(), input, args);
    }

    private static bool HasActiveBossAtPercent(int type, int percent)
    {
        foreach (NPC npc in Main.npc)
        {
            if (!npc.active || npc.type != type || npc.life <= 0 || npc.lifeMax <= 0)
                continue;
            int expected = Math.Max(1, (int)((long)npc.lifeMax * percent / 100L));
            if (npc.life == expected)
                return true;
        }
        return false;
    }

    private sealed class CaptureCommandCaller : CommandCaller
    {
        public CommandType CommandType => CommandType.Chat;
        public Player Player => Main.LocalPlayer;

        public void Reply(string text, Color color = default)
        {
            Color tint = color == default ? Color.White : color;
            foreach (string line in text.Split('\n'))
                Main.NewText(line, tint);
        }
    }

    private void ClearPractice()
    {
        Type? service = practiceCode?.GetType(Namespace + "PracticeService");
        service?.GetMethod("Clear")?.Invoke(null, null);
    }

    private void TickAttempt(int ticks)
    {
        object? catalog = Instance("BossCatalogSystem");
        if (catalog == null)
            return;
        object attempt = catalog.GetType().GetProperty("Attempt")!.GetValue(catalog)!;
        for (int i = 0; i < ticks; i++)
            Invoke(attempt, "Tick");
    }

    private static void KillBoss(int type)
    {
        foreach (NPC npc in Main.npc)
        {
            if (npc.active && npc.type == type)
            {
                npc.life = 0;
                npc.checkDead();
            }
        }
    }

    // Scene upkeep.

    private void PlacePlayer(Player player)
    {
        player.position = new Vector2(baseX * 16f + 8f - player.width / 2f, groundY * 16f - player.height);
        player.velocity = Vector2.Zero;
        player.direction = 1;
    }

    /// <summary>Light for the frame: a soft glow under the ground so the dirt does not fall to black.</summary>
    private void StageLights()
    {
        // Lighting.AddLight(int, int, ...) takes tile coordinates; fade the glow down the visible ground.
        // Light every tile: a spaced grid leaves a visible checkerboard in the dirt.
        for (int x = baseX - 40; x <= baseX + 40; x++)
        {
            for (int y = groundY + 1; y <= groundY + 22; y++)
            {
                float depth = MathHelper.Clamp((y - groundY) / 14f, 0f, 1f);
                float light = MathHelper.Lerp(0.5f, 0.22f, depth);
                Lighting.AddLight(x, y, light, light * 0.9f, light * 0.74f);
            }
        }
    }

    private void KeepPlayer(Player player)
    {
        foreach (Item item in Main.item)
            item.active = false;
        foreach (Gore gore in Main.gore)
            gore.active = false;
        // Wandering critters would stand on the arena in the frame.
        foreach (NPC npc in Main.npc)
        {
            if (npc.active && !npc.boss)
                npc.active = false;
        }
        PlacePlayer(player);
        player.statLife = player.statLifeMax2;
        player.immune = true;
        player.immuneTime = 30;
        for (int i = 0; i < Main.popupText.Length; i++)
            Main.popupText[i].active = false;
    }

    /// <summary>Holds a practice boss where the shot wants it instead of letting it chase the player.</summary>
    private void KeepBoss(Player player)
    {
        foreach (NPC npc in Main.npc)
        {
            if (!npc.active || !npc.boss)
                continue;
            npc.velocity = Vector2.Zero;
            if (shotIndex == ShotCustomHealth)
            {
                // King Slime rests on the grass facing the player instead of floating in midair.
                npc.Bottom = new Vector2(player.Center.X + 110f, groundY * 16f);
            }
            else
            {
                // The menu shot's panel covers the middle, so its boss sits to the right of the panel.
                npc.Center = player.Center + (shotIndex == ShotActive ? new Vector2(390f, -150f) : new Vector2(110f, -150f));
            }
            npc.timeLeft = 600;
        }
    }

    private void ApplyAmbientState()
    {
        // Afternoon light: the fights read as clearly as the menus, and the dirt below the floor is lit.
        Main.dayTime = true;
        Main.time = 16000.0;
        Main.dayRate = 0.0;
        Main.raining = false;
        Main.maxRaining = 0f;
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.UIScale = 1f;
    }

    private void RequestSave()
    {
        waitingForSave = true;
        pendingFile = ShotFiles[shotIndex];
    }

    private void OnPostDraw(GameTime gameTime)
    {
        if (!active || Main.dedServ)
            return;
        if (playerOnly)
        {
            playerFrames++;
            if (playerFrames >= 10 && !playerDone)
            {
                playerDone = true;
                Mod.Logger.Info($"{Prefix} DONE");
                Main.instance.Exit();
            }
            return;
        }
        if (done)
            return;
        if (IsConfigShot(shotIndex) && phase == 1)
        {
            drawTimer++;
            if (drawTimer >= 45)
            {
                phase = 2;
                RequestSave();
            }
        }
        if (!waitingForSave)
            return;
        string path = Path.Combine(captureDir, pendingFile);
        try
        {
            // A frame still being drawn has transparent pixels: wait for the next one.
            if (!SaveScreenshot(path))
                return;
        }
        catch (Exception exception)
        {
            waitingForSave = false;
            Fail($"could not save {pendingFile}: {exception}");
            return;
        }
        waitingForSave = false;
        Mod.Logger.Info($"{Prefix} SAVED {pendingFile}");
        if (IsConfigShot(shotIndex))
            CloseConfigUi();
        savedCount++;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        if (savedCount >= order.Length)
        {
            done = true;
            Mod.Logger.Info($"{Prefix} DONE");
            Main.instance.Exit();
        }
    }

    private static void ClearWorldActors()
    {
        foreach (NPC npc in Main.npc)
            npc.active = false;
        foreach (Item item in Main.item)
            item.active = false;
        foreach (Projectile projectile in Main.projectile)
            projectile.active = false;
        foreach (Gore gore in Main.gore)
            gore.active = false;
        for (int i = 0; i < Main.popupText.Length; i++)
            Main.popupText[i].active = false;
    }

    private static void ClearPlayer(Player player)
    {
        for (int i = 0; i < player.inventory.Length; i++)
            player.inventory[i].SetDefaults(ItemID.None);
        for (int i = 0; i < player.armor.Length; i++)
            player.armor[i].SetDefaults(ItemID.None);
        for (int i = 0; i < player.buffType.Length; i++)
        {
            player.buffType[i] = 0;
            player.buffTime[i] = 0;
        }
        player.statLifeMax = 400;
        player.statLife = 400;
        player.statManaMax = 200;
        player.statMana = 200;
        player.selectedItem = 0;
        player.itemAnimation = 0;
        player.itemTime = 0;
        player.dead = false;
        player.fallStart = (int)(player.position.Y / 16f);
        player.fallStart2 = player.fallStart;
    }

    private static int FindGroundY(int x)
    {
        int start = Math.Clamp(Main.spawnTileY - 8, 40, Main.maxTilesY - 60);
        for (int y = start; y < Main.maxTilesY - 40; y++)
        {
            Tile tile = Main.tile[x, y];
            if (!tile.HasTile)
                continue;
            if (tile.TileType == TileID.Grass || tile.TileType == TileID.Dirt || tile.TileType == TileID.Stone
                || tile.TileType == TileID.Sand || tile.TileType == TileID.SnowBlock)
                return y;
        }
        return Math.Clamp(Main.spawnTileY, 60, Main.maxTilesY - 60);
    }

    /// <summary>A flat grass clearing so every shot has the same ground, with no cave or tree in the way.</summary>
    private void BuildCamp()
    {
        int left = baseX - 36;
        int right = baseX + 36;
        int top = Math.Max(5, groundY - 28);
        int bottom = Math.Min(Main.maxTilesY - 8, groundY + 18);
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
            {
                Tile tile = Main.tile[x, y];
                tile.HasTile = false;
                tile.WallType = WallID.None;
                tile.LiquidAmount = 0;
                tile.LiquidType = LiquidID.Water;
                tile.HasActuator = false;
                tile.IsActuated = false;
                tile.TileFrameX = 0;
                tile.TileFrameY = 0;
            }
        }
        for (int x = left; x <= right; x++)
        {
            for (int y = groundY; y <= bottom; y++)
                SetTile(x, y, y == groundY ? TileID.Grass : TileID.Dirt);
        }
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
                WorldGen.SquareTileFrame(x, y, resetFrame: true);
        }
        if (shotIndex == ShotWorld || shotIndex == ShotBeacon)
            BuildBeaconArena();
    }

    /// <summary>The player's own beacon and arena, placed by the same calls the mod makes when the beacon is right-clicked.</summary>
    private void BuildBeaconArena()
    {
        int left = baseX - 4;
        int bottom = groundY - 1;
        int beaconType = practice!.Find<ModTile>("PracticeBeaconTile").Type;
        if (!WorldGen.PlaceObject(left + 1, bottom, beaconType))
        {
            Fail("could not place the beacon");
            return;
        }
        Type? arena = practiceCode?.GetType(Namespace + "PracticeArena");
        arena?.GetMethod("Build", BindingFlags.Public | BindingFlags.Static)?.Invoke(null, new object[] { left, bottom });
        if (shotIndex == ShotBeacon)
        {
            // Torches either side light the beacon as the lead of the frame.
            SetTile(left - 2, bottom, TileID.Torches);
            SetTile(left + 4, bottom, TileID.Torches);
        }
        Mod.Logger.Info($"{Prefix} arena built at {left},{bottom}");
    }

    private static void SetTile(int x, int y, int type)
    {
        Tile tile = Main.tile[x, y];
        tile.HasTile = true;
        tile.TileType = (ushort)type;
        tile.TileFrameX = 0;
        tile.TileFrameY = 0;
        tile.LiquidAmount = 0;
    }

    private static void SetMouse(int x, int y)
    {
        Main.mouseX = x;
        Main.mouseY = y;
        PlayerInput.MouseX = x;
        PlayerInput.MouseY = y;
    }

    private static bool SaveScreenshot(string path)
    {
        GraphicsDevice graphics = Main.instance.GraphicsDevice;
        int width = graphics.PresentationParameters.BackBufferWidth;
        int height = graphics.PresentationParameters.BackBufferHeight;
        Color[] data = new Color[width * height];
        graphics.GetBackBufferData(data);
        using Texture2D texture = new(graphics, width, height);
        texture.SetData(data);
        using FileStream stream = File.Create(path);
        texture.SaveAsPng(stream, width, height);
        return true;
    }

    private void Fail(string message)
    {
        Mod.Logger.Error($"{Prefix} FAIL {message}");
        done = true;
        Main.instance.Exit();
    }
}
