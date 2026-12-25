using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class FedRadioactiveOrb : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private float MaxLife => Projectile.ai[0] <= 0f ? 420f : Projectile.ai[0];
    private float DashAngle => Projectile.ai[1];
    private ref float aiTimer => ref Projectile.ai[2];

    public override void SetStaticDefaults()
    {
        Main.projFrames[Projectile.type] = 1;
        ProjectileID.Sets.DontAttachHideToAlpha[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 100;
        Projectile.height = 100;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 420;
        Projectile.scale = 0.78f;
    }

    public override bool? CanDamage() => aiTimer >= 14f && Projectile.timeLeft > 24;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 dir = DashAngle.ToRotationVector2();
        float halfLen = 50f;
        float proj = MathHelper.Clamp(Vector2.Dot(targetHitbox.Center.ToVector2() - Projectile.Center, dir), -halfLen, halfLen);
        Vector2 segPoint = Projectile.Center + dir * proj;
        Vector2 closest = new(
            MathHelper.Clamp(segPoint.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(segPoint.Y, targetHitbox.Top, targetHitbox.Bottom)
        );
        float radius = 24f;
        return Vector2.DistanceSquared(segPoint, closest) <= radius * radius;
    }

    private static Color RadioactiveColor() => Color.Lerp(new Color(45, 255, 65), new Color(145, 255, 35), Main.rand.NextFloat());

    private static Vector2 ConnectedOffset(Vector2 dir, Vector2 perp, float alongMax, float acrossMax)
    {
        Vector2 unit = Main.rand.NextVector2Circular(1f, 1f);
        return dir * (unit.X * alongMax) + perp * (unit.Y * acrossMax);
    }

    public override void AI()
    {
        if (aiTimer == 0f)
            Projectile.timeLeft = (int)MaxLife;

        aiTimer++;
        Projectile.velocity = Vector2.Zero;

        if (Main.dedServ)
            return;

        Vector2 dir = DashAngle.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);

        if (aiTimer == 1f)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector2 offset = ConnectedOffset(dir, perp, 62f, 20f);
                Vector2 vel = offset.SafeNormalize(Vector2.Zero) * Main.rand.NextFloat(0.4f, 1.2f);
                ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                    ParticleID.Plasma,
                    Projectile.Center + offset,
                    vel,
                    RadioactiveColor(),
                    1f,
                    Projectile.scale * Main.rand.NextFloat(0.85f, 1.2f),
                    data0: Main.rand.NextFloat(20f, 30f)
                );
            }
        }

        float fadeIn = Utils.GetLerpValue(0f, 12f, aiTimer, true);
        float fadeOut = Utils.GetLerpValue(0f, MathF.Min(30f, MaxLife * 0.3f), Projectile.timeLeft, true);
        float fade = fadeIn * fadeOut;
        float sizeScale = MathHelper.Lerp(0.45f, 1f, fade);

        if (Main.rand.NextBool(2))
        {
            Vector2 offset = ConnectedOffset(dir, perp, 62f * sizeScale, 20f * sizeScale);
            Vector2 vel = Main.rand.NextVector2Circular(0.45f, 0.45f);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + offset,
                vel,
                RadioactiveColor(),
                1f,
                Projectile.scale * Main.rand.NextFloat(0.8f, 1.15f) * sizeScale,
                data0: Main.rand.NextFloat(20f, 30f)
            );
        }

        if (Main.rand.NextBool(5))
        {
            float ang = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 edgeOffset = dir * (MathF.Cos(ang) * 60f * sizeScale) + perp * (MathF.Sin(ang) * 22f * sizeScale);
            Vector2 outward = edgeOffset.SafeNormalize(Vector2.UnitX);
            ParticleSystem.SpawnParticle<BeforeProjectilesParticleRendererLayered>(
                ParticleID.Plasma,
                Projectile.Center + edgeOffset,
                outward * Main.rand.NextFloat(0.4f, 1.1f),
                RadioactiveColor(),
                1f,
                Projectile.scale * Main.rand.NextFloat(0.45f, 0.78f) * fade,
                data0: Main.rand.NextFloat(16f, 24f)
            );
        }

        if (fade > 0.25f && Main.rand.NextBool(20))
        {
            Vector2 sparkDir = Main.rand.NextVector2Unit();
            Vector2 origin = Projectile.Center + ConnectedOffset(dir, perp, 52f * sizeScale, 18f * sizeScale);

            ParticleSystem.SpawnParticle(
                ParticleID.Streak,
                origin,
                sparkDir * Main.rand.NextFloat(2.2f, 4.8f),
                Color.Lerp(new Color(140, 255, 95), new Color(240, 255, 210), Main.rand.NextFloat()),
                1f,
                Main.rand.NextFloat(0.42f, 0.75f),
                data0: Main.rand.NextFloat(10f, 16f)
            );

            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                origin,
                sparkDir * Main.rand.NextFloat(1.6f, 3.6f),
                Color.Lerp(new Color(60, 255, 75), new Color(215, 255, 160), Main.rand.NextFloat()),
                0.75f * fade,
                Main.rand.NextFloat(0.25f, 0.45f),
                data0: 14f,
                data1: 1f,
                data2: 7f,
                data3: 0.92f
            );
        }

        Lighting.AddLight(Projectile.Center, new Vector3(0.35f, 1.15f, 0.24f) * fade);
    }

    public override bool PreDraw(ref Color lightColor) => false;
}