using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class FedRadioactiveOrb : ModProjectile
{
    public override string Texture => "Terraria/Images/MagicPixel";

    private float MaxLife => Projectile.ai[0] <= 0f ? 320f : Projectile.ai[0];
    private ref float aiTimer => ref Projectile.ai[1];

    public override void SetDefaults()
    {
        Projectile.width = 64;
        Projectile.height = 64;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 320;
    }

    public override bool? CanDamage() => aiTimer >= 12f && Projectile.timeLeft > 12;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 closest = new(
            MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom)
        );
        float radius = 38f * Projectile.scale;
        return Vector2.DistanceSquared(Projectile.Center, closest) <= radius * radius;
    }

    public override void AI()
    {
        if (aiTimer == 0f)
            Projectile.timeLeft = (int)MaxLife;

        aiTimer++;
        Projectile.velocity *= 0.90f;

        float fadeIn = Utils.GetLerpValue(0f, 12f, aiTimer, true);
        float fadeOut = Utils.GetLerpValue(0f, 18f, Projectile.timeLeft, true);
        float lifeIntensity = fadeIn * fadeOut;

        if (!Main.dedServ)
        {
            Lighting.AddLight(Projectile.Center, 0.45f * lifeIntensity, 1.55f * lifeIntensity, 0.35f * lifeIntensity);

            if (Main.rand.NextBool(7))
            {
                Color col = Color.Lerp(new Color(55, 255, 75), new Color(185, 255, 130), Main.rand.NextFloat());
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                    ParticleID.Glowy,
                    Projectile.Center + Main.rand.NextVector2Circular(28f, 28f),
                    Main.rand.NextVector2Circular(1.6f, 1.6f) + new Vector2(0f, -0.9f),
                    col,
                    0.85f,
                    Main.rand.NextFloat(0.28f, 0.48f),
                    data0: 22f,
                    data1: 4f,
                    data2: 11f,
                    data3: 0.94f
                );
            }

            if (Main.rand.NextBool(12))
            {
                Color gasCol = Color.Lerp(new Color(45, 245, 65), new Color(140, 255, 105), Main.rand.NextFloat());
                ParticleSystem.SpawnParticle(ParticleID.Gas, Projectile.Center + Main.rand.NextVector2Circular(22f, 22f), Main.rand.NextVector2Circular(0.9f, 0.9f), gasCol, 0.65f, Main.rand.NextFloat(0.6f, 0.95f), data0: 0.025f);
            }
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ)
            return;

        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = 0.5f, Volume = 0.28f }, Projectile.Center);
        for (int i = 0; i < 8; i++)
        {
            Color col = Color.Lerp(new Color(65, 255, 85), new Color(215, 255, 185), Main.rand.NextFloat());
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                Projectile.Center,
                Main.rand.NextVector2Circular(5.5f, 5.5f),
                col,
                0.95f,
                Main.rand.NextFloat(0.4f, 0.65f),
                data0: 20f,
                data1: 2f,
                data2: 10f,
                data3: 0.91f
            );
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D glowBall = FedBird.glowBallTexture.Value;
        Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        Vector2 tearOrigin = tear.Size() * 0.5f;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;

        float fadeIn = Utils.GetLerpValue(0f, 12f, aiTimer, true);
        float fadeOut = Utils.GetLerpValue(0f, 18f, Projectile.timeLeft, true);
        float alpha = fadeIn * fadeOut;
        float urgent = Utils.GetLerpValue(50f, 0f, Projectile.timeLeft, true);
        float time = Main.GlobalTimeWrappedHourly;
        float pulse = 0.5f + 0.5f * MathF.Sin(aiTimer * (0.22f + urgent * 0.35f));

        float outerScale = MathHelper.Lerp(1.15f, 1.56f, pulse) * (0.75f + 0.25f * fadeIn) * Projectile.scale;
        float midScale = MathHelper.Lerp(0.76f, 1.02f, pulse) * Projectile.scale;
        float coreScale = MathHelper.Lerp(0.38f, 0.52f, pulse) * Projectile.scale;

        Color outerCol = new Color(35, 245, 55, 0) * (0.80f * alpha);
        Color midCol = new Color(135, 255, 95, 0) * (0.95f * alpha);
        Color coreCol = new Color(240, 255, 225, 0) * alpha;

        Main.EntitySpriteDraw(glowBall, drawPos, null, outerCol, 0f, glowOrigin, outerScale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(glowBall, drawPos, null, midCol, 0f, glowOrigin, midScale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(glowBall, drawPos, null, coreCol, 0f, glowOrigin, coreScale, SpriteEffects.None, 0);

        float glintRot = time * 3f + Projectile.whoAmI;
        Vector2 glintScale = new Vector2(0.24f, MathHelper.Lerp(0.95f, 1.35f, pulse)) * Projectile.scale;
        Main.EntitySpriteDraw(tear, drawPos, null, midCol * 0.8f, glintRot, tearOrigin, glintScale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tear, drawPos, null, coreCol * 0.9f, glintRot + MathHelper.PiOver2, tearOrigin, glintScale * 0.72f, SpriteEffects.None, 0);

        return false;
    }
}