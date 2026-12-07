using HendecamMod.Common.Systems;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Items.Placeables;
using HendecamMod.Content.Projectiles.Items.VapeProjectiles;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.DataStructures;
using static HendecamMod.Content.Items.Accessories.IronLung;

namespace HendecamMod.Content.Items.Weapons.VapeItems;


public class ThoriumVape : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 33;
        Item.height = 33;

        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = 9;
        Item.useAnimation = 27;
        Item.autoReuse = true;
        Item.reuseDelay = 9;
        Item.DamageType = GetInstance<StupidDamage>();
        Item.damage = 18;
        Item.knockBack = 0.2f;
        Item.noMelee = true; // This makes it so the item doesn't do damage to enemies (the projectile does that).
       

        Item.value = Item.sellPrice(silver: 111);
        Item.rare = ItemRarityID.Blue;
        Item.UseSound = new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/VapeSound")
        {
            Volume = 2.67f,
            PitchVariance = 0.2f,
            MaxInstances = 3,
        };

        Item.shoot = ProjectileType<ThoriumVapeSmoke>(); // ID of the projectiles the sword will shoot
        Item.shootSpeed = 8.3f; // Speed of the projectiles the sword will shoot

       
    }
    public float LobotometerCost = 2f;
    public override bool? UseItem(Player player)
    {
        if (player.whoAmI == Main.myPlayer)
        {
            player.GetModPlayer<LobotometerPlayer>()
                  .AddLobotometer(LobotometerCost);
        }
        return base.UseItem(player);
    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        const int NumProjectiles = 1; // The number of projectiles that this gun will shoot.
        if (player.GetModPlayer<IronLungPlayer>().IronLungs == false)
        {
            for (int i = 0; i < NumProjectiles; i++)
            {
                // Rotate the velocity randomly by 30 degrees at max.
                Vector2 newVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(5.6f));

                // Decrease velocity randomly for nicer visuals.
                newVelocity *= 1f - Main.rand.NextFloat(0.22f);

                // Create a projectile.
                Projectile.NewProjectileDirect(source, position, newVelocity, type, damage, knockback, player.whoAmI);
            }

            return false; // Return false because we don't want tModLoader to shoot projectile
        }
        else return true;
    }
    public override Vector2? HoldoutOffset()
    {
        return new Vector2(-1.83f, 6f);
    }
    public override void AddRecipes()
    {
        if (!ModLoader.TryGetMod("ThoriumMod", out Mod ThorMerica))
        {
            Recipe recipe = CreateRecipe();
            recipe.AddIngredient(ItemID.AlphabetStatueT, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueH, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueO, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueR, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueI, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueU, 1);
            recipe.AddIngredient(ItemID.AlphabetStatueM, 1);
            recipe.AddIngredient<VapeKit>();
            recipe.AddTile(TileID.Anvils);
            recipe.Register();
        }

        if (ModLoader.TryGetMod("ThoriumMod", out Mod Thor2Merica) && ThorMerica.TryFind("ThoriumBar", out ModItem ThoriumBar))
        {
            Recipe
           brecipe = CreateRecipe();
            brecipe.AddIngredient(ThoriumBar.Type, 15);
            brecipe.AddIngredient<VapeKit>();
            brecipe.AddTile(TileID.Anvils);
            brecipe.Register();
        }

    }
}