using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class HoloMeleeSwing : ModProjectile
{
    public int OwnerNPC = -1;
    public float ArcSpan = MathHelper.Pi;

    public override void SetStaticDefaults()
    {
        Main.projFrames[Type] = 4;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 120;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)OwnerNPC);
        writer.Write(ArcSpan);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        OwnerNPC = reader.ReadInt16();
        ArcSpan = reader.ReadSingle();
    }

    public override void AI()
    {
        Projectile.localAI[0] += 3f;
        float percentageOfLife = Projectile.localAI[0] / MathF.Max(1f, Projectile.ai[1]);
        float direction = Projectile.ai[0];
        float velocityRotation = Projectile.velocity.ToRotation();

        if (OwnerNPC >= 0 && OwnerNPC < Main.maxNPCs && Main.npc[OwnerNPC].active)
            Projectile.Center = Main.npc[OwnerNPC].Center;

        Projectile.rotation = velocityRotation + direction * ArcSpan * (percentageOfLife - 0.5f);

        float scaleMulti = 1f;
        float scaleAdder = 1.4f;
        Projectile.scale = (scaleAdder + percentageOfLife * scaleMulti) * Projectile.ai[2];

        if (!Main.dedServ)
        {
            float dustRotation = Projectile.rotation + Main.rand.NextFloatDirection() * MathHelper.PiOver2 * 0.7f;
            Vector2 dustPosition = Projectile.Center + dustRotation.ToRotationVector2() * 80f * Projectile.scale;
            Vector2 dustVelocity = (dustRotation + direction * MathHelper.PiOver2).ToRotationVector2();

            if (Main.rand.NextFloat() * 2f < Projectile.Opacity)
            {
                Color dustColor = Color.Lerp(new Color(85, 255, 125), Color.White, Main.rand.NextFloat() * 0.3f);
                Dust coloredDust = Dust.NewDustPerfect(
                    Projectile.Center + dustRotation.ToRotationVector2() * (Main.rand.NextFloat() * 80f * Projectile.scale + 20f * Projectile.scale),
                    DustID.FireworksRGB,
                    dustVelocity,
                    100,
                    dustColor,
                    0.4f);
                coloredDust.fadeIn = 0.4f + Main.rand.NextFloat() * 0.15f;
                coloredDust.noGravity = true;
            }

            if (Main.rand.NextFloat() * 1.5f < Projectile.Opacity)
            {
                Dust d = Dust.NewDustPerfect(dustPosition, DustID.CursedTorch, dustVelocity, 100, default, 1.1f * Projectile.Opacity);
                d.noGravity = true;
            }
        }

        if (Projectile.localAI[0] >= Projectile.ai[1])
            Projectile.Kill();
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float coneLength = 94f * Projectile.scale;
        float collisionRotation = MathHelper.Pi * 2f / 25f * Projectile.ai[0];
        float maximumAngle = MathHelper.PiOver4;
        float coneRotation = Projectile.rotation + collisionRotation;

        if (targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, coneLength, coneRotation, maximumAngle))
            return true;

        float backOfTheSwing = Utils.Remap(Projectile.localAI[0], Projectile.ai[1] * 0.2f, Projectile.ai[1] * 0.5f, 0.6f, 0f);
        if (backOfTheSwing > 0f)
        {
            float coneRotation2 = coneRotation - MathHelper.PiOver4 * Projectile.ai[0] * backOfTheSwing;
            if (targetHitbox.IntersectsConeSlowMoreAccurate(Projectile.Center, coneLength, coneRotation2, maximumAngle))
                return true;
        }

        return false;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 position = Projectile.Center - Main.screenPosition;
        Texture2D texture = TextureAssets.Projectile[Type].Value;
        Rectangle sourceRectangle = texture.Frame(1, 4);
        Vector2 origin = sourceRectangle.Size() / 2f;
        float scale = Projectile.scale * 1.1f;
        SpriteEffects spriteEffects = Projectile.ai[0] < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None;
        float percentageOfLife = Projectile.localAI[0] / MathF.Max(1f, Projectile.ai[1]);
        float lerpTime = Utils.Remap(percentageOfLife, 0f, 0.6f, 0f, 1f) * Utils.Remap(percentageOfLife, 0.6f, 1f, 1f, 0f);

        Color backDarkColor = new(20, 145, 55, 0);
        Color middleMediumColor = new(65, 245, 110, 0);
        Color frontLightColor = new(170, 255, 195, 0);
        Color whiteCore = new(235, 255, 240, 0);

        Main.EntitySpriteDraw(texture, position, sourceRectangle, backDarkColor * lerpTime, Projectile.rotation + Projectile.ai[0] * MathHelper.PiOver4 * -1f * (1f - percentageOfLife), origin, scale, spriteEffects, 0f);
        Main.EntitySpriteDraw(texture, position, sourceRectangle, middleMediumColor * lerpTime * 0.55f, Projectile.rotation, origin, scale, spriteEffects, 0f);
        Main.EntitySpriteDraw(texture, position, sourceRectangle, frontLightColor * lerpTime * 0.7f, Projectile.rotation, origin, scale * 0.975f, spriteEffects, 0f);
        Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), whiteCore * 0.7f * lerpTime, Projectile.rotation + Projectile.ai[0] * 0.01f, origin, scale, spriteEffects, 0f);
        Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), whiteCore * 0.55f * lerpTime, Projectile.rotation + Projectile.ai[0] * -0.05f, origin, scale * 0.8f, spriteEffects, 0f);
        Main.EntitySpriteDraw(texture, position, texture.Frame(1, 4, 0, 3), whiteCore * 0.4f * lerpTime, Projectile.rotation + Projectile.ai[0] * -0.1f, origin, scale * 0.6f, spriteEffects, 0f);

        for (float i = 0f; i < 8f; i += 1f)
        {
            float edgeRotation = Projectile.rotation + Projectile.ai[0] * i * (MathHelper.Pi * -2f) * 0.025f + Utils.Remap(percentageOfLife, 0f, 1f, 0f, MathHelper.PiOver4) * Projectile.ai[0];
            Vector2 drawPos = position + edgeRotation.ToRotationVector2() * (texture.Width * 0.5f - 6f) * scale;
            DrawPrettyStarSparkle(Projectile.Opacity, SpriteEffects.None, drawPos, middleMediumColor, percentageOfLife, 0f, 0.5f, 0.5f, 1f, edgeRotation, new Vector2(0f, Utils.Remap(percentageOfLife, 0f, 1f, 3f, 0f)) * scale, Vector2.One * scale);
        }

        Vector2 drawPos2 = position + (Projectile.rotation + Utils.Remap(percentageOfLife, 0f, 1f, 0f, MathHelper.PiOver4) * Projectile.ai[0]).ToRotationVector2() * (texture.Width * 0.5f - 4f) * scale;
        DrawPrettyStarSparkle(Projectile.Opacity, SpriteEffects.None, drawPos2, middleMediumColor, percentageOfLife, 0f, 0.5f, 0.5f, 1f, 0f, new Vector2(2f, Utils.Remap(percentageOfLife, 0f, 1f, 4f, 1f)) * scale, Vector2.One * scale);
        return false;
    }

    private static void DrawPrettyStarSparkle(float opacity, SpriteEffects dir, Vector2 drawPos, Color shineColor, float flareCounter, float fadeInStart, float fadeInEnd, float fadeOutStart, float fadeOutEnd, float rotation, Vector2 scale, Vector2 fatness)
    {
        Texture2D sparkleTexture = TextureAssets.Extra[98].Value;
        Color bigColor = shineColor * opacity * 0.5f;
        bigColor.A = 0;
        Vector2 origin = sparkleTexture.Size() / 2f;
        Color smallColor = new Color(225, 255, 230, 0) * (opacity * 0.65f);
        float lerpValue = Utils.GetLerpValue(fadeInStart, fadeInEnd, flareCounter, clamped: true) * Utils.GetLerpValue(fadeOutEnd, fadeOutStart, flareCounter, clamped: true);
        Vector2 scaleLeftRight = new Vector2(fatness.X * 0.5f, scale.X) * lerpValue;
        Vector2 scaleUpDown = new Vector2(fatness.Y * 0.5f, scale.Y) * lerpValue;
        bigColor *= lerpValue;
        smallColor *= lerpValue;
        Main.EntitySpriteDraw(sparkleTexture, drawPos, null, bigColor, MathHelper.PiOver2 + rotation, origin, scaleLeftRight, dir);
        Main.EntitySpriteDraw(sparkleTexture, drawPos, null, bigColor, rotation, origin, scaleUpDown, dir);
        Main.EntitySpriteDraw(sparkleTexture, drawPos, null, smallColor, MathHelper.PiOver2 + rotation, origin, scaleLeftRight * 0.6f, dir);
        Main.EntitySpriteDraw(sparkleTexture, drawPos, null, smallColor, rotation, origin, scaleUpDown * 0.6f, dir);
    }
}