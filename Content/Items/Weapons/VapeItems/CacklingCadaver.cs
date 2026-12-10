using HendecamMod.Common.Systems;
using HendecamMod.Content.Buffs;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Placeables;
using HendecamMod.Content.Projectiles.Items.VapeProjectiles;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.DataStructures;
using static HendecamMod.Content.Items.Accessories.IronLung;

namespace HendecamMod.Content.Items.Weapons.VapeItems;


public class CacklingCadaver : ModItem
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
        Item.damage = 31;
        Item.knockBack = 1.15f;
        Item.noMelee = true;
        Item.ArmorPenetration = 10;

        Item.value = Item.sellPrice(silver: 343);
        Item.rare = ItemRarityID.Orange;
        Item.UseSound = new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/VapeSound")
        {
            Volume = 2.67f,
            PitchVariance = 0.2f,
            MaxInstances = 3,
        };

        Item.shoot = ProjectileType<BoneSmoke>();
        Item.shootSpeed = 10.93f;

       
    }
    public float LobotometerCost = 4f;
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
        player.AddBuff(BuffType<SkeletalDefense>(), 61);
        const int NumProjectiles = 1;
        if (player.GetModPlayer<IronLungPlayer>().IronLungs == false)
        {
            for (int i = 0; i < NumProjectiles; i++)
            {
                Vector2 newVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(5.43f));

                newVelocity *= 1f - Main.rand.NextFloat(0.26f);

                Projectile.NewProjectileDirect(source, position, newVelocity, type, damage, knockback, player.whoAmI);
            }

            return false;
        }
        else {


            for (int i = 0; i < NumProjectiles; i++)
            {
                Projectile.NewProjectileDirect(source, position, velocity, type, damage, knockback, player.whoAmI);
            }

            return false;
        
        
        }
    }
    public override Vector2? HoldoutOffset()
    {
        return new Vector2(-1.83f, 6f);
    }
    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddRecipeGroup("Iron Bar",15);
        recipe.AddIngredient(ItemID.WaterCandle, 1);
        recipe.AddIngredient(ItemID.Bone, 20);
        recipe.AddIngredient<VapeKit>();
        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }
}