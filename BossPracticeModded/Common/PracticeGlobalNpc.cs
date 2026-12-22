using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>
/// Tags every NPC that belongs to a practice fight: the NPCs this mod spawns and, through the parent
/// chain of their entity source, everything they spawn (segments, hands, creepers, clones, probes).
/// Tagged NPCs die without loot, kill hooks, boss flags or kill credit.
/// </summary>
public class PracticeGlobalNpc : GlobalNPC
{
    public const string SourceContext = "BossPracticeModded";

    public override bool InstancePerEntity => true;

    /// <summary>Part of a practice fight.</summary>
    public bool Practice { get; private set; }

    /// <summary>Spawned by this mod itself rather than by another practice NPC.</summary>
    public bool Root { get; private set; }

    public override void Load() => On_NPC.NPCLoot += SkipPracticeLoot;

    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (source is EntitySource_Misc misc && misc.Context == SourceContext)
        {
            Practice = true;
            Root = true;
            return;
        }
        if (source is EntitySource_Parent { Entity: NPC parent } && parent.TryGetGlobalNPC(out PracticeGlobalNpc owner) && owner.Practice)
        {
            Practice = true;
            PracticeService.ApplyStartHealth(npc);
        }
    }

    // NPCLoot counts achievement, Bestiary and banner credit before it asks PreKill, so a practice NPC
    // skips the whole method.
    private static void SkipPracticeLoot(On_NPC.orig_NPCLoot orig, NPC npc)
    {
        if (npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) && tag.Practice)
            BossCatalogSystem.Instance.NoteKilled(npc);
        else
            orig(npc);
    }
}
