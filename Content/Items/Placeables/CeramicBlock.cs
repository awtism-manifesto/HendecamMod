namespace HendecamMod.Content.Items.Placeables;

public class CeramicBlock : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 100;
    }

    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(TileType<Tiles.Blocks.CeramicBlockTile>());
        Item.width = 12;
        Item.height = 12;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe(5);
        recipe.AddIngredient(ItemID.ClayBlock,5);
        recipe.AddIngredient<Materials.CeramicSheet>();
        recipe.AddTile(TileID.Furnaces);
        recipe.Register();
    }
}