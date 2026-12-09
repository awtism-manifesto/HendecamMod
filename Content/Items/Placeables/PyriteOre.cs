using HendecamMod.Content.Tiles;

namespace HendecamMod.Content.Items.Placeables;

public class PyriteOre : ModItem
{
    public override void SetDefaults()
    {
        Item.useTime = 10;
        Item.useAnimation = 10;
        Item.autoReuse = true;
        Item.rare = ItemRarityID.Orange;
        Item.value = Item.buyPrice(copper: 555);
        Item.consumable = true;
        Item.maxStack = 9999;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.DefaultToPlaceableTile(TileType<PyriteOreTile>());
    }
}