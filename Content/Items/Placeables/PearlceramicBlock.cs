using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Tiles.Blocks;

namespace HendecamMod.Content.Items.Placeables;

public class PearlceramicBlock : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 100;
    }

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(TileType<PearlceramicBlockTile>());
        Item.width = 12;
        Item.height = 12;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe(2);
       
        recipe.AddIngredient<PearlceramicSheet>();
        recipe.AddTile(TileID.WorkBenches);
        recipe.Register();
    }
}