using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace BossPracticeModded.Common;

/// <summary>Per-player options saved on this computer.</summary>
public class BossPracticeClientConfig : ModConfig
{
    public static BossPracticeClientConfig Instance = null!;

    public override ConfigScope Mode => ConfigScope.ClientSide;

    [DefaultValue(true)]
    public bool ChatLines { get; set; } = true;
}
