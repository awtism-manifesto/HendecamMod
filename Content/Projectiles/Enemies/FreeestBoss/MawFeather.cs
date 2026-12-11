using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class MawFeather : ModProjectile
{
    public override string Texture => "HendecamMod/Content/Projectiles/Enemies/FreeestBoss/FreeFeather";

    public VertexStrip TrailStrip = new();

    private Vector2 lockedCenter;
    private bool centerLocked;
    private bool canDamage;
    private bool drawTrail;
    private float telegraphGlow;
    private float biteFlash;

    private int Packed => (int)Projectile.ai[0];
    private int ToothIndex => Packed & 7;
    private int JawSide => ((Packed >> 3) & 1) == 0 ? -1 : 1;
    private int TargetPlayer => Packed >> 4;
    private float ChompAngle => Projectile.ai[1];
    public ref float aiTimer => ref Projectile.ai[2];

    public static float PackConfig(int toothIndex, int jawSide, int targetPlayer)
    {
        int sideBit = jawSide > 0 ? 1 : 0;
        return (toothIndex & 7) | (sideBit << 3) | (targetPlayer << 4);
    }

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 14;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.scale = 1.45f;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 180;
        Projectile.alpha = 255;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(new BitsByte(centerLocked, canDamage));
        writer.WriteVector2(lockedCenter);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        centerLocked = flags[0];
        canDamage = flags[1];
        lockedCenter = reader.ReadVector2();
    }

    public override bool? CanDamage() => canDamage;

    public override void AI()
    {
        float fallEnd = 30f;
        float moveStart = 55f;
        float telegraphStart = 85f;
        float chompStart = 110f;
        float chompEnd = 120f;

        float currentTimer = aiTimer++;

        bool prevCanDamage = canDamage;
        canDamage = currentTimer >= chompStart && currentTimer <= chompEnd;
        if (canDamage != prevCanDamage && Main.netMode != NetmodeID.MultiplayerClient)
            Projectile.netUpdate = true;

        telegraphGlow = currentTimer >= telegraphStart && currentTimer < chompStart
            ? Utils.GetLerpValue(telegraphStart, chompStart, currentTimer, true)
            : 0f;
        drawTrail = currentTimer >= chompStart;

        float openDist = 230f;
        float pullback = 24f;
        float collideDist = 14f;

        Vector2 chompAxis = ChompAngle.ToRotationVector2();
        Vector2 jawAxis = (ChompAngle + MathHelper.PiOver2).ToRotationVector2();
        float biteAngle = (-JawSide * chompAxis).ToRotation();

        float slot = ToothIndex - 3.5f;
        float arch = -(slot * slot) * 1.4f;

        if (currentTimer <= chompEnd)
        {
            Projectile.alpha = Math.Max(0, Projectile.alpha - 45);
        }
        else
        {
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation = biteAngle;
            Projectile.alpha = Math.Min(255, Projectile.alpha + 25);

            if (biteFlash > 0f)
                biteFlash = MathF.Max(0f, biteFlash - 0.1f);

            if (Projectile.alpha >= 255)
                Projectile.Kill();

            return;
        }

        if (currentTimer < fallEnd)
        {
            Projectile.velocity.X *= 0.96f;
            Projectile.velocity.Y = MathF.Min(Projectile.velocity.Y + 0.30f, 7f);

            if (Projectile.velocity.LengthSquared() > 0.1f)
                Projectile.rotation = Utils.AngleLerp(Projectile.rotation, Projectile.velocity.ToRotation(), 0.2f);

            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (currentTimer < moveStart)
        {
            Projectile.velocity *= 0.90f;
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, biteAngle, 0.08f);
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        bool hasTarget = TargetPlayer >= 0 && TargetPlayer < Main.maxPlayers && Main.player[TargetPlayer].active;
        Vector2 liveCenter = hasTarget ? Main.player[TargetPlayer].Center : Projectile.Center;
        Vector2 targetVel = hasTarget ? Main.player[TargetPlayer].velocity : Vector2.Zero;

        if (currentTimer < telegraphStart)
        {
            float t = Utils.GetLerpValue(moveStart, telegraphStart, currentTimer, true);
            Vector2 goalPos = liveCenter
                + chompAxis * (JawSide * (openDist + arch))
                + jawAxis * (slot * 26f);

            Vector2 toGoal = goalPos - Projectile.Center;
            float pullStrength = MathHelper.Lerp(0.08f, 0.34f, t * t);
            Vector2 desiredVel = toGoal * pullStrength + targetVel * t;
            if (desiredVel.LengthSquared() > 38f * 38f)
                desiredVel = Vector2.Normalize(desiredVel) * 38f;

            Projectile.velocity = Vector2.Lerp(Projectile.velocity, desiredVel, MathHelper.Lerp(0.14f, 0.45f, t));
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, biteAngle, MathHelper.Lerp(0.12f, 0.32f, t));
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (currentTimer == telegraphStart)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                lockedCenter = liveCenter;
                centerLocked = true;
                Projectile.netUpdate = true;

                if (JawSide == -1)
                {
                    Vector2 rayStart = lockedCenter
                        + chompAxis * (-(openDist + pullback + arch))
                        + jawAxis * (slot * 26f);

                    Projectile.NewProjectile(
                        Projectile.GetSource_FromAI(),
                        rayStart,
                        chompAxis,
                        ModContent.ProjectileType<FreeTelegraph>(),
                        0,
                        0f,
                        -1,
                        0f,
                        (openDist + pullback + arch) * 2f,
                        (chompStart - telegraphStart) * 2f
                    );
                }
            }
            else if (!centerLocked)
            {
                lockedCenter = liveCenter;
            }
        }

        Vector2 anchor = centerLocked ? lockedCenter : liveCenter;

        if (currentTimer < chompStart)
        {
            float t = Utils.GetLerpValue(telegraphStart, chompStart, currentTimer, true);
            float pull = MathHelper.SmoothStep(0f, pullback, t);
            Vector2 goalPos = anchor
                + chompAxis * (JawSide * (openDist + pull + arch))
                + jawAxis * (slot * 26f);

            Projectile.velocity = Vector2.Zero;
            Projectile.Center = Vector2.Lerp(Projectile.Center, goalPos, 0.35f);
            Projectile.rotation = biteAngle;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (currentTimer == chompStart)
        {
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            Array.Fill(Projectile.oldRot, biteAngle);
            biteFlash = 1f;

            if (!Main.dedServ && ToothIndex == 0 && JawSide == -1)
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.2f, Volume = 0.85f }, anchor);
        }

        float snapT = Utils.GetLerpValue(chompStart, chompEnd, currentTimer, true);
        float snap = MathF.Pow(snapT, 2.2f);
        float dist = MathHelper.Lerp(openDist + pullback, collideDist, snap);
        Vector2 chompGoal = anchor
            + chompAxis * (JawSide * (dist + arch * (1f - snap)))
            + jawAxis * (slot * 26f);

        Projectile.velocity = chompGoal - Projectile.Center;
        Projectile.rotation = biteAngle;

        if (currentTimer == chompEnd)
        {
            biteFlash = 1f;

            if (!Main.dedServ)
            {
                if (ToothIndex == 0 && JawSide == -1)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = 0.25f, Volume = 0.85f }, anchor);

                for (int i = 0; i < 4; i++)
                {
                    Dust dust = Dust.NewDustDirect(
                        Projectile.position,
                        Projectile.width,
                        Projectile.height,
                        DustID.CursedTorch,
                        0f,
                        0f,
                        60,
                        default,
                        1.4f
                    );
                    dust.noGravity = true;
                    dust.velocity = jawAxis * Main.rand.NextFloat(-4f, 4f) + chompAxis * (-JawSide * Main.rand.NextFloat(1f, 3.5f));
                }
            }
        }
        else if (biteFlash > 0f)
        {
            biteFlash = MathF.Max(0f, biteFlash - 0.08f);
        }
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
        return MathHelper.Lerp(0f, 14f, tip) * (1f - progressOnStrip);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float opacity = Projectile.Opacity;

        if (drawTrail)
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

        Color auraColor = new Color(55, 255, 70, 0) * ((0.35f + 0.55f * MathF.Max(telegraphGlow, biteFlash)) * opacity);
        Main.EntitySpriteDraw(tex, drawPos, null, auraColor, spriteRot, texOrigin, Projectile.scale * (1.15f + 0.18f * telegraphGlow), SpriteEffects.None, 0);

        Color featherColor = Color.Lerp(lightColor, Color.White, 0.35f + 0.45f * telegraphGlow) * opacity;
        Main.EntitySpriteDraw(tex, drawPos, null, featherColor, spriteRot, texOrigin, Projectile.scale, SpriteEffects.None, 0);

        if (biteFlash > 0f)
        {
            Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tearTex.Size() * 0.5f;
            float burstScale = 1.6f * Projectile.scale * MathF.Cos(MathHelper.PiOver2 * biteFlash);
            float burstOpacity = opacity * MathF.Sqrt(biteFlash);
            Color flashColor = new Color(95, 255, 110, 0) * burstOpacity;

            Main.EntitySpriteDraw(tearTex, drawPos, null, flashColor, Projectile.rotation, tearOrigin, new Vector2(0.35f, 1.1f) * burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, flashColor, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.35f, 1.1f) * burstScale, SpriteEffects.None, 0);
        }

        return false;
    }
}