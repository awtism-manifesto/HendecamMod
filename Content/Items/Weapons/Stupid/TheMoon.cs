using HendecamMod.Common.Systems;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Accessories;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using HendecamMod.Networking;
using HendecamMod.Networking.Packets;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Stupid;

public class TheMoon : ModItem
{
    public float LobotometerCost = 18f;

    public override void SetDefaults()
    {
        Item.width = 33;
        Item.height = 33;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = 42;
        Item.useAnimation = 42;
        Item.autoReuse = true;
        Item.DamageType = GetInstance<StupidDamage>();
        Item.damage = 1230;
        Item.knockBack = 35;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.ArmorPenetration = 35;
        Item.value = 4250000;
        Item.rare = ItemRarityID.Red;
        Item.UseSound = SoundID.Item1;
        Item.shoot = ProjectileType<TheFuckingMoon>();
        Item.shootSpeed = 16f;
    }

    public override bool CanUseItem(Player player)
    {
        return !TheFuckingMoon.AnyActive() && !TheFuckingMoon.IsSpawnPending();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || TheFuckingMoon.AnyActive() || TheFuckingMoon.IsSpawnPending())
            return false;

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            TheFuckingMoon.MarkSpawnPending();
            NetSystem.SendPacket(CelestialSpawnPacket.Request(false, Main.MouseWorld, damage, knockback, LobotometerCost));
            return false;
        }

        player.GetModPlayer<LobotometerPlayer>().AddLobotometer(LobotometerCost);
        Projectile.NewProjectile(source, position, Vector2.Zero, type, damage, knockback, player.whoAmI, 0f, Main.MouseWorld.X, Main.MouseWorld.Y);
        return false;
    }

    public override Color? GetAlpha(Color lightColor)
    {
        return Color.White;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<LunarGem>(100);
        recipe.AddIngredient<FragmentFlatEarth>(10);
        recipe.AddIngredient(ItemID.LunarBar, 8);
        recipe.AddTile(TileID.LunarCraftingStation);
        recipe.Register();
    }
}