using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Items.Weapons.Ammo;
using HendecamMod.Content.Projectiles.Items;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Multiclass;

public class AbyssWaster : ModItem
{
    private static readonly int[] RequiredAmmos = [AmmoID.Bullet, AmmoID.Arrow, AmmoID.Rocket, AmmoID.Dart];

    private int burstStep;

    public override void SetStaticDefaults()
    {
        FrontGunLayer.RegisterData(Item.type);
        Item.ResearchUnlockCount = 1;
    }

    public override void SetDefaults()
    {
        Item.width = 86;
        Item.height = 30;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.useTime = 6;
        Item.useAnimation = 18;
        Item.reuseDelay = 20;
        Item.autoReuse = true;
        Item.noMelee = true;
        Item.DamageType = GetInstance<OmniDamage>();
        Item.damage = 1;
        Item.knockBack = 6f;
        Item.ArmorPenetration = 15;
        Item.value = Item.buyPrice(platinum: 1);
        Item.rare = ItemRarityID.Red;
        Item.shoot = ProjectileType<AbyssWasterProj>();
        Item.shootSpeed = 14f;
        Item.useAmmo = AmmoID.None;
        Item.mana = 0;
        Item.noUseGraphic = true;
    }

    public override bool CanUseItem(Player player)
    {
        for (int i = 0; i < RequiredAmmos.Length; i++)
        {
            if (!TryFindAmmo(player, RequiredAmmos[i], out _))
                return false;
        }

        return HasEnoughMana(player, 10);
    }

    public override void ModifyWeaponDamage(Player player, ref StatModifier damage)
    {
        float ammoSum = 0f;
        int found = 0;

        for (int i = 0; i < RequiredAmmos.Length; i++)
        {
            if (TryFindAmmo(player, RequiredAmmos[i], out Item ammo))
            {
                ResolveAmmo(ammo, player, out _, out StatModifier ammoMod, out _);
                ammoSum += ammo.damage > 0 ? ammoMod.ApplyTo(ammo.damage) : 10f;
                found++;
            }
        }

        if (found == 0)
            return;

        damage.Base += ammoSum - 1f;
    }

    public override void ModifyWeaponKnockback(Player player, ref StatModifier knockback)
    {
        float kbSum = 0f;
        int count = 0;

        for (int i = 0; i < RequiredAmmos.Length; i++)
        {
            if (TryFindAmmo(player, RequiredAmmos[i], out Item ammo))
            {
                ResolveAmmo(ammo, player, out _, out _, out float bonusKb);
                float kb = ammo.knockBack + bonusKb;
                if (kb > 0f)
                {
                    kbSum += kb;
                    count++;
                }
            }
        }

        if (count > 0)
            knockback.Base += kbSum / count - Item.knockBack;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.ItemAnimationJustStarted)
            burstStep = 0;

        if (burstStep >= 3)
            return false;

        Item[] chosen = new Item[4];
        for (int i = 0; i < 4; i++)
        {
            if (!TryFindAmmo(player, RequiredAmmos[i], out chosen[i]))
            {
                player.itemAnimation = 0;
                player.itemTime = 0;
                return false;
            }
        }

        if (!player.CheckMana(Item, 10, pay: true))
        {
            player.itemAnimation = 0;
            player.itemTime = 0;
            return false;
        }

        player.manaRegenDelay = (int)player.maxRegenDelay;

        int[] projTypes = new int[4];
        float extraSpeed = 0f;
        for (int i = 0; i < 4; i++)
        {
            projTypes[i] = ResolveAmmo(chosen[i], player, out float bonusSpeed, out _, out _);
            extraSpeed += chosen[i].shootSpeed + bonusSpeed;
            ConsumeOne(player, chosen[i], projTypes[i]);
        }

        int set = burstStep++;

        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
        float recoil = 0.1f + 0.2f * set;
        modPlayer.recoilFront = recoil;
        modPlayer.recoilBack = recoil;

        int count = 5 - set;
        float spacing = set == 0 ? 18f : set == 1 ? 14f : 10f;
        float spreadRad = MathHelper.ToRadians(set == 0 ? 50f : set == 1 ? 40f : 30f);
        float mult = set == 0 ? 1f : set == 1 ? 1.25f : 1.66f;

        Vector2 dir = velocity.SafeNormalize(Vector2.UnitX);
        float speed = (velocity.Length() + extraSpeed * 0.25f) * mult;
        int shotDamage = (int)(damage * mult);

        if (!Main.dedServ)
        {
            float pitch = -0.1f + set * 0.16f;
            SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/ThiccShotgun") { Volume = 0.1f, Pitch = pitch, MaxInstances = 10 }, position);
            SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/AmmoGun2") { Volume = 0.125f, Pitch = pitch, MaxInstances = 10 }, position);
            SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/AmmoGun1") { Volume = 0.075f, Pitch = pitch, MaxInstances = 10 }, position);
        }

        Vector2 spawnBase = player.MountedCenter;
        spawnBase.Y -= 5f;
        spawnBase = player.RotatedRelativePoint(spawnBase, true);

        Vector2 muzzle = dir * 28f;
        if (Collision.CanHit(spawnBase, 0, 0, spawnBase + muzzle, 0, 0))
            spawnBase += muzzle;

        Vector2 perp = dir.RotatedBy(MathHelper.PiOver2);
        float halfCount = (count - 1) * 0.5f;

        for (int i = 0; i < count; i++)
        {
            Vector2 offsetSpawn = perp * ((i - halfCount) * spacing);
            Vector2 spawnPos = Collision.CanHit(spawnBase, 0, 0, spawnBase + offsetSpawn, 0, 0)
                ? spawnBase + offsetSpawn
                : spawnBase;

            float t = count > 1 ? (i / (float)(count - 1)) - 0.5f : 0f;
            Vector2 shotVel = dir.RotatedBy(t * spreadRad) * speed;

            Projectile proj = Projectile.NewProjectileDirect(source, spawnPos, shotVel, type, shotDamage, knockback, player.whoAmI, set);
            if (proj.ModProjectile is AbyssWasterProj abyss)
                abyss.Setup(set, projTypes[0], projTypes[1], projTypes[2], projTypes[3]);
        }

        return false;
    }

    private bool HasEnoughMana(Player player, int amount)
    {
        if (player.CheckMana(Item, amount, pay: false))
            return true;

        if (!player.manaFlower)
            return false;

        for (int i = 0; i < 58; i++)
        {
            Item item = player.inventory[i];
            if (!item.IsAir && item.stack > 0 && item.healMana > 0)
                return true;
        }

        return false;
    }

    private int ResolveAmmo(Item ammo, Player player, out float bonusSpeed, out StatModifier dmgMod, out float bonusKb)
    {
        int projType = ammo.shoot;
        bonusSpeed = 0f;
        dmgMod = StatModifier.Default;
        bonusKb = 0f;

        if (ammo.ammo == AmmoID.Rocket
            && AmmoID.Sets.SpecificLauncherAmmoProjectileMatches.TryGetValue(ItemID.RocketLauncher, out Dictionary<int, int> rocketMap)
            && rocketMap.TryGetValue(ammo.type, out int rocketProj)
            && rocketProj > ProjectileID.None)
        {
            projType = rocketProj;
        }

        ItemLoader.PickAmmo(Item, ammo, player, ref projType, ref bonusSpeed, ref dmgMod, ref bonusKb);
        return projType;
    }

    private void ConsumeOne(Player player, Item ammo, int projType)
    {
        bool endless = !ammo.consumable
            || ammo.type == ItemType<CIAJournalismAward>()
            || ammo.stack >= 3996
            || player.IsAmmoFreeThisShot(Item, ammo, projType);

        if (endless)
            return;

        ItemLoader.OnConsumeAmmo(Item, ammo, player);
        ammo.stack--;
        if (ammo.stack <= 0)
            ammo.TurnToAir();
    }

    private static bool TryFindAmmo(Player player, int ammoType, out Item found)
    {
        for (int i = 54; i < 58; i++)
        {
            Item item = player.inventory[i];
            if (!item.IsAir && item.stack > 0 && item.ammo == ammoType)
            {
                found = item;
                return true;
            }
        }

        for (int i = 0; i < 54; i++)
        {
            Item item = player.inventory[i];
            if (!item.IsAir && item.stack > 0 && item.ammo == ammoType)
            {
                found = item;
                return true;
            }
        }

        found = null;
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
        Hold(player);
    }

    public override void HoldStyle(Player player, Rectangle heldItemFrame)
    {
        Hold(player);
    }

    public override Vector2? HoldoutOffset() => new Vector2(40f, -10f);
}