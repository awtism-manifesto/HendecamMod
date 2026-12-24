using HendecamMod.Common.Systems.Players;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Buffs;
using HendecamMod.Content.Projectiles;
using Terraria.Audio;
using Terraria.DataStructures;

namespace HendecamMod.Content.Items.Weapons.Magic;

public class MechanicalMurdergun : ModItem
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
        Item.scale = 1f;
        Item.rare = ItemRarityID.Pink;
        Item.value = 339000;
        Item.useTime = 12;
        Item.useAnimation = 12;
        Item.useStyle = ItemUseStyleID.Shoot;
        Item.autoReuse = true;
        Item.UseSound = SoundID.Item67;
        Item.DamageType = DamageClass.Magic;
        Item.damage = 60;
        Item.knockBack = 3.5f;
        Item.noMelee = true;
        Item.ArmorPenetration = 20;
        Item.mana = 10;
        Item.noUseGraphic = true;
        Item.shoot = ProjectileType<MechanicalBeam>();
        Item.shootSpeed = 13.25f;
    }

    public override bool AltFunctionUse(Player player)
    {
        return !player.HasBuff(BuffType<DroneSwarmCooldown>())
            && player.ownedProjectileCounts[ProjectileType<MechanicalProbe>()] == 0;
    }

    public override bool CanUseItem(Player player)
    {
        Item.UseSound = player.altFunctionUse == 2 ? null : SoundID.Item67;
        return true;
    }

    public override void ModifyManaCost(Player player, ref float reduce, ref float mult)
    {
        if (player.altFunctionUse == 2)
            mult = 0f;
    }

    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        int probeType = ProjectileType<MechanicalProbe>();

        if (player.altFunctionUse == 2)
        {
            if (player.ownedProjectileCounts[probeType] > 0)
                return false;

            SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/ActivatedTurboCharge")
            {
                Volume = 2.67f,
                PitchVariance = 0.2f,
                MaxInstances = 3,
            }, player.Center);

            for (int i = 0; i < 5; i++)
            {
                Projectile.NewProjectile(source, player.Center, Vector2.Zero, probeType, damage, knockback, player.whoAmI, i);
            }

            return false;
        }

        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();

        Vector2 muzzleOffset = Vector2.Normalize(velocity) * 10f;
        position += muzzleOffset;

        Vector2 mouse = modPlayer.MousePosition;
        bool hasProbes = false;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.owner != player.whoAmI || proj.type != probeType || proj.timeLeft <= 24)
                continue;

            hasProbes = true;
            Vector2 probeDir = (mouse - proj.Center).SafeNormalize(velocity.SafeNormalize(Vector2.UnitX));
            Vector2 probeVel = (probeDir * velocity.Length()).RotatedByRandom(MathHelper.ToRadians(2.33f));
            probeVel *= 1f - Main.rand.NextFloat(0.15f);

            Projectile.NewProjectile(
                source,
                proj.Center + probeDir * 14f,
                probeVel,
                type,
                (int)(damage * 0.35f),
                knockback * 0.5f,
                player.whoAmI,
                1f
            );

            proj.localAI[0] = 1f;
        }

        Vector2 newVelocity = velocity.RotatedByRandom(MathHelper.ToRadians(2.33f));
        newVelocity *= 1f - Main.rand.NextFloat(0.2f);
        Projectile.NewProjectile(source, position, newVelocity, type, damage, knockback, player.whoAmI, hasProbes ? 1f : 0f);

        return false;
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient(ItemID.LaserRifle);
        recipe.AddIngredient(ItemID.HallowedBar, 12);
        recipe.AddIngredient(ItemID.SoulofMight, 15);
        if (ModLoader.TryGetMod("Split", out Mod sp) && sp.TryFind("ElementOfDeath", out ModItem elementOfDeath))
            recipe.AddIngredient(elementOfDeath.Type);
        recipe.AddTile(TileID.MythrilAnvil);
        recipe.Register();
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

        if (player.ItemAnimationJustStarted)
        {
            HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
            modPlayer.recoilFront = 0.125f;
        }

    }

    public override void HoldStyle(Player player, Rectangle heldItemFrame)
    {
        Hold(player);
    }

    public override Vector2? HoldoutOffset()
    {
        return new Vector2(6f, -20f);
    }
}