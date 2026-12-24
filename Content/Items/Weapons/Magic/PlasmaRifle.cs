using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using System.Collections.Generic;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Magic;

public class PlasmaRifle : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        FrontGunLayer.RegisterData(Item.type);

    }
    public override void SetDefaults()
    {
        Item.width = 62;
        Item.height = 32;
        Item.scale = 0.825f;
        Item.rare = ItemRarityID.Green;
        Item.value = 152500;
        Item.useTime = 21;
        Item.useAnimation = 21;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.autoReuse = true;
        Item.UseSound = SoundID.Item92;
        Item.DamageType = DamageClass.Magic;
        Item.damage = 20;
        Item.knockBack = 4.5f;
        Item.noMelee = true;
        Item.ArmorPenetration = 10;
        Item.mana = 8;
        Item.noUseGraphic = true;
        Item.shoot = ModContent.ProjectileType<PlasmaLaser>();

        Item.shootSpeed = 12.5f;
    }
    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();

        recipe.AddIngredient<UraniumBar>(15);
        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
        const int NumProjectiles = 1;
        Vector2 muzzleOffset = Vector2.Normalize(velocity) * 10f;
        position += muzzleOffset;
        for (int i = 0; i < NumProjectiles; i++)
        {
            Vector2 newVelocity = velocity;//fornow
            Projectile.NewProjectileDirect(source, position, newVelocity, type, damage, knockback, player.whoAmI);
        }

        return false;
    }
    public static void Hold(Player player)
    {
        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
        Vector2 mouse = FrontGunLayer.GetSyncedMouse(player, modPlayer);

        player.direction = mouse.X < player.Center.X ? -1 : 1;

        float rotation = ((mouse - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction) * player.direction).ToRotation();
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation * player.gravDir - modPlayer.recoilFront * player.direction - MathHelper.PiOver2 * player.direction);
        player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, rotation * player.gravDir - modPlayer.recoilBack * player.direction - MathHelper.PiOver2 * player.direction);
    }

    public override void UseStyle(Player player, Rectangle heldItemFrame)
    {
        if (player.ItemAnimationJustStarted)
        {
            HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();

            modPlayer.recoilFront = 0.125f;
            modPlayer.recoilBack = 0.125f;
        }
        Hold(player);
    }
    public override void HoldStyle(Player player, Rectangle heldItemFrame)
    {
        Hold(player);
    }
    public override Vector2? HoldoutOffset()
    {
        return new Vector2(12f, -14f);
    }
}