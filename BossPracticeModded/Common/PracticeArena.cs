using Terraria;
using Terraria.GameContent;
using Terraria.ID;

namespace BossPracticeModded.Common;

/// <summary>Builds and takes down the arena around a Practice Beacon. Run on the server or in singleplayer.</summary>
public static class PracticeArena
{
    /// <summary>Places every missing piece on empty tiles and returns how many pieces now stand. Existing tiles are left alone.</summary>
    public static int Build(int left, int bottom)
    {
        int standing = 0;
        foreach (ArenaCell cell in ArenaLayout.Cells())
        {
            int x = left + cell.Dx;
            int y = bottom + cell.Dy;
            if (!WorldGen.InWorld(x, y, 10))
                continue;
            if (IsStanding(cell.Piece, x, y) || Place(cell.Piece, x, y))
                standing++;
        }
        Sync(left, bottom);
        return standing;
    }

    /// <summary>Removes the arena's pieces at their layout positions and returns how many were removed.</summary>
    public static int Dismantle(int left, int bottom)
    {
        int removed = 0;
        foreach (ArenaCell cell in ArenaLayout.Cells())
        {
            int x = left + cell.Dx;
            int y = bottom + cell.Dy;
            if (!WorldGen.InWorld(x, y, 10) || !IsStanding(cell.Piece, x, y))
                continue;
            WorldGen.KillTile(x, y, fail: false, effectOnly: false, noItem: true);
            removed++;
        }
        Sync(left, bottom);
        return removed;
    }

    public static int StandingCount(int left, int bottom)
    {
        int standing = 0;
        foreach (ArenaCell cell in ArenaLayout.Cells())
        {
            if (WorldGen.InWorld(left + cell.Dx, bottom + cell.Dy, 10) && IsStanding(cell.Piece, left + cell.Dx, bottom + cell.Dy))
                standing++;
        }
        return standing;
    }

    private static int ItemFor(ArenaPiece piece) => piece switch
    {
        ArenaPiece.Platform => ItemID.WoodPlatform,
        ArenaPiece.Campfire => ItemID.Campfire,
        _ => ItemID.HeartLantern,
    };

    // The vanilla items say which tile and style they place, so the arena uses exactly what a player would.
    private static int TileFor(ArenaPiece piece) => ContentSamples.ItemsByType[ItemFor(piece)].createTile;

    private static int StyleFor(ArenaPiece piece) => ContentSamples.ItemsByType[ItemFor(piece)].placeStyle;

    private static bool IsStanding(ArenaPiece piece, int x, int y)
    {
        Tile tile = Main.tile[x, y];
        return tile.HasTile && tile.TileType == TileFor(piece);
    }

    private static bool Place(ArenaPiece piece, int x, int y)
    {
        if (Main.tile[x, y].HasTile)
            return false;
        if (piece == ArenaPiece.Platform)
            return WorldGen.PlaceTile(x, y, TileFor(piece), mute: true, forced: true, style: StyleFor(piece));
        return WorldGen.PlaceObject(x, y, TileFor(piece), mute: true, style: StyleFor(piece)) && IsStanding(piece, x, y);
    }

    private static void Sync(int left, int bottom)
    {
        if (Main.netMode != NetmodeID.Server)
            return;
        int top = bottom + ArenaLayout.TierRow(ArenaLayout.Tiers) - 2;
        NetMessage.SendTileSquare(-1, left, top, ArenaLayout.HalfWidth * 2 + 2, -top + bottom + 2);
    }
}
