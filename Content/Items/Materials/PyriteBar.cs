using HendecamMod.Content.Items.Placeables;

namespace HendecamMod.Content.Items.Materials;

public class PyriteBar : ModItem
{
    public override void SetDefaults()
    {
        Item.useTime = 10;
        Item.useAnimation = 10;
        Item.autoReuse = true;
        Item.rare = ItemRarityID.LightRed;
        Item.value = Item.buyPrice(copper: 4425);
        Item.consumable = true;
        Item.maxStack = 9999;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.DefaultToPlaceableTile(TileType<Tiles.PyriteBarTile>());
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<PyriteOre>(4);
        recipe.AddTile(TileID.Furnaces);
        recipe.Register();
    }
}