#nullable enable
using System.Collections.Generic;

namespace BossPracticeModded.Common;

public enum ArenaPiece
{
    Platform,
    Campfire,
    HeartLantern,
}

/// <summary>One piece of the practice arena, placed relative to the beacon's left column and bottom row.</summary>
public readonly record struct ArenaCell(int Dx, int Dy, ArenaPiece Piece);

/// <summary>Where the Practice Beacon builds its arena: three platform tiers with campfires and a heart lantern.</summary>
public static class ArenaLayout
{
    public const int HalfWidth = 30;
    public const int TierGap = 8;
    public const int Tiers = 3;
    public const int CampfireOffset = 12;
    public const int LanternOffset = 6;

    public static int TierRow(int tier) => -TierGap * tier;

    public static IReadOnlyList<ArenaCell> Cells()
    {
        var cells = new List<ArenaCell>();
        for (int tier = 1; tier <= Tiers; tier++)
        {
            for (int dx = -HalfWidth; dx <= HalfWidth + 1; dx++)
                cells.Add(new ArenaCell(dx, TierRow(tier), ArenaPiece.Platform));
        }
        // A campfire stands on each side of the lowest tier; its origin is the row above the platform.
        cells.Add(new ArenaCell(-CampfireOffset, TierRow(1) - 1, ArenaPiece.Campfire));
        cells.Add(new ArenaCell(CampfireOffset, TierRow(1) - 1, ArenaPiece.Campfire));
        // A heart lantern hangs under the middle tier, one on each side.
        cells.Add(new ArenaCell(-LanternOffset, TierRow(2) + 1, ArenaPiece.HeartLantern));
        cells.Add(new ArenaCell(LanternOffset, TierRow(2) + 1, ArenaPiece.HeartLantern));
        return cells;
    }
}
