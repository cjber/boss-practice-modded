using Terraria;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>Practice bosses die normally but drop no loot and skip boss-defeat world flags.</summary>
public class PracticeGlobalNpc : GlobalNPC
{
    public override bool PreKill(NPC npc)
    {
        BossCatalogSystem system = BossCatalogSystem.Instance;
        return !system.IsPracticeBoss(npc);
    }
}
