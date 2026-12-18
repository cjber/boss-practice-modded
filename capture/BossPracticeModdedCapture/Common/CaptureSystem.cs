using System;
using System.Collections;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.IO;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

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
        "menu.png",
        "boss-in-world.png",
        "active-boss.png",
        "search.png",
        "config.png",
    };

    private const int ShotMenu = 0;
    private const int ShotWorld = 1;
    private const int ShotActive = 2;
    private const int ShotSearch = 3;
    private const int ShotConfig = 4;

    // Eye of Cthulhu stands in for any boss; its Phase 2 preset is the second preset button.
    private const int EyeType = NPCID.EyeofCthulhu;
    private const int SkeletronType = NPCID.SkeletronHead;
    private const int PhaseTwoButton = 1;
    private const int FirstClearTicks = 5004;
    private const int SecondAttemptTicks = 1850;

    private bool active;
    private bool playerOnly;
    private bool playerDone;
    private int playerFrames;
    private bool done;
    private string captureDir = "";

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
        Main.OnPostDraw += OnPostDraw;
        Mod.Logger.Info($"{Prefix} START dir={captureDir}");
    }

    public override void Unload()
    {
        if (active)
            Main.OnPostDraw -= OnPostDraw;
    }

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

    public override void PostUpdateEverything()
    {
        if (!active || done || Main.dedServ || Main.gameMenu)
            return;
        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;

        if (shotIndex < 0)
        {
            if (savedCount >= ShotFiles.Length)
                return;
            StartShot(savedCount);
            return;
        }

        ApplyAmbientState();
        KeepPlayer(player);
        // The fight shot lets the boss's own AI run; every other shot holds it still.
        if (shotIndex != ShotWorld)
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
            case ShotActive:
                UpdateActiveShot();
                break;
            case ShotSearch:
                UpdateSearchShot();
                break;
            default:
                UpdateConfigShot();
                break;
        }
    }

    // Scenes.

    private void StartShot(int index)
    {
        shotIndex = index;
        phase = 0;
        timer = 0;
        drawTimer = 0;
        waitingForSave = false;
        Main.playerInventory = false;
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
        cameraFocus = new Vector2(baseX * 16f + 8f, (groundY - 3f) * 16f);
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
        Main.dayTime = false;
        if (phase == 0 && timer >= 20)
        {
            // The same call the menu's Spawn button makes, so the chat line is the real status text.
            string message = SpawnBoss(EyeType, PhaseTwoButton);
            Main.NewText(message, new Color(255, 222, 150));
            phase = 1;
            timer = 0;
        }
        else if (phase == 1 && timer >= 40)
        {
            // Take the frame when the boss, in its own phase 2 dash, is close to the player.
            Player player = Main.LocalPlayer;
            bool close = false;
            foreach (NPC npc in Main.npc)
            {
                if (npc.active && npc.boss && Vector2.Distance(npc.Center, player.Center) < 120f)
                    close = true;
            }
            if (close || timer >= 1200)
            {
                Mod.Logger.Info($"{Prefix} fight shot saved after {timer} ticks, boss in range: {close}");
                RequestSave();
            }
        }
    }

    private void UpdateActiveShot()
    {
        Main.dayTime = false;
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

    private void UpdateConfigShot()
    {
        if (phase == 0 && timer >= 30)
        {
            ModConfig? config = practice?.GetConfig("BossPracticeConfig");
            if (config == null)
            {
                Fail("BossPracticeConfig not found");
                return;
            }
            config.Open(null, null, true, false);
            Mod.Logger.Info($"{Prefix} opened config UI");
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

    private void KeepPlayer(Player player)
    {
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
            npc.Center = player.Center + new Vector2(110f, -150f);
            npc.timeLeft = 600;
        }
    }

    private void ApplyAmbientState()
    {
        if (shotIndex != ShotWorld && shotIndex != ShotActive)
        {
            Main.dayTime = true;
            Main.time = 27000.0;
        }
        else if (Main.dayTime)
        {
            Main.dayTime = false;
            Main.time = 1500.0;
        }
        Main.dayRate = 0.0;
        Main.raining = false;
        Main.maxRaining = 0f;
        Main.bloodMoon = false;
        Main.eclipse = false;
        Main.UIScale = 1f;
        Main.GameZoomTarget = 2f;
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
        if (shotIndex == ShotConfig && phase == 1)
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
        savedCount++;
        shotIndex = -1;
        phase = 0;
        timer = 0;
        if (savedCount >= ShotFiles.Length)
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
        int left = baseX - 24;
        int right = baseX + 24;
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
                SetTile(x, y, y == groundY ? TileID.Grass : y > groundY + 5 ? TileID.Stone : TileID.Dirt);
        }
        if (shotIndex == ShotWorld)
        {
            // A row of torches lights the arena so the fight reads at a glance.
            for (int x = baseX - 20; x <= baseX + 20; x += 4)
                SetTile(x, groundY - 1, TileID.Torches);
        }
        for (int x = left; x <= right; x++)
        {
            for (int y = top; y <= bottom; y++)
                WorldGen.SquareTileFrame(x, y, resetFrame: true);
        }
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
