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

    public override void Load()
    {
        On_NPC.NPCLoot += SkipPracticeLoot;
        On_NPC.SetDefaultsKeepPlayerInteraction_int_NPCSpawnParams += KeepTag;
    }

    public override void OnSpawn(NPC npc, IEntitySource source)
    {
        if (source is EntitySource_Misc misc && misc.Context == SourceContext)
        {
            Practice = true;
            Root = true;
            return;
        }
        if (source is EntitySource_Parent parent && IsPractice(parent.Entity))
        {
            Practice = true;
            PracticeService.ApplyStartHealth(npc);
        }
    }

    internal static bool IsPractice(Entity entity) => entity switch
    {
        NPC npc => npc.TryGetGlobalNPC(out PracticeGlobalNpc tag) && tag.Practice,
        Projectile projectile => projectile.TryGetGlobalProjectile(out PracticeGlobalProjectile tag) && tag.Practice,
        _ => false,
    };

    // Splitting worms and Transform rebuild an NPC in place, which replaces its globals without OnSpawn.
    private static void KeepTag(On_NPC.orig_SetDefaultsKeepPlayerInteraction_int_NPCSpawnParams orig, NPC npc, int type, NPCSpawnParams spawnParams)
    {
        npc.TryGetGlobalNPC(out PracticeGlobalNpc? before);
        orig(npc, type, spawnParams);
        if (before is { Practice: true } && npc.TryGetGlobalNPC(out PracticeGlobalNpc after))
        {
            after.Practice = true;
            after.Root = before.Root;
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
