using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.Buffs;
using Terraria.DataStructures;

namespace HendecamMod.Content.Projectiles;

public class PlasmaPool : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;
    private Color plasmaColor = new(9, 121, 255);
    public ref float lifeTime => ref Projectile.ai[1];
    public ref float tier => ref Projectile.ai[0];

    public override void SetStaticDefaults()
    {
        Main.projFrames[Projectile.type] = 1;
        ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 90;
        Projectile.height = 90;
        Projectile.friendly = true;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 5;
        Projectile.timeLeft = 60;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = false;
        Projectile.extraUpdates = 0;
        Projectile.scale = 1.5f;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 23;
        Projectile.alpha = 145;
        Projectile.stopsDealingDamageAfterPenetrateHits = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (lifeTime > 0f)
            Projectile.timeLeft = (int)lifeTime;

        int size = 100;
        switch ((int)tier)
        {
            case 1:
                Projectile.ArmorPenetration = 15;
                Projectile.penetrate = 30;
                size = 175;
                plasmaColor = new(119, 0, 255);
                break;
            case 2:
                Projectile.ArmorPenetration = 25;
                Projectile.penetrate = -1;
                size = 250;
                plasmaColor = new(221, 0, 101);
                break;
            default:
                Projectile.ArmorPenetration = 10;
                Projectile.penetrate = 10;
                size = 100;
                plasmaColor = new(109, 255, 0);
                break;
        }

        Projectile.Resize(size, size);

        if (Main.dedServ)
            return;

        float radius = Projectile.width * 0.45f;
        int initCount = 12 + (int)tier * 5;
        for (int i = 0; i < initCount; i++)
        {
            Vector2 offset = Main.rand.NextVector2Circular(radius, radius);
            Vector2 vel = offset.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(0.6f, 2.2f);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                plasmaColor,
                1f,
                Projectile.scale * Main.rand.NextFloat(0.85f, 1.35f),
                data0: Main.rand.NextFloat(16f, 26f)
            );
        }

        for (int i = 0; i < 4 + (int)tier * 2; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + dir * Main.rand.NextFloat(16f, radius),
                dir * Main.rand.NextFloat(4f, 7.5f),
                plasmaColor,
                1f,
                Projectile.scale * Main.rand.NextFloat(0.3f, 0.55f),
                data0: Main.rand.NextFloat(18f, 30f)
            );
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float radius = Projectile.width * 0.5f;
        Vector2 closest = new(
            MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom)
        );
        return Vector2.DistanceSquared(Projectile.Center, closest) <= radius * radius;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        switch ((int)tier)
        {
            case 1:
                target.AddBuff(BuffType<RadPoisoning2>(), 170);
                break;
            case 2:
                target.AddBuff(BuffType<RadPoisoning3>(), 255);
                break;
            default:
                target.AddBuff(BuffType<RadPoisoning>(), 60);
                break;
        }
    }

    public override void AI()
    {
        if (Main.dedServ)
            return;

        float maxLife = lifeTime > 0f ? lifeTime : 60f;
        float fade = Utils.GetLerpValue(0f, MathF.Min(24f, maxLife * 0.35f), Projectile.timeLeft, true);
        float radius = Projectile.width * 0.42f * MathHelper.Lerp(0.45f, 1f, fade);

        for (int i = 0; i < 4 + (int)tier * 2; i++)
        {
            Vector2 offset = Main.rand.NextVector2Circular(radius * 0.85f, radius * 0.85f);
            Vector2 vel = Main.rand.NextVector2Circular(0.75f, 0.75f);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                plasmaColor,
                1f,
                Projectile.scale * Main.rand.NextFloat(0.75f, 1.25f) * MathHelper.Lerp(0.45f, 1f, fade),
                data0: Main.rand.NextFloat(12f, 22f)
            );
        }

        if (Main.rand.NextBool(2))
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + dir * Main.rand.NextFloat(radius * 0.65f, radius * 1.05f),
                dir * Main.rand.NextFloat(0.7f, 1.8f),
                plasmaColor,
                1f,
                Projectile.scale * Main.rand.NextFloat(0.45f, 0.85f) * fade,
                data0: Main.rand.NextFloat(12f, 20f)
            );
        }

        if (fade > 0.25f && Main.rand.NextBool(4))
        {


            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + dir * Main.rand.NextFloat(radius * 0.7f, radius),
                dir * Main.rand.NextFloat(3.8f, 7.5f),
                plasmaColor,
                1f,
                Projectile.scale * Main.rand.NextFloat(0.28f, 0.55f),
                data0: Main.rand.NextFloat(18f, 32f)
            );

            for (int i = 0; i < 3; i++)
            {
                ParticleSystem.SpawnParticle(
                    ParticleID.Streak,
                    Projectile.Center + dir * Main.rand.NextFloat(radius * 0.5f, radius * 0.9f),
                    dir * Main.rand.NextFloat(2.5f, 5.5f),
                    Color.Lerp(plasmaColor, Color.White, 1f),
                    1f,
                    Main.rand.NextFloat(0.65f, 1.2f) + tier * 0.15f,
                    data0: Main.rand.NextFloat(12f, 20f)
                );
            }

            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                Projectile.Center + dir * Main.rand.NextFloat(radius * 0.5f, radius * 0.9f),
                dir * Main.rand.NextFloat(2.5f, 5.5f),
                Color.Lerp(plasmaColor, Color.White, 0.5f),
                0.85f * fade,
                Main.rand.NextFloat(0.35f, 0.65f),
                data0: 16f,
                data1: 1f,
                data2: 8f,
                data3: 0.92f
            );
        }

        Vector3 lightTint = Vector3.Lerp(plasmaColor.ToVector3(), Vector3.One, 0.35f);
        float lightPower = (1.15f + tier * 0.35f) * fade;
        Lighting.AddLight(Projectile.Center, lightTint * lightPower);

        int lightPoints = 4 + (int)tier * 2;
        float lightRing = radius * 0.72f;
        for (int i = 0; i < lightPoints; i++)
        {
            float ang = MathHelper.TwoPi * (i / (float)lightPoints);
            Lighting.AddLight(Projectile.Center + ang.ToRotationVector2() * lightRing, lightTint * (lightPower * 0.75f));
        }
    }

    public override bool PreDraw(ref Color lightColor) => false;
}