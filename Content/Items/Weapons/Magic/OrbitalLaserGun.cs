using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Items.Weapons.Multiclass;
using HendecamMod.Content.Projectiles;
using HendecamMod.Content.Tiles.Furniture;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Magic;

public class OrbitalLaserGun : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 62;
        Item.height = 32;
        Item.scale = 1.1f;
        Item.rare = ItemRarityID.Red;
        Item.value = 15950000;

        Item.DefaultToMagicWeapon(ProjectileType<OrbitalRayWarn>(), 99, 1f, true);
        Item.damage = 185;
        Item.knockBack = 2f;
        Item.mana = 100;
        Item.ArmorPenetration = 80;
        Item.UseSound = SoundID.Item67;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        float angle = MathHelper.PiOver2 + Main.rand.NextFloat(-0.07f, 0.07f);
        Projectile.NewProjectile(source, Main.MouseWorld, Vector2.Zero, type, damage, knockback, player.whoAmI, 45f, angle);
        return false;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient(ItemID.LaserMachinegun);
        recipe.AddIngredient<TheAirFlare>();
        recipe.AddIngredient<TedGun>();
        recipe.AddIngredient<FissionDrive>();
        recipe.AddIngredient(ItemID.FragmentNebula, 12);

        if (ModLoader.TryGetMod("Macrocosm", out Mod macrocosm) && macrocosm.TryFind("DianiteBar", out ModItem dianiteBar))
            recipe.AddIngredient(dianiteBar.Type, 5);

        if (ModLoader.TryGetMod("CalamityMod", out Mod calamity) && calamity.TryFind("CosmiliteBar", out ModItem cosmiliteBar))
            recipe.AddIngredient(cosmiliteBar.Type, 5);

        recipe.AddTile<CultistCyclotronPlaced>();
        recipe.Register();
    }

    public override Vector2? HoldoutOffset() => new Vector2(-1f, -1f);
}