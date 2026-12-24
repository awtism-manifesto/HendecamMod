using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using HendecamMod.Content.Tiles.Furniture;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Magic;

public class PlasmaRifle3 : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        FrontGunLayer.RegisterData(Item.type);

        if (ModLoader.TryGetMod("CalamityMod", out Mod Cal) && Cal.TryFind("PlasmaRifle", out ModItem PlasmaRifle))
        {
            ItemID.Sets.ShimmerTransformToItem[Type] = PlasmaRifle.Type;
        }
    }

    public override void SetDefaults()
    {
        Item.width = 62;
        Item.height = 32;
        Item.scale = 0.83f;
        Item.rare = ItemRarityID.Red;
        Item.value = 1950000;
        Item.useTime = 12;
        Item.useAnimation = 12;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.autoReuse = true;
        Item.UseSound = SoundID.Item92;
        Item.DamageType = DamageClass.Magic;
        Item.damage = 70;
        Item.knockBack = 6.5f;
        Item.noMelee = true;
        Item.ArmorPenetration = 20;
        Item.mana = 12;
        Item.noUseGraphic = true;
        Item.shoot = ProjectileType<PlasmaLaser>();
        Item.shootSpeed = 16.5f;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<PlasmaRifle2>();
        recipe.AddIngredient<AstatineBar>(18);
        recipe.AddTile<CultistCyclotronPlaced>();
        recipe.Register();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {

        Vector2 muzzleOffset = Vector2.Normalize(velocity) * 10f;
        position += muzzleOffset;
        Vector2 newVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(2.22f));

        Projectile.NewProjectileDirect(source, position, newVelocity, type, damage, knockback, player.whoAmI, 2f);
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