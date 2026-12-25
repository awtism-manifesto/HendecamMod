using HendecamMod.Common.Systems;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using HendecamMod.Content.Rarities;
using HendecamMod.Content.Tiles.Furniture;
using HendecamMod.Networking;
using HendecamMod.Networking.Packets;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Stupid;

public class TheFuckingSun : ModItem
{
    public float LobotometerCost = 36f;

    public override void SetDefaults()
    {
        Item.width = 33;
        Item.height = 33;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.useTime = 66;
        Item.useAnimation = 66;
        Item.autoReuse = true;
        Item.DamageType = GetInstance<StupidDamage>();
        Item.damage = 11111;
        Item.knockBack = 333;
        Item.noMelee = true;
        Item.noUseGraphic = true;
        Item.ArmorPenetration = 999;
        Item.value = Item.buyPrice(gold: 99999);
        Item.rare = RarityType<Seizure2>();
        Item.UseSound = SoundID.Item1;
        Item.shoot = ProjectileType<TheSun>();
        Item.shootSpeed = 12.5f;
        if (ModLoader.TryGetMod("CalamityMod", out Mod CalMerica))
        {
            Item.useTime = 55;
            Item.useAnimation = 55;
        }
    }

    public override bool CanUseItem(Player player)
    {
        return !TheSun.AnyActive() && !TheSun.IsSpawnPending();
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.whoAmI != Main.myPlayer || TheSun.AnyActive() || TheSun.IsSpawnPending())
            return false;

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            TheSun.MarkSpawnPending();
            NetSystem.SendPacket(CelestialSpawnPacket.Request(true, Main.MouseWorld, damage, knockback, LobotometerCost));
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
        Recipe recipe;

        if (ModLoader.TryGetMod("CalamityMod", out Mod CalMerica)
            && CalMerica.TryFind("AshesofAnnihilation", out ModItem AshesofAnnihilation)
            && CalMerica.TryFind("AuricBar", out ModItem AuricBar)
            && CalMerica.TryFind("YharonSoulFragment", out ModItem YharonSoulFragment))
        {
            recipe = CreateRecipe();
            recipe.AddIngredient<TheMoon>();
            recipe.AddIngredient<FissionDrive>();
            recipe.AddIngredient(AshesofAnnihilation.Type, 5);
            recipe.AddIngredient(AuricBar.Type, 5);
            recipe.AddIngredient(YharonSoulFragment.Type, 10);
            recipe.AddIngredient(ItemID.FragmentSolar, 25);
            recipe.AddTile<CultistCyclotronPlaced>();
            recipe.Register();
        }
        else
        {
            recipe = CreateRecipe();
            recipe.AddIngredient<TheMoon>();
            recipe.AddIngredient<FissionDrive>(99);
            recipe.AddIngredient(ItemID.FragmentSolar, 999);
            recipe.AddTile<CultistCyclotronPlaced>();
            recipe.Register();
        }
    }
}