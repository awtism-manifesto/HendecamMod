using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class SeekingFeather : ModProjectile
{
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public static float DashSpeed = 12f;
    public static float DashDurationTimer = 30f;
    public static float DashDecay = 0.97f;

    public override string Texture => "HendecamMod/Content/Projectiles/Enemies/FreeestBoss/FreeFeather";

    public VertexStrip TrailStrip = new();

    private byte phase;
    private byte stepId;
    private byte lastStepId;
    private bool dashed;
    private bool launched;
    private bool canDamage;
    private bool playedLaunchEffects;
    private float chargeGlow;
    private float hopFlash;
    private float spawnGlow;

    private int TargetPlayer => (int)Projectile.ai[0];
    private ref float LockedRotation => ref Projectile.ai[1];
    public ref float aiTimer => ref Projectile.ai[2];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.scale = 1.5f;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 360;
        Projectile.alpha = 255;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(phase);
        writer.Write(stepId);
        writer.Write(new BitsByte(dashed, launched, canDamage));
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        phase = reader.ReadByte();
        stepId = reader.ReadByte();
        BitsByte flags = reader.ReadByte();
        dashed = flags[0];
        launched = flags[1];
        canDamage = flags[2];
    }

    public override bool? CanDamage() => canDamage;

    public void StartHop(Vector2 targetPos)
    {
        LockedRotation = (targetPos - Projectile.Center).ToRotation();
        phase = 1;
        stepId++;
        dashed = false;
        aiTimer = 0f;
        canDamage = true;
        Projectile.timeLeft = Math.Max(Projectile.timeLeft, 300);
        Projectile.netUpdate = true;
    }

    public void StartFinalShot(Vector2 targetPos)
    {
        LockedRotation = (targetPos - Projectile.Center).ToRotation();
        phase = 2;
        stepId++;
        launched = false;
        aiTimer = 0f;
        canDamage = true;
        Projectile.timeLeft = 200;
        Projectile.netUpdate = true;

        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            Projectile.NewProjectile(
                Projectile.GetSource_FromAI(),
                Projectile.Center,
                LockedRotation.ToRotationVector2(),
                ModContent.ProjectileType<FreeTelegraph>(),
                0,
                0f,
                -1,
                0f,
                2400f,
                50f
            );
        }
    }

    public override void AI()
    {
        if (stepId != lastStepId)
        {
            lastStepId = stepId;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            Array.Fill(Projectile.oldRot, LockedRotation);
            hopFlash = 1f;

            if (phase == 2)
                playedLaunchEffects = false;
        }

        if (phase < 2 && !NPC.AnyNPCs(ModContent.NPCType<FreeestBird>()))
        {
            Projectile.velocity *= 0.85f;
            Projectile.alpha = Math.Min(255, Projectile.alpha + 25);
            if (Projectile.alpha >= 255)
                Projectile.Kill();
            return;
        }

        if (Projectile.timeLeft > 20)
            Projectile.alpha = Math.Max(0, Projectile.alpha - 45);
        else
            Projectile.alpha = Math.Min(255, Projectile.alpha + 15);

        if (hopFlash > 0f)
            hopFlash = MathF.Max(0f, hopFlash - 0.08f);

        if (spawnGlow > 0f)
            spawnGlow = MathF.Max(0f, spawnGlow - 0.05f);

        if (phase == 0)
        {
            float expandEndTimer = 20f;
            float currentTimer = aiTimer++;
            Projectile.timeLeft = Math.Max(Projectile.timeLeft, 300);

            if (currentTimer < expandEndTimer)
            {
                Projectile.velocity *= 0.88f;
                if (Projectile.velocity.LengthSquared() > 0.1f)
                    Projectile.rotation = Projectile.velocity.ToRotation();
            }
            else
            {
                Projectile.velocity *= 0.80f;
                if (Projectile.velocity.LengthSquared() < 0.04f)
                    Projectile.velocity = Vector2.Zero;

                if (TargetPlayer >= 0 && TargetPlayer < Main.maxPlayers && Main.player[TargetPlayer].active)
                {
                    float desiredRot = (Main.player[TargetPlayer].Center - Projectile.Center).ToRotation();
                    Projectile.rotation = Utils.AngleLerp(Projectile.rotation, desiredRot, 0.16f);
                }
            }

            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (phase == 1)
        {
            float dashStartTimer = 5f;
            float dashEndTimer = dashStartTimer + DashDurationTimer;
            float currentTimer = aiTimer++;
            Projectile.timeLeft = Math.Max(Projectile.timeLeft, 300);

            if (!dashed && currentTimer < dashStartTimer)
            {
                Projectile.velocity *= 0.70f;
                Projectile.rotation = Utils.AngleLerp(Projectile.rotation, LockedRotation, 0.50f);
                chargeGlow = Utils.GetLerpValue(0f, dashStartTimer, currentTimer, true) * 0.75f;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                return;
            }

            if (!dashed)
            {
                dashed = true;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                Array.Fill(Projectile.oldRot, LockedRotation);
                Projectile.rotation = LockedRotation;
                Projectile.velocity = LockedRotation.ToRotationVector2() * DashSpeed;
                chargeGlow = 0.85f;

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;

                return;
            }

            Projectile.rotation = LockedRotation;

            if (currentTimer < dashEndTimer)
            {
                Projectile.velocity *= DashDecay;
                chargeGlow *= 0.95f;
            }
            else
            {
                Projectile.velocity *= 0.78f;
                chargeGlow *= 0.85f;

                if (Projectile.velocity.LengthSquared() < 0.08f)
                {
                    Projectile.velocity = Vector2.Zero;
                    Array.Fill(Projectile.oldPos, Vector2.Zero);
                }
            }

            return;
        }

        float launchTimer = 25f;
        float finalTimer = aiTimer++;

        if (!launched && finalTimer < launchTimer)
        {
            float t = Utils.GetLerpValue(0f, launchTimer, finalTimer, true);
            Projectile.rotation = LockedRotation;
            Projectile.velocity = -LockedRotation.ToRotationVector2() * MathHelper.Lerp(2.2f, 0f, t);
            chargeGlow = MathHelper.Lerp(0.45f, 1f, t);
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (!launched)
        {
            launched = true;
            Projectile.velocity = LockedRotation.ToRotationVector2() * 7f;
            Projectile.rotation = LockedRotation;

            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.netUpdate = true;
        }

        if (launched && !playedLaunchEffects)
        {
            playedLaunchEffects = true;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            Array.Fill(Projectile.oldRot, LockedRotation);
            spawnGlow = 1f;
            chargeGlow = 0f;

            if (!Main.dedServ)
            {
                for (int i = 0; i < 8; i++)
                {
                    Dust dust = Dust.NewDustDirect(
                        Projectile.position,
                        Projectile.width,
                        Projectile.height,
                        DustID.RedTorch,
                        0f,
                        0f,
                        0,
                        default,
                        1.4f
                    );
                    dust.noGravity = true;
                    dust.velocity = Vector2.UnitX.RotatedByRandom(MathHelper.TwoPi) * Main.rand.NextFloat(3.5f, 7.5f);
                }
            }
        }

        if (Projectile.velocity.LengthSquared() < 32f * 32f)
            Projectile.velocity *= 1.075f;

        if (Projectile.velocity.LengthSquared() > 0.01f)
            Projectile.rotation = Projectile.velocity.ToRotation();
    }

    private Color StripColors(float progressOnStrip)
    {
        float fade = 1f - progressOnStrip;
        Color color = Color.Lerp(new Color(255, 65, 70), new Color(165, 20, 30), progressOnStrip) * (fade * fade * Projectile.Opacity);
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
                DustID.RedTorch,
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
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float opacity = Projectile.Opacity;

        if ((phase == 1 && dashed && Projectile.velocity.LengthSquared() > 2f) || launched)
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
        float spriteRot = Projectile.rotation + MathHelper.PiOver4 + MathHelper.Pi;

        Texture2D glowBall = glowBallTexture.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        Vector2 tipPos = drawPos - Projectile.rotation.ToRotationVector2() * (tex.Size().Length() * 0.43f * Projectile.scale);
        float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.whoAmI * 0.7f);
        float boost = MathF.Max(chargeGlow, hopFlash * 0.75f);
        float pulseScale = MathHelper.Lerp(0.18f, 0.36f, pulse) * (1f + 0.45f * boost) * Projectile.scale;

        Color redOuter = new Color(255, 30, 40, 0) * (MathHelper.Lerp(0.55f, 0.95f, pulse) * opacity);
        Color redCore = new Color(255, 205, 190, 0) * (MathHelper.Lerp(0.4f, 0.85f, pulse) * opacity);
        Main.EntitySpriteDraw(glowBall, tipPos, null, redOuter, 0f, glowOrigin, pulseScale, SpriteEffects.None, 0);

        Color glowAura = new Color(255, 45, 55, 0) * ((0.35f + 0.45f * boost) * opacity);
        Main.EntitySpriteDraw(tex, drawPos, null, glowAura, spriteRot, texOrigin, Projectile.scale * (1.16f + 0.14f * boost), SpriteEffects.None, 0);

        Color featherColor = Color.Lerp(lightColor, Color.White, 0.4f + 0.35f * boost) * opacity;
        Main.EntitySpriteDraw(tex, drawPos, null, featherColor, spriteRot, texOrigin, Projectile.scale, SpriteEffects.None, 0);

        Main.EntitySpriteDraw(glowBall, tipPos, null, redCore, 0f, glowOrigin, pulseScale * 0.52f, SpriteEffects.None, 0);

        if (spawnGlow > 0f)
        {
            Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tearTex.Size() * 0.5f;
            float burstScale = 2.2f * Projectile.scale * MathF.Cos(MathHelper.PiOver2 * spawnGlow);
            float burstOpacity = opacity * MathF.Sqrt(spawnGlow);

            Color redFlash = new Color(255, 50, 60, 0) * burstOpacity;
            Color coreFlash = new Color(255, 225, 215, 0) * burstOpacity;

            Main.EntitySpriteDraw(tearTex, drawPos, null, redFlash, Projectile.rotation, tearOrigin, new Vector2(0.45f, 1.35f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, redFlash, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.45f, 1.35f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, coreFlash, Projectile.rotation, tearOrigin, new Vector2(0.22f, 0.85f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, coreFlash, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.22f, 0.85f) * burstScale, SpriteEffects.None, 0);
        }

        return false;
    }
}