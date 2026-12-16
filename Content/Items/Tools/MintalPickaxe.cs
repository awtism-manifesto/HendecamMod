using HendecamMod.Content.Dusts;
using HendecamMod.Content.Items.Placeables;
using System.Collections.Generic;

namespace HendecamMod.Content.Items.Tools;

public class MintalPickaxe : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 36;
        Item.height = 36;

        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = 5;
        Item.useAnimation = 18;
        Item.autoReuse = true;
        Item.useTurn = true;
        Item.scale = 1.1f;
        Item.DamageType = DamageClass.Melee;
        Item.damage = 41;
        Item.knockBack = 6;
        Item.ChangePlayerDirectionOnShoot = false;
        Item.pick = 205;
        Item.tileBoost = 2;

        Item.value = 205000;
        Item.rare = ItemRarityID.Lime;
        Item.UseSound = SoundID.Item1;

        // If you want melee speed to only affect the swing speed of the weapon and not the shoot speed (not recommended)
        // Item.attackSpeedOnlyAffectsWeaponAnimation = true;

        // Normally shooting a projectile makes the player face the projectile, but if you don't want that (like the beam sword) use this line of code
        // Item.ChangePlayerDirectionOnShoot = false;
    }
    public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
    {

        for (int i = 0; i < 4; i++) // Creates a splash of dust around the position the projectile dies.
        {
            Dust dust = Dust.NewDustDirect(target.position, target.width, target.height, DustType<MintalDust>());
            dust.noGravity = true;
            dust.velocity *= 3.5f;
            dust.scale *= 0.65f;
        }
    }


    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<MintalBar>(20);
        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }
}