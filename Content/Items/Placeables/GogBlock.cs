using HendecamMod.Common.Systems;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Tiles.Blocks;
using System.Collections.Generic;

namespace HendecamMod.Content.Items.Placeables;

public class GogBlock : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 2500;
    }

    public override void SetDefaults()
    {
        // Modders can use Item.DefaultToRangedWeapon to quickly set many common properties, such as: useTime, useAnimation, useStyle, autoReuse, DamageType, shoot, shootSpeed, useAmmo, and noMelee. These are all shown individually here for teaching purposes.

        // Common Properties
        Item.width = 20; // Hitbox width of the item.
        Item.height = 20; // Hitbox height of the item.
        Item.rare = ItemRarityID.Blue; // The color that the item's name will be in-game.
        Item.value = 0;
        Item.maxStack = 9999;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useAnimation = 15;
        Item.useTime = 15;
        Item.DefaultToPlaceableTile(TileType<GogBlockPlaced>());
    }

    public override void AddRecipes()
    {
        var config = GetInstance<ZeGogEnablers>();
        var config2 = GetInstance<HendecamExperimentalConfig>();
        var config3 = GetInstance<HendecamConfig>();

        if (config.GogEnabler1 && config.GogEnabler2 && config.GogEnabler3 && config.GogEnabler4 &&
           config.GogEnabler5 && config2.EnableGogEnablers && config3.EnableExperimentalFeatures)
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient<AncientCobaltOre>(200);
            recipe.AddIngredient(ItemID.BlueDye, 20);
            recipe.AddTile(TileID.Hellforge);
            recipe.Register();
        }
    }
}