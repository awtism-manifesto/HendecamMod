using HendecamMod.Content.Buffs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class FreeFeather : ModProjectile
{
    public VertexStrip TrailStrip = new();

    private float spawnGlow;

    public ref float TargetRotation => ref Projectile.ai[0];
    public bool SkipTelegraph => Projectile.ai[1] < 0f;
    public bool Launched => Projectile.ai[1] > 0f;
    public float StartTimer => Projectile.ai[2] <= 0f ? 30f : Projectile.ai[2];
    private ref float Timer => ref Projectile.localAI[0];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.scale = 1.55f;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 280;
        Projectile.alpha = 255;
    }
    public override void OnHitPlayer(Player target, Player.HurtInfo info)
    {
        if (Main.rand.NextBool(3))
        {
            target.AddBuff(ModContent.BuffType<RadPoisoning>(), 120);
        }
    }
    public override bool? CanDamage() => Launched;

    public override void AI()
    {
        if (Timer == 0f)
        {
            Projectile.rotation = TargetRotation;

            if (!SkipTelegraph && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Projectile.NewProjectile(
                    Projectile.GetSource_FromAI(),
                    Projectile.Center,
                    TargetRotation.ToRotationVector2(),
                    ModContent.ProjectileType<FreeTelegraph>(),
                    0,
                    0f,
                    -1,
                    0f,
                    2200f,
                    StartTimer * 2f
                );
            }
        }

        if (SkipTelegraph && !Launched && Timer < StartTimer - 10f)
            Projectile.alpha = 255;
        else if (Projectile.timeLeft > 20)
            Projectile.alpha = Math.Max(0, Projectile.alpha - 45);
        else
            Projectile.alpha = Math.Min(255, Projectile.alpha + 15);

        if (Timer++ == StartTimer)
        {
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            Array.Fill(Projectile.oldRot, TargetRotation);

            Projectile.velocity = TargetRotation.ToRotationVector2() * 3.5f;
            Projectile.ai[1] = 1f;
            spawnGlow = 1f;
            Projectile.netUpdate = true;

            int dustCount = SkipTelegraph ? 8 : 14;
            for (int i = 0; i < dustCount; i++)
            {
                Dust dust = Dust.NewDustDirect(
                    Projectile.position,
                    Projectile.width,
                    Projectile.height,
                    DustID.CursedTorch,
                    0f,
                    0f,
                    0,
                    default,
                    1.5f
                );
                dust.noGravity = true;
                dust.velocity = Vector2.UnitX.RotatedByRandom(MathHelper.TwoPi) * Main.rand.NextFloat(4f, 8f);
            }
        }

        if (Launched)
        {
            if (Projectile.velocity.LengthSquared() < 28f * 28f)
                Projectile.velocity *= 1.07f;

            Projectile.rotation = Projectile.velocity.ToRotation();
        }
        else
        {
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation = TargetRotation;
        }

        if (spawnGlow > 0f)
            spawnGlow = MathF.Max(0f, spawnGlow - 0.05f);
    }

    private Color StripColors(float progressOnStrip)
    {
        float fade = 1f - progressOnStrip;
        Color color = Color.Lerp(new Color(95, 255, 110), new Color(25, 185, 45), progressOnStrip) * (fade * fade * Projectile.Opacity);
        color.A = 0;
        return color;
    }

    private float StripWidth(float progressOnStrip)
    {
        float lead = Utils.GetLerpValue(0f, 0.15f, progressOnStrip, true);
        float tip = 1f - (1f - lead) * (1f - lead);
        return MathHelper.Lerp(0f, 16f, tip) * (1f - progressOnStrip);
    }

    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 6; i++)
        {
            Dust dust = Dust.NewDustDirect(
                Projectile.position,
                Projectile.width,
                Projectile.height,
                DustID.CursedTorch,
                Main.rand.NextFloat(-2.5f, 2.5f),
                Main.rand.NextFloat(-2.5f, 2.5f),
                80,
                default,
                1.2f
            );
            dust.noGravity = true;
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.alpha >= 255)
            return false;

        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float opacity = Projectile.Opacity;

        if (Launched)
        {
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.8f);
            shader.UseOpacity(2f);
            shader.Apply();

            TrailStrip.PrepareStripWithProceduralPadding(
                Projectile.oldPos,
                Projectile.oldRot,
                StripColors,
                StripWidth,
                Projectile.Size * 0.5f - Main.screenPosition,
                true
            );
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        }

        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Vector2 texOrigin = tex.Size() * 0.5f;
        float spriteRot = Projectile.rotation + MathHelper.PiOver4;

        Color glowAura = new Color(55, 255, 70, 0) * (0.45f * opacity);
        Main.EntitySpriteDraw(tex, drawPos, null, glowAura, spriteRot, texOrigin, Projectile.scale * 1.16f, SpriteEffects.None, 0);

        Color featherColor = Color.Lerp(lightColor, Color.White, 0.4f) * opacity;
        Main.EntitySpriteDraw(tex, drawPos, null, featherColor, spriteRot, texOrigin, Projectile.scale, SpriteEffects.None, 0);

        if (spawnGlow > 0f)
        {
            Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tearTex.Size() * 0.5f;
            float burstScale = 2.2f * Projectile.scale * MathF.Cos(MathHelper.PiOver2 * spawnGlow);
            float burstOpacity = opacity * MathF.Sqrt(spawnGlow);

            Color greenFlash = new Color(55, 255, 70, 0) * burstOpacity;
            Color coreFlash = new Color(220, 255, 210, 0) * burstOpacity;

            Main.EntitySpriteDraw(tearTex, drawPos, null, greenFlash, Projectile.rotation, tearOrigin, new Vector2(0.45f, 1.35f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, greenFlash, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.45f, 1.35f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, coreFlash, Projectile.rotation, tearOrigin, new Vector2(0.22f, 0.85f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, coreFlash, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.22f, 0.85f) * burstScale, SpriteEffects.None, 0);
        }

        return false;
    }
}