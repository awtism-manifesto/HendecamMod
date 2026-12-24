using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Magic;

public class PlasmaRifle2 : ModItem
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
        Item.rare = ItemRarityID.LightPurple;
        Item.value = 1395000;
        Item.useTime = 17;
        Item.useAnimation = 17;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.autoReuse = true;
        Item.UseSound = SoundID.Item92;
        Item.DamageType = DamageClass.Magic;
        Item.damage = 55;
        Item.knockBack = 4.5f;
        Item.noMelee = true;
        Item.ArmorPenetration = 15;
        Item.mana = 10;
        Item.noUseGraphic = true;
        Item.shoot = ProjectileType<PlasmaLaser>();
        Item.shootSpeed = 13.5f;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<PlasmaRifle>();
        recipe.AddIngredient<PlutoniumBar>(15);
        recipe.AddTile(TileID.MythrilAnvil);
        recipe.Register();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
        Vector2 muzzleOffset = Vector2.Normalize(velocity) * 10f;
        position += muzzleOffset;

        Projectile.NewProjectileDirect(source, position, velocity, type, damage, knockback, player.whoAmI, 1f);
        return false;
    }

    public override void UseStyle(Player player, Rectangle heldItemFrame)
    {
        if (player.ItemAnimationJustStarted)
        {
            HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();

            modPlayer.recoilFront = 0.125f;
            modPlayer.recoilBack = 0.125f;
        }
        PlasmaRifle.Hold(player);
    }

    public override void HoldStyle(Player player, Rectangle heldItemFrame)
    {
        PlasmaRifle.Hold(player);
    }

    public override Vector2? HoldoutOffset()
    {
        return new Vector2(12f, -14f);
    }
}