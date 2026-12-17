using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace BossPracticeModded.Common;

/// <summary>Server-side practice options, synced from the server to every client.</summary>
public class BossPracticeConfig : ModConfig
{
    public static BossPracticeConfig Instance = null!;

    public override ConfigScope Mode => ConfigScope.ServerSide;

    [DefaultValue(false)]
    public bool AutoRespawn { get; set; }

    [DefaultValue(2)]
    [Range(BossCatalog.MinRespawnDelaySeconds, BossCatalog.MaxRespawnDelaySeconds)]
    [Increment(1)]
    public int RespawnDelaySeconds { get; set; } = 2;

    [DefaultValue(false)]
    public bool ClearOtherEnemies { get; set; }
}
