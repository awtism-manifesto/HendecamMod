using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Common.Utilities;
using System.IO;
using Terraria.Audio;
using Terraria.DataStructures;

namespace HendecamMod.Content.Projectiles;

public class PlasmaLaser : ModProjectile
{
    private Color plasmaColor = new(9, 121, 255);
    private Vector2 targetPos;
    public ref float tier => ref Projectile.ai[0];
    public ref float poolTime => ref Projectile.ai[1];

    public override void SetStaticDefaults()
    {
        Main.projFrames[Projectile.type] = 1;
        ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 30;
        Projectile.height = 30;
        Projectile.aiStyle = 0;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 900;
        Projectile.light = 0f;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.extraUpdates = 1;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.WriteVector2(targetPos);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        targetPos = reader.ReadVector2();
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Projectile.owner == Main.myPlayer)
        {
            targetPos = Main.player[Projectile.owner].GetHCPlayer().MousePosition;
            Projectile.netUpdate = true;
        }

        switch ((int)tier)
        {
            case 1:
                Projectile.ArmorPenetration = 15;
                poolTime = 540f;
                plasmaColor = new(119, 0, 255);
                break;
            case 2:
                Projectile.ArmorPenetration = 25;
                poolTime = 1000f;
                plasmaColor = new(221, 0, 101);
                break;
            default:
                Projectile.ArmorPenetration = 10;
                poolTime = 240f;
                plasmaColor = new(109, 255, 0);
                break;
        }

        if (Main.dedServ)
            return;

        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Color glowCol = Color.Lerp(plasmaColor, Color.White, 0.45f);

        for (int i = 0; i < 6; i++)
        {
            Vector2 offset = Main.rand.NextVector2Circular(8f, 8f);
            Vector2 vel = Projectile.velocity * Main.rand.NextFloat(0.9f, 1.5f) + Main.rand.NextVector2Circular(2f, 2f);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                plasmaColor,
                1f,
                Main.rand.NextFloat(0.6f, 1f) + tier * 0.12f,
                data0: Main.rand.NextFloat(7f, 13f)
            );
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 vel = dir.RotatedByRandom(0.55f) * Main.rand.NextFloat(6f, 13f);
            ParticleSystem.SpawnParticle(ParticleID.Streak, Projectile.Center, vel, glowCol, 0.9f, Main.rand.NextFloat(0.45f, 0.8f), data0: Main.rand.NextFloat(6f, 10f));
        }
    }

    public override void AI()
    {
        if (Projectile.velocity.LengthSquared() > 0.01f)
            Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

        if (targetPos != Vector2.Zero)
        {
            float speed = Projectile.velocity.Length();
            float dist = Projectile.Distance(targetPos);
            if (dist <= MathF.Max(16f, speed * 1.15f) || (dist < 110f && Vector2.Dot(targetPos - Projectile.Center, Projectile.velocity) <= 0f))
            {
                Projectile.Center = targetPos;
                Projectile.Kill();
                return;
            }
        }

        if (Main.dedServ)
            return;

        float clusterRadius = 6f + tier * 2.5f;
        float sizeBonus = tier * 0.14f;

        for (int i = 0; i < 2; i++)
        {
            Vector2 offset = Main.rand.NextVector2Circular(clusterRadius, clusterRadius);
            Vector2 vel = Projectile.velocity * Main.rand.NextFloat(1.2f, 1.65f) + Main.rand.NextVector2Circular(1.4f, 1.4f);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                plasmaColor,
                1f,
                Main.rand.NextFloat(0.65f, 1.05f) + sizeBonus,
                data0: Main.rand.NextFloat(6f, 11f)
            );
        }

        if (Main.rand.NextBool(3))
        {
            Vector2 sparkPos = Projectile.Center + Main.rand.NextVector2Circular(clusterRadius, clusterRadius);
            Vector2 sparkVel = Projectile.velocity * Main.rand.NextFloat(0.5f, 1f) + Main.rand.NextVector2Circular(2.5f, 2.5f);
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                sparkPos,
                sparkVel,
                Color.Lerp(plasmaColor, Color.White, 0.5f),
                0.9f,
                Main.rand.NextFloat(0.35f, 0.6f) + tier * 0.08f,
                data0: 12f,
                data1: 1f,
                data2: 6f,
                data3: 0.9f
            );
        }

        Vector3 lightTint = Vector3.Lerp(plasmaColor.ToVector3(), Vector3.One, 0.35f);
        float lightPower = 1.2f + tier * 0.3f;
        Lighting.AddLight(Projectile.Center, lightTint * lightPower);
        Lighting.AddLight(Projectile.Center - Projectile.velocity * 0.5f, lightTint * (lightPower * 0.75f));
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Main.dedServ)
            return;

        Projectile.Kill();

        Color glowCol = Color.Lerp(plasmaColor, Color.White, 0.45f);
        LemonUtils.QuickScreenShake(Projectile.Center, tier * 1.2f, 10f, 6, 900f, "PlasmaHit");

        for (int i = 0; i < 6; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle(ParticleID.Streak, Projectile.Center, dir * Main.rand.NextFloat(8f, 16f), glowCol, 0.95f, Main.rand.NextFloat(0.5f, 0.85f), data0: Main.rand.NextFloat(7f, 11f));
        }

        for (int i = 0; i < 4; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center, dir * Main.rand.NextFloat(4f, 10f), glowCol, 0.9f, Main.rand.NextFloat(0.45f, 0.75f), data0: 14f, data1: 1f, data2: 8f, data3: 0.9f);
        }
    }

    public override bool? CanDamage() => true;

    public override void OnKill(int timeLeft)
    {
        if (Projectile.owner == Main.myPlayer)
        {
            Projectile.NewProjectile(
                Projectile.GetSource_FromThis(),
                Projectile.Center,
                Vector2.Zero,
                ProjectileType<PlasmaPool>(),
                Projectile.damage,
                Projectile.knockBack,
                Projectile.owner,
                tier,
                poolTime
            );
        }

        if (Main.dedServ)
            return;

        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = 0.25f - tier * 0.25f, Volume = 0.85f + tier * 0.15f }, Projectile.Center);
        SoundEngine.PlaySound(SoundID.Item93 with { Pitch = 0.1f - tier * 0.2f, Volume = 0.7f + tier * 0.15f }, Projectile.Center);

        LemonUtils.QuickScreenShake(Projectile.Center, 5f + tier * 3.5f, 11f, 12 + (int)tier * 5, 1800f, "PlasmaImpact");

        Color glowCol = Color.Lerp(plasmaColor, Color.White, 0.45f);
        Vector2 forwardBias = Projectile.velocity * 0.18f;
        int burstCount = 14 + (int)tier * 6;

        for (int i = 0; i < burstCount; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            Vector2 offset = dir * Main.rand.NextFloat(4f, 16f + tier * 8f);
            Vector2 vel = dir * Main.rand.NextFloat(3.5f, 9f + tier * 2.5f) + forwardBias;
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                plasmaColor,
                1f,
                Main.rand.NextFloat(0.65f, 1.35f) + tier * 0.15f,
                data0: Main.rand.NextFloat(20f, 38f)
            );
        }

        int streakCount = 10 + (int)tier * 5;
        for (int i = 0; i < streakCount; i++)
        {
            Vector2 dir = (MathHelper.TwoPi * (i / (float)streakCount) + Main.rand.NextFloat(-0.2f, 0.2f)).ToRotationVector2();
            ParticleSystem.SpawnParticle(
                ParticleID.Streak,
                Projectile.Center + dir * Main.rand.NextFloat(4f, 14f),
                dir * Main.rand.NextFloat(12f, 24f + tier * 5f),
                glowCol,
                1f,
                Main.rand.NextFloat(0.65f, 1.2f) + tier * 0.15f,
                data0: Main.rand.NextFloat(9f, 16f)
            );
        }

        int glowCount = 8 + (int)tier * 4;
        for (int i = 0; i < glowCount; i++)
        {
            Vector2 dir = Main.rand.NextVector2Unit();
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                Projectile.Center + dir * Main.rand.NextFloat(4f, 18f),
                dir * Main.rand.NextFloat(4f, 12f + tier * 3f),
                glowCol,
                0.95f,
                Main.rand.NextFloat(0.6f, 1.15f) + tier * 0.15f,
                data0: 22f,
                data1: 1f,
                data2: 12f,
                data3: 0.9f
            );
        }

        Vector3 lightTint = Vector3.Lerp(plasmaColor.ToVector3(), Vector3.One, 0.45f);
        Lighting.AddLight(Projectile.Center, lightTint * (2.2f + tier * 0.5f));
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (targetHitbox.Width > 6 && targetHitbox.Height > 6)
            targetHitbox.Inflate(-targetHitbox.Width / 6, -targetHitbox.Height / 6);

        return projHitbox.Intersects(targetHitbox);
    }

    public override bool PreDraw(ref Color lightColor) => false;
}