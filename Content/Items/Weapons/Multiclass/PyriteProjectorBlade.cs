using System.Collections.Generic;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Multiclass;


public class PyriteProjectorBlade : ModItem
{
    private int shotCounter;

    public override void SetDefaults()
    {
        Item.width = 33;
        Item.height = 33;

        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = 9;
        Item.useAnimation = 27;
        Item.autoReuse = true;
        Item.DamageType = GetInstance<MeleeMagicDamage>();
        Item.damage = 49;
        Item.knockBack = 3f;
        Item.scale = 1.33f;
        Item.mana = 11;
        Item.value = 155000;
        Item.rare = ItemRarityID.LightRed;
        Item.UseSound = SoundID.Item1;

        Item.shoot = ProjectileType<PyriteMagicSword>(); // ID of the projectiles the sword will shoot
        Item.shootSpeed = 14.25f; // Speed of the projectiles the sword will shoot

        // If you want melee speed to only affect the swing speed of the weapon and not the shoot speed (not recommended)
        // Item.attackSpeedOnlyAffectsWeaponAnimation = true;

        // Normally shooting a projectile makes the player face the projectile, but if you don't want that (like the beam sword) use this line of code
        // Item.ChangePlayerDirectionOnShoot = false;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (shotCounter <= 0)
        {
            Vector2 newVelocity = velocity.RotatedBy(MathHelper.ToRadians(5.5f));
            SoundEngine.PlaySound(SoundID.Item90, player.position);

            Projectile.NewProjectileDirect(source, position, newVelocity, type, (int)(damage * 0.85f), knockback, player.whoAmI);
            shotCounter = 2;
        }
        else if (shotCounter == 2)
        {
            Vector2 new2Velocity = velocity.RotatedBy(MathHelper.ToRadians(0f));
            SoundEngine.PlaySound(SoundID.Item90, player.position);

            Projectile.NewProjectileDirect(source, position, new2Velocity, type, (int)(damage * 0.85f), knockback, player.whoAmI);
            shotCounter = 3;
        }
        else if (shotCounter == 3)
        {
            Vector2 new3Velocity = velocity.RotatedBy(MathHelper.ToRadians(-5.5f));
            SoundEngine.PlaySound(SoundID.Item90, player.position);

            Projectile.NewProjectileDirect(source, position, new3Velocity, type, (int)(damage * 0.85f), knockback, player.whoAmI);
            shotCounter = 0;
        }

        return false;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient(ItemID.Cutlass);
        recipe.AddIngredient<PyriteBar>(12);
        recipe.AddIngredient(ItemID.FallenStar, 3);

        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }
}