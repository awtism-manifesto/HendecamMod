using HendecamMod.Content.Items.Placeables;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;


namespace HendecamMod.Content.Items.Weapons.Melee;

public class PykreteShiv : ModItem
{
    public override void SetStaticDefaults()
    {
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type] = true;
    }
    public override void SetDefaults()
    {
        Item.damage = 12;
        Item.knockBack = 2.5f;
        Item.useStyle = ItemUseStyleID.Rapier;
        Item.useAnimation = 18;
        Item.useTime = 18;
        Item.width = 32;
        Item.height = 32;
        Item.UseSound = SoundID.Item1;
        Item.DamageType = DamageClass.Melee;
        Item.autoReuse = false;
        Item.noUseGraphic = true;
        Item.noMelee = true;
        Item.rare = ItemRarityID.White;
        Item.value = Item.sellPrice(0, 0, 2, 0);
        Item.shoot = ModContent.ProjectileType<PykreteShivStab>();
        Item.shootSpeed = 2.3f;
    }

    public override bool AltFunctionUse(Player player)
    {
        return true;
    }
    public override void ModifyShootStats(Player player, ref Vector2 position, ref Vector2 velocity, ref int type, ref int damage, ref float knockback)
    {


        if (type == ModContent.ProjectileType<PykreteShivStab>())
        {
            damage = (int)(damage * 1.5f);
        }

    }
    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();

        recipe.AddIngredient<Pykrete>(21);

        recipe.AddTile(TileID.Anvils);
        recipe.Register();







    }
    public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback)
    {
        if (player.altFunctionUse == 2)
        {
            Projectile.NewProjectile(source, position, velocity * 3.25f, ModContent.ProjectileType<PykreteShivThrown>(), (int)(damage * 0.67f), knockback, player.whoAmI);
            return false;
        }
        else
        {

            return true;
        }
    }
}
public class PykreteShivStab : ModProjectile
{
    public const int FadeInDuration = 8;
    public const int FadeOutDuration = 5;

    public const int TotalDuration = 15;

    // The "width" of the blade
    public float CollisionWidth => 10f * Projectile.scale;

    public int Timer
    {
        get => (int)Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    public override void SetDefaults()
    {
        Projectile.Size = new Vector2(20); // This sets width and height to the same value (important when projectiles can rotate)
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
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.scale = 1.1f;
    }
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (target.HasBuff(ModContent.BuffType<PykreteShivSetupDebuff>()))
        {
            modifiers.SourceDamage *= 1.75f;
        }
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (target.HasBuff(ModContent.BuffType<PykreteShivSetupDebuff>()))
        {
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: false, ParticleOrchestraType.Keybrand,
             new ParticleOrchestraSettings { PositionInWorld = Main.rand.NextVector2FromRectangle(target.Hitbox) },
             Projectile.owner);

            Vector2 velocity = Projectile.velocity.RotatedBy(MathHelper.ToRadians(5));
            Vector2 Peanits = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits, velocity,
            ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity2 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(50));
            Vector2 Peanits2 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits2, velocity2,
           ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity3 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(95));
            Vector2 Peanits3 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits3, velocity3,
         ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity4 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(140));
            Vector2 Peanits4 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits4, velocity4,
         ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);


            Vector2 velocity5 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(185));
            Vector2 Peanits5 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits5, velocity5,
            ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity6 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(230));
            Vector2 Peanits6 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits6, velocity6,
           ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity7 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(275));
            Vector2 Peanits7 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits7, velocity7,
         ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);

            Vector2 velocity8 = Projectile.velocity.RotatedBy(MathHelper.ToRadians(320));
            Vector2 Peanits8 = Projectile.Center - new Vector2(Main.rand.NextFloat(0, 0));
            Projectile.NewProjectile(Projectile.GetSource_FromThis(), Peanits8, velocity8,
         ModContent.ProjectileType<IceShardProj>(), (int)(Projectile.damage * 0.5f), Projectile.knockBack, Projectile.owner);
            SoundEngine.PlaySound(SoundID.Shatter, Projectile.position);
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

        // Vanilla configuration for "hitbox towards the end"
        //if (Projectile.spriteDirection == 1) {
        //	DrawOriginOffsetX = -(HalfProjWidth - HalfSpriteWidth);
        //	DrawOffsetX = (int)-DrawOriginOffsetX * 2;
        //	DrawOriginOffsetY = 0;
        //}
        //else {
        //	DrawOriginOffsetX = (HalfProjWidth - HalfSpriteWidth);
        //	DrawOffsetX = 0;
        //	DrawOriginOffsetY = 0;
        //}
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
        Vector2 end = start + Projectile.velocity * 7.15f;
        float collisionPoint = 0f; // Don't need that variable, but required as parameter
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), start, end, CollisionWidth, ref collisionPoint);
    }
}
public class PykreteShivThrown : ModProjectile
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
        target.AddBuff(ModContent.BuffType<PykreteShivSetupDebuff>(), 120);


    }
    public override void AI()
    {
        Projectile.rotation += 0.15f;
        Projectile.ai[0] += 1f;
        if (Projectile.ai[0] >= 17f)
        {
            Projectile.ai[0] = 17f;
            Projectile.velocity.Y += 0.167f;
        }
        if (Projectile.velocity.Y > 15f)
        {
            Projectile.velocity.Y = 17f;
        }
    }
}
public class PykreteShivSetupDebuff : ModBuff
{
    public override void SetStaticDefaults()
    {
        Main.debuff[Type] = true;
        Main.buffNoSave[Type] = true;
        Main.buffNoTimeDisplay[Type] = false;
    }

    public override void Update(NPC npc, ref int buffIndex)
    {

        if (Main.rand.NextBool(3))
        {
            int dust = Dust.NewDust(npc.position, npc.width, npc.height, DustID.BorealWood,
                npc.velocity.X * 1.43f, npc.velocity.Y * 1.43f, 50, default, 1.95f);
            Main.dust[dust].noGravity = true;
        }
        if (Main.rand.NextBool(10))
        {
            int dust = Dust.NewDust(npc.position, npc.width, npc.height, DustID.IceTorch,
                 npc.velocity.X * 1.43f, npc.velocity.Y * 1.43f, 70, default, 1.25f);
            Main.dust[dust].noGravity = true;
        }

    }
}
public class IceShardProj : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 30;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Melee;
        Projectile.penetrate = 2;
        Projectile.timeLeft = 70;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
        Projectile.extraUpdates = 2;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }
    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Frostburn, 160);


    }
    public override void AI()
    {

        Projectile.rotation += 0.245f;

    }
}