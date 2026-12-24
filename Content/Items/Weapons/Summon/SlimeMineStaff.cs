using HendecamMod.Common.Systems;
using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Buffs;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Projectiles;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Summon;

public class SlimeMineStaff : ModItem
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.GamepadWholeScreenUseRange[Item.type] = true; // This lets the player target anywhere on the whole screen while using a controller
        ItemID.Sets.LockOnIgnoresCollision[Item.type] = true;

        ItemID.Sets.StaffMinionSlotsRequired[Type] = 0.5f;
    }

    public override void SetDefaults()
    {
        Item.damage = 64;
        Item.knockBack = 10f;
        Item.mana = 8; // mana cost
        Item.width = 32;
        Item.height = 32;
        Item.useTime = 48;
        Item.useAnimation = 48;
        Item.useStyle = ItemUseStyleID.Swing; // how the player's arm moves when using the item
        Item.value = Item.sellPrice(gold: 7);
        Item.rare = ItemRarityID.Green;
        Item.UseSound = SoundID.DD2_PhantomPhoenixShot; // What sound should play when using the item
        Item.buffType = BuffType<SlimeMinesBuff>();

        // These below are needed for a minion weapon
        Item.noMelee = true; // this item doesn't do any melee damage
        Item.DamageType = GetInstance<MagicSummonDamage>();

        // No buffTime because otherwise the item tooltip would say something like "1 minute duration"
        Item.shoot = ProjectileType<SlimeMine>(); // This item creates the minion projectile
    }
    
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
       
        player.AddBuff(Item.buffType, 2);

       
        var projectile = Projectile.NewProjectileDirect(source, position, velocity, type, damage, knockback, Main.myPlayer);
        projectile.originalDamage = Item.damage;


        
            SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/MineBeepx3")
            {
                Volume = 0.45f,
                Pitch = 0f,
                MaxInstances = 100,
            });
        
       


        return false;
    }
    public override bool CanUseItem(Player player)
    {
        var modplayer = player.GetHCPlayer();

        return modplayer.lastSlotsMinion < player.maxMinions; //Shoutout to gabehaswon x2, this weapon now finally works as intended after a full year of being forgotten about
    }
    public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
    {
        // Here you can change where the minion is spawned. Most vanilla minions spawn at the cursor position
        position = Main.MouseWorld;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();

        recipe.AddIngredient<KingslayerBar>(12);
        recipe.AddIngredient(ItemID.Dynamite, 25);
        recipe.AddTile(TileID.Solidifier);
        recipe.Register();
    }
}