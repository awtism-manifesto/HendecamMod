using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;


namespace HendecamMod.Content.Items.Weapons.Melee; // adding everything into the same code file cuz its easier, mirrorman if you see this abomination of a file im sorry


public class DawnsEnd : ModItem
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    }

    public override void SetDefaults()
    {
        Item.damage = 21;
        Item.knockBack = 3.5f;
        Item.useStyle = ItemUseStyleID.Rapier;
        Item.useAnimation = 17;
        Item.useTime = 17;
        Item.width = 32;
        Item.height = 32;
        Item.UseSound = SoundID.Item1;
        Item.DamageType = DamageClass.Melee;
        Item.autoReuse = false;
        Item.noUseGraphic = true;
        Item.noMelee = true;
        Item.rare = ItemRarityID.Green;
        Item.value = Item.sellPrice(0, 1, 76, 50);
        Item.shoot = ModContent.ProjectileType<DawnsEndStab>();
        Item.shootSpeed = 3.33f;
    }
    public override void AddRecipes()
    {

        Recipe recipe = CreateRecipe();
        recipe.AddIngredient(ItemID.DemoniteBar, 10);
        recipe.AddIngredient(ItemID.ShadowScale, 8);
        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }

    public override bool AltFunctionUse(Player player)
    {
        return true;
    }
    public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
    {


        if (type == ModContent.ProjectileType<DawnsEndStab>())
        {
            damage = (int)(damage * 1.5f);
        }

    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.altFunctionUse == 2)
        {
            int proj = Projectile.NewProjectile(source, position, velocity * 3.5f, ModContent.ProjectileType<DawnsEndThrown>(), (int)(damage * 0.67f), (int)(knockback * 0.99f), player.whoAmI);
            Main.projectile[proj].GetGlobalProjectile<DawnsEndComboSetup>().fromtheDawnsEnd = true;


            return false;
        }
        else
        {
            int proj = Projectile.NewProjectile(source, position, velocity, type, damage, knockback, player.whoAmI);
            Main.projectile[proj].GetGlobalProjectile<DawnsEndCombo>().fromDawnsEnd = true;
            Main.projectile[proj].GetGlobalProjectile<DawnsEndComboSetup>().fromtheDawnsEnd = false;
            return false;
        }
    }
}

 public class DawnsEndStab : ModProjectile
{
    public const int FadeInDuration = 8;
    public const int FadeOutDuration = 5;

    public const int TotalDuration = 16;

    // The "width" of the blade
    public float CollisionWidth => 10f * Projectile.scale;

    public int Timer
    {
        get => (int)Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    public override void SetDefaults()
    {
        Projectile.Size = new Vector2(18); // This sets width and height to the same value (important when projectiles can rotate)
        Projectile.aiStyle = -1; // Use our own AI to customize how it behaves, if you don't want that, keep this at ProjAIStyleID.ShortSword. You would still need to use the code in SetVisualOffsets() though
        Projectile.friendly = true;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.scale = 1f;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.ownerHitCheck = true; // Prevents hits through tiles. Most melee weapons that use projectiles have this
        Projectile.extraUpdates = 1; // Update 1+extraUpdates times per tick
        Projectile.timeLeft = 360; // This value does not matter since we manually kill it earlier, it just has to be higher than the duration we use in AI
        Projectile.hide = true; // Important when used alongside player.heldProj. "Hidden" projectiles have special draw conditions
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (!target.HasBuff(ModContent.BuffType<DawnsEndSetupDebuff>()))
        {

            Vector2 Peanits = target.Center;
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits,
            new Vector2(1, 0).RotatedBy((Peanits).DirectionTo(Projectile.Center).ToRotation()),
            ModContent.ProjectileType<CorruptVortex>(), (int)(Projectile.damage * 0.67f), Projectile.knockBack, Projectile.owner);
        }

    }
    public override void AI()
    {
        Player player = Main.player[Projectile.owner];

        Timer += 1;
        if (Timer >= TotalDuration)
        {
            // Kill the projectile if it reaches it's intended lifetime
            Projectile.Kill();
            return;
        }
        else
        {
            // Important so that the sprite draws "in" the player's hand and not fully in front or behind the player
            player.heldProj = Projectile.whoAmI;
        }

        // Fade in and out
        // GetLerpValue returns a value between 0f and 1f - if clamped is true - representing how far Timer got along the "distance" defined by the first two parameters
        // The first call handles the fade in, the second one the fade out.
        // Notice the second call's parameters are swapped, this means the result will be reverted
        Projectile.Opacity = Utils.GetLerpValue(0f, FadeInDuration, Timer, clamped: true) * Utils.GetLerpValue(TotalDuration, TotalDuration - FadeOutDuration, Timer, clamped: true);

        // Keep locked onto the player, but extend further based on the given velocity (Requires ShouldUpdatePosition returning false to work)
        Vector2 playerCenter = player.RotatedRelativePoint(player.MountedCenter, reverseRotation: false, addGfxOffY: false);
        Projectile.Center = playerCenter + Projectile.velocity * (Timer - 1f);

        // Set spriteDirection based on moving left or right. Left -1, right 1
        Projectile.spriteDirection = (Vector2.Dot(Projectile.velocity, Vector2.UnitX) >= 0f).ToDirectionInt();

        // Point towards where it is moving, applied offset for top right of the sprite respecting spriteDirection
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2 - MathHelper.PiOver4 * Projectile.spriteDirection;

        // The code in this method is important to align the sprite with the hitbox how we want it to
        SetVisualOffsets();
    }

    private void SetVisualOffsets()
    {
        // 32 is the sprite size (here both width and height equal)
        const int HalfSpriteWidth = 40 / 2;
        const int HalfSpriteHeight = 40 / 2;

        int HalfProjWidth = Projectile.width / 2;
        int HalfProjHeight = Projectile.height / 2;

        // Vanilla configuration for "hitbox in middle of sprite"
        DrawOriginOffsetX = 0;
        DrawOffsetX = -(HalfSpriteWidth - HalfProjWidth);
        DrawOriginOffsetY = -(HalfSpriteHeight - HalfProjHeight);

        
    }

    public override bool ShouldUpdatePosition()
    {
        // Update Projectile.Center manually
        return false;
    }

    public override void CutTiles()
    {
        // "cutting tiles" refers to breaking pots, grass, queen bee larva, etc.
        DelegateMethods.tilecut_0 = TileCuttingContext.AttackProjectile;
        Vector2 start = Projectile.Center;
        Vector2 end = start + Projectile.velocity.SafeNormalize(-Vector2.UnitY) * 10f;
        Utils.PlotTileLine(start, end, CollisionWidth, DelegateMethods.CutTiles);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        // "Hit anything between the player and the tip of the sword"
        // shootSpeed is 2.1f for reference, so this is basically plotting 12 pixels ahead from the center
        Vector2 start = Projectile.Center;
        Vector2 end = start + Projectile.velocity * 6.66f;
        float collisionPoint = 0f; // Don't need that variable, but required as parameter
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, CollisionWidth, ref collisionPoint);
    }
}
public class DawnsEndThrown : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 30;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 600;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
        Projectile.extraUpdates = 1;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {


        Vector2 Peanits = target.Center;
        Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits,
        new Vector2(1, 0).RotatedBy((Peanits).DirectionTo(Projectile.Center).ToRotation()),
        ModContent.ProjectileType<CorruptVortex>(), (int)(Projectile.damage * 0.425f), Projectile.knockBack, Projectile.owner);

    }
    public override void AI()
    {

        Projectile.rotation += 0.17f;
        Projectile.ai[0] += 1f;
        if (Projectile.ai[0] >= 21f)
        {
            Projectile.ai[0] = 21f;
            Projectile.velocity.Y += 0.1775f;
        }
        if (Projectile.velocity.Y > 15f)
        {
            Projectile.velocity.Y = 16f;
        }
    }
}
public class CorruptVortex : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 45;
        Projectile.height = 45;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 6;
        Projectile.timeLeft = 45;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.extraUpdates = 1;
        Projectile.scale = 0.75f;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 22;
    }

    public override void AI()
    {

        Projectile.rotation += 0.435f;
        Projectile.velocity *= 0f;

        if (Projectile.timeLeft < 35)
        {
            Projectile.scale = 0.9f;

        }
        if (Projectile.timeLeft < 30)
        {
            Projectile.scale = 1.05f;
            Projectile.Resize(55, 55);
        }
        if (Projectile.timeLeft < 24)
        {
            Projectile.scale = 1.25f;

        }
        if (Projectile.timeLeft < 18)
        {
            Projectile.scale = 0.85f;
            Projectile.Resize(40, 40);
        }
        if (Projectile.timeLeft < 11)
        {
            Projectile.scale = 0.65f;

        }
        if (Projectile.timeLeft < 5)
        {
            Projectile.scale = 0.4f;
            Projectile.Resize(15, 15);
        }

    }
}
public class CorruptVortexBig : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 80;
        Projectile.height = 80;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 10;
        Projectile.timeLeft = 60;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.extraUpdates = 1;
        Projectile.scale = 0.9f;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 18;
    }

    public override void AI()
    {

        Projectile.rotation += 0.595f;
        Projectile.velocity *= 0f;

        if (Projectile.timeLeft < 53)
        {
            Projectile.scale = 1.05f;

        }
        if (Projectile.timeLeft < 47)
        {
            Projectile.scale = 1.2f;
            Projectile.Resize(95, 95);
        }
        if (Projectile.timeLeft < 40)
        {
            Projectile.scale = 1.35f;

        }
        if (Projectile.timeLeft < 33)
        {
            Projectile.scale = 1.05f;
            Projectile.Resize(75, 75);
        }
        if (Projectile.timeLeft < 27)
        {
            Projectile.scale = 0.9f;

        }
        if (Projectile.timeLeft < 20)
        {
            Projectile.scale = 0.8f;
            Projectile.Resize(60, 60);
        }
        if (Projectile.timeLeft < 13)
        {
            Projectile.scale = 0.75f;

        }
        if (Projectile.timeLeft < 7)
        {
            Projectile.scale = 0.48f;
            Projectile.Resize(45, 45);
        }

    }
}
public class DawnsEndComboSetup : GlobalProjectile
{
    public bool fromtheDawnsEnd;

    public override bool InstancePerEntity => true;

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {

        if (!fromtheDawnsEnd)
            return; // Only apply buff if this is a left-click setup shot

        target.AddBuff(ModContent.BuffType<DawnsEndSetupDebuff>(), 120);

    }
}


public class DawnsEndCombo : GlobalProjectile
{
    public bool fromDawnsEnd;

    public override bool InstancePerEntity => true;

    public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
    {

        if (!fromDawnsEnd)
            return; // Don't run if this isn't a right-click combo shot

        if (target.HasBuff(ModContent.BuffType<DawnsEndSetupDebuff>()))
        {
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: false, ParticleOrchestraType.NightsEdge,
              new ParticleOrchestraSettings { PositionInWorld = Main.rand.NextVector2FromRectangle(target.Hitbox) },
              projectile.owner);

            Vector2 Peanits = target.Center;
            Projectile.NewProjectile(projectile.GetSource_FromThis(), Peanits,
            new Vector2(1, 0).RotatedBy((Peanits).DirectionTo(projectile.Center).ToRotation()),
            ModContent.ProjectileType<CorruptVortexBig>(), (int)(projectile.damage * 0.75f), projectile.knockBack, projectile.owner);


        }


    }
    public override void ModifyHitNPC(Projectile projectile, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (fromDawnsEnd && target.HasBuff(ModContent.BuffType<DawnsEndSetupDebuff>()))
        {
            modifiers.SourceDamage *= 1.85f;
        }
    }

}
public class DawnsEndSetupDebuff : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = false;
    }

    public override void Update(NPC npc, ref int buffIndex)
    {

        if (Main.rand.NextBool(2))
        {
            int dust = Dust.NewDust(npc.position, npc.width, npc.height, DustID.Demonite,
                npc.velocity.X * 0.88f, npc.velocity.Y * 0.88f, 66, default, 1.95f);
            Main.dust[dust].noGravity = true;
        }

    }


}