using System.Collections.Generic;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;

namespace HendecamMod.Content.Items.Weapons.Ammo;

// This example is similar to the Wooden Arrow item
public class PyriteArrow : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 99;
    }

    public override void SetDefaults()
    {
        Item.width = 14;
        Item.height = 36;

        Item.damage = 18; // Keep in mind that the arrow's final damage is combined with the bow weapon damage.
        Item.DamageType = DamageClass.Ranged;
        Item.rare = ItemRarityID.LightRed;
        Item.maxStack = Item.CommonMaxStack;
        Item.consumable = true;
        Item.knockBack = 1.5f;
        Item.value = Item.buyPrice(copper: 28);
        Item.shoot = ProjectileType<PyriteArrowProj>(); // The projectile that weapons fire when using this item as ammunition.
        Item.shootSpeed = 3.95f; // The speed of the projectile.
        Item.ammo = AmmoID.Arrow; // The ammo class this ammo belongs to.
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe(150);
        recipe.AddIngredient<PyriteBar>();
        recipe.AddIngredient(ItemID.IchorArrow, 150);
        recipe.Register();
        recipe = CreateRecipe(150);
        recipe.AddIngredient<PyriteBar>();
        recipe.AddIngredient(ItemID.CursedArrow, 150);
        recipe.Register();
    }
}