using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace BossPracticeModded.Common;

/// <summary>Carries the practice tag through projectiles, so the NPCs they spawn are part of the fight.</summary>
public class PracticeGlobalProjectile : GlobalProjectile
{
    public override bool InstancePerEntity => true;

    public bool Practice { get; private set; }

    public override void OnSpawn(Projectile projectile, IEntitySource source) =>
        Practice = source is EntitySource_Parent parent && PracticeGlobalNpc.IsPractice(parent.Entity);
}
