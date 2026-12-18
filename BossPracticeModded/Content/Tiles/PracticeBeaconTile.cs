using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.ObjectInteractions;
using Terraria.Enums;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using BossPracticeModded.Common;

namespace BossPracticeModded.Content.Tiles;

/// <summary>The beacon: right-click to set your respawn point here and build the arena; mining it takes the arena down.</summary>
public class PracticeBeaconTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLavaDeath[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2xX);
        TileObjectData.newTile.Height = 3;
        TileObjectData.newTile.Origin = new Point16(0, 2);
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16 };
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(200, 40, 44), CreateMapEntryName());
        DustType = DustID.Stone;
        HitSound = SoundID.Tink;
    }

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;

    public override void MouseOver(int i, int j)
    {
        Player player = Main.LocalPlayer;
        player.noThrow = 2;
        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = ModContent.ItemType<Items.PracticeBeacon>();
    }

    /// <summary>The beacon's left column and bottom row from any of its tiles.</summary>
    public static Point TopLeftOf(int i, int j)
    {
        Tile tile = Main.tile[i, j];
        return new Point(i - tile.TileFrameX % 36 / 18, j - tile.TileFrameY / 18);
    }

    public override bool RightClick(int i, int j)
    {
        Point topLeft = TopLeftOf(i, j);
        int bottom = topLeft.Y + 2;
        Main.LocalPlayer.GetModPlayer<BossPracticePlayer>().SetBeacon(topLeft.X, bottom);
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            PracticeNet.SendBuildArena(topLeft.X, bottom);
            Main.NewText(Language.GetTextValue("Mods.BossPracticeModded.Messages.BeaconSetRequested"), new Color(255, 222, 150));
        }
        else
        {
            Main.NewText(PracticeService.BuildArena(topLeft.X, bottom), new Color(255, 222, 150));
        }
        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
            PracticeArena.Dismantle(i, j + 2);
    }
}
