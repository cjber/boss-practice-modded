using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using BossPracticeModded.Content.Tiles;

namespace BossPracticeModded.Content.Items;

/// <summary>Places the Practice Beacon, the spawn point that builds a boss arena around itself.</summary>
public class PracticeBeacon : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<PracticeBeaconTile>());
        Item.width = 24;
        Item.height = 26;
        Item.maxStack = 9999;
        Item.value = Item.buyPrice(silver: 50);
        Item.rare = ItemRarityID.Blue;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient(ItemID.StoneBlock, 50)
            .AddRecipeGroup(RecipeGroupID.Wood, 30)
            .AddIngredient(ItemID.Torch, 5)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
