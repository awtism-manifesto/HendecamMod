using HendecamMod.Common.Systems.Assets;
using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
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

public class HologramProj : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    public VertexStrip TrailStrip = new();

    private int Style => (int)Projectile.ai[0];
    private ref float Param => ref Projectile.ai[1];
    public ref float aiTimer => ref Projectile.ai[2];

    private bool canDamage = true;
    private bool launched;
    private byte dashStep;
    private float lockedAngle;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 16;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 22;
        Projectile.height = 22;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 180;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(new BitsByte(canDamage, launched));
        writer.Write(dashStep);
        writer.Write(lockedAngle);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        canDamage = flags[0];
        launched = flags[1];
        dashStep = reader.ReadByte();
        lockedAngle = reader.ReadSingle();
    }

    public override bool? CanDamage() => canDamage;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float point = 0f;
        if (Style == 6)
            return canDamage && Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, Projectile.Center + lockedAngle.ToRotationVector2() * 340f, 24f, ref point);

        if (Style == 0)
        {
            Vector2 perp = (lockedAngle + MathHelper.PiOver2).ToRotationVector2() * 44f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - perp, Projectile.Center + perp, 24f, ref point);
        }

        return base.Colliding(projHitbox, targetHitbox);
    }

    public override void AI()
    {
        float t = aiTimer++;

        if (Style == 0)
        {
            if (t == 0f)
            {
                lockedAngle = Param;
                Projectile.timeLeft = 25;
                canDamage = true;
            }
            Projectile.velocity *= 0.92f;
            Projectile.rotation = lockedAngle;
            Projectile.alpha = (int)(Utils.GetLerpValue(10f, 25f, t, true) * 255f);
            return;
        }

        if (Style is 1 or 2 or 3)
        {
            if (t == 0f)
            {
                Projectile.timeLeft = Style == 2 ? 105 : 135;
                canDamage = true;
            }
            if (Style == 1 && Projectile.velocity.LengthSquared() < 18f * 18f)
                Projectile.velocity *= 1.025f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            return;
        }

        if (Style == 4)
        {
            if (t == 0f)
            {
                Projectile.timeLeft = 160;
                canDamage = true;
            }
            int targetIdx = (int)Param;
            if (t < 55f && targetIdx >= 0 && targetIdx < Main.maxPlayers && Main.player[targetIdx].active)
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, (Main.player[targetIdx].Center - Projectile.Center).SafeNormalize(Vector2.UnitX) * 9.5f, 0.04f);
            Projectile.rotation = Projectile.velocity.ToRotation();
            return;
        }

        if (Style == 5)
        {
            if (t == 0f)
            {
                Projectile.timeLeft = 155;
                canDamage = false;
                launched = false;
                int targetIdx = (int)Param;
                Vector2 targetPos = targetIdx >= 0 && targetIdx < Main.maxPlayers && Main.player[targetIdx].active ? Main.player[targetIdx].Center : Projectile.Center + Vector2.UnitY * 100f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    lockedAngle = (targetPos - Projectile.Center).ToRotation();
                    Projectile.netUpdate = true;
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, lockedAngle.ToRotationVector2(), ModContent.ProjectileType<FreeTelegraph>(), 0, 0f, -1, 0f, 1800f, 68f);
                }
            }

            if (!launched && t < 34f)
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation = lockedAngle;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                return;
            }

            if (!launched)
            {
                launched = true;
                canDamage = true;
                Projectile.velocity = lockedAngle.ToRotationVector2() * 6.5f;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                Array.Fill(Projectile.oldRot, lockedAngle);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;
            }

            if (Projectile.velocity.LengthSquared() < 20f * 20f)
                Projectile.velocity *= 1.06f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            return;
        }

        if (Style == 6)
        {
            if (t == 0f)
            {
                lockedAngle = Param;
                Projectile.timeLeft = 36;
                canDamage = false;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, lockedAngle.ToRotationVector2(), ModContent.ProjectileType<FreeTelegraph>(), 0, 0f, -1, 0f, 340f, 40f);
            }

            canDamage = t >= 20f && t <= 30f;
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation = lockedAngle;
            return;
        }

        if (Style == 7)
        {
            if (t < 0f)
            {
                Projectile.velocity *= 0.92f;
                canDamage = false;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                return;
            }

            int cycle = (int)(t / 58f);
            if (cycle >= 2)
            {
                Projectile.Kill();
                return;
            }

            float localT = t % 58f;
            int targetIdx = (int)Param;
            Vector2 targetPos = targetIdx >= 0 && targetIdx < Main.maxPlayers && Main.player[targetIdx].active ? Main.player[targetIdx].Center : Projectile.Center + Vector2.UnitX * 100f;

            if (localT < 24f)
            {
                canDamage = dashStep > 0;
                Projectile.velocity *= 0.85f;
                Projectile.rotation = Utils.AngleLerp(Projectile.rotation, (targetPos - Projectile.Center).ToRotation(), 0.20f);
                if (localT >= 18f && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    lockedAngle = (targetPos - Projectile.Center).ToRotation();
                    Projectile.netUpdate = true;
                }
            }
            else if (dashStep <= cycle)
            {
                canDamage = true;
                dashStep = (byte)(cycle + 1);
                Projectile.velocity = lockedAngle.ToRotationVector2() * 13.5f;
                Projectile.rotation = lockedAngle;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                Array.Fill(Projectile.oldRot, lockedAngle);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;
            }
            else
            {
                canDamage = true;
                Projectile.velocity *= 0.96f;
                if (Projectile.velocity.LengthSquared() > 0.1f)
                    Projectile.rotation = Projectile.velocity.ToRotation();
            }

            return;
        }

        if (Style == 8)
        {
            if (t == 0f)
            {
                Projectile.timeLeft = 150;
                canDamage = true;
            }

            Projectile.velocity.Y = MathF.Min(Projectile.velocity.Y + 0.28f, 13f);
            Projectile.rotation += 0.34f * (Param >= 0f ? 1f : -1f);

            if (dashStep == 0 && t > 10f && Projectile.velocity.Y > 0f && Collision.SolidCollision(Projectile.position, Projectile.width, Projectile.height))
            {
                dashStep = 1;
                Projectile.velocity.Y = -MathF.Max(7.5f, Projectile.velocity.Y * 0.78f);
                Projectile.velocity.X *= 1.05f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item56 with { Pitch = 0.2f, Volume = 0.65f }, Projectile.Center);
            }

            return;
        }

        if (Style == 9)
        {
            if (t == 0f)
            {
                lockedAngle = Param;
                Projectile.timeLeft = 115;
                canDamage = false;
                launched = false;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, lockedAngle.ToRotationVector2(), ModContent.ProjectileType<FreeTelegraph>(), 0, 0f, -1, 0f, 520f, 26f);
            }

            if (!launched && t < 22f)
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation += 0.45f;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                return;
            }

            if (!launched)
            {
                launched = true;
                canDamage = true;
                Projectile.velocity = lockedAngle.ToRotationVector2() * 21f;
                Array.Fill(Projectile.oldPos, Vector2.Zero);
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;
            }

            Projectile.velocity -= lockedAngle.ToRotationVector2() * 0.68f;
            if (Projectile.velocity.LengthSquared() > 21f * 21f)
                Projectile.velocity = Projectile.velocity.SafeNormalize(Vector2.UnitX) * 21f;

            Projectile.rotation += 0.48f;
        }
    }

    private Color GetStyleColor()
    {
        return Style switch
        {
            0 or 1 => new Color(85, 255, 125, 0),
            2 or 3 => new Color(65, 255, 180, 0),
            4 or 5 => new Color(75, 235, 255, 0),
            6 or 7 => new Color(165, 255, 85, 0),
            _ => new Color(215, 255, 75, 0)
        };
    }

    private Color StripColors(float p)
    {
        float fade = 1f - p;
        Color c = GetStyleColor() * (fade * fade * Projectile.Opacity);
        c.A = 0;
        return c;
    }

    private float StripWidth(float p)
    {
        float lead = Utils.GetLerpValue(0f, 0.15f, p, true);
        float maxWidth = Style == 2 ? 10f : (Style is 8 or 9 ? 16f : 14f);
        return MathHelper.Lerp(0f, maxWidth, 1f - (1f - lead) * (1f - lead)) * (1f - p);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D glowBall = PlayerHologram.glowBallTexture.Value;
        Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        Vector2 tearOrigin = tear.Size() * 0.5f;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Color col = GetStyleColor() * Projectile.Opacity;
        Color core = new Color(230, 255, 235, 0) * Projectile.Opacity;

        if (Style == 6)
        {
            if (aiTimer < 20f)
            {
                float charge = Utils.GetLerpValue(0f, 20f, aiTimer, true);
                Main.EntitySpriteDraw(glowBall, drawPos, null, col * charge, 0f, glowOrigin, 0.35f * charge, SpriteEffects.None, 0);
                return false;
            }

            float fade = 1f - Utils.GetLerpValue(20f, 36f, aiTimer, true);
            float len = 340f * MathF.Min(1f, Utils.GetLerpValue(20f, 23f, aiTimer, true));
            Vector2 tipPos = drawPos + lockedAngle.ToRotationVector2() * len;

            Main.EntitySpriteDraw(pixel, drawPos, new Rectangle(0, 0, 1, 1), col * (0.55f * fade), lockedAngle, new Vector2(0f, 0.5f), new Vector2(len, 16f * fade), SpriteEffects.None, 0);
            Main.EntitySpriteDraw(pixel, drawPos, new Rectangle(0, 0, 1, 1), core * (0.95f * fade), lockedAngle, new Vector2(0f, 0.5f), new Vector2(len, 5f * fade), SpriteEffects.None, 0);
            Main.EntitySpriteDraw(glowBall, tipPos, null, col * fade, 0f, glowOrigin, 0.45f * fade, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tear, tipPos, null, core * fade, lockedAngle + MathHelper.PiOver2, tearOrigin, new Vector2(0.35f, 1.2f) * fade, SpriteEffects.None, 0);
            return false;
        }

        if (Style != 0 && Projectile.velocity.LengthSquared() > 4f)
        {
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.8f);
            shader.UseOpacity(2f);
            shader.Apply();

            TrailStrip.PrepareStripWithProceduralPadding(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, Projectile.Size * 0.5f - Main.screenPosition, true);
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        }

        if (Style is 8 or 9)
        {
            Texture2D weaponTex = PlayerHologram.stupidWeaponTexture.Value;
            float drawScale = Style == 9 ? 1.35f : 1.05f;
            Color solidTint = Color.Lerp(Color.White, new Color(col.R, col.G, col.B), 0.5f) * (0.9f * Projectile.Opacity);

            Main.EntitySpriteDraw(glowBall, drawPos, null, col * 0.45f, 0f, glowOrigin, 0.34f * drawScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(weaponTex, drawPos, null, solidTint, Projectile.rotation, weaponTex.Size() * 0.5f, drawScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(weaponTex, drawPos, null, col * 0.65f, Projectile.rotation, weaponTex.Size() * 0.5f, drawScale * 1.08f, SpriteEffects.None, 0);
            return false;
        }

        if (Style == 0)
        {
            float slashRot = lockedAngle + MathHelper.PiOver2;
            Main.EntitySpriteDraw(glowBall, drawPos, null, col * 0.55f, 0f, glowOrigin, 0.55f, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tear, drawPos, null, col * 0.9f, slashRot, tearOrigin, new Vector2(0.75f, 2.2f), SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tear, drawPos, null, core, slashRot, tearOrigin, new Vector2(0.35f, 1.55f), SpriteEffects.None, 0);
            return false;
        }

        if (Style == 4)
        {
            float pulse = 0.85f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.whoAmI);
            Main.EntitySpriteDraw(glowBall, drawPos, null, col * 0.85f, 0f, glowOrigin, 0.42f * pulse, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(glowBall, drawPos, null, core * 0.95f, 0f, glowOrigin, 0.18f * pulse, SpriteEffects.None, 0);
            return false;
        }

        float rot = Projectile.rotation + MathHelper.PiOver2;
        Vector2 scale = Style switch
        {
            1 => new Vector2(0.55f, 1.35f),
            2 => new Vector2(0.28f, 1.65f),
            3 => new Vector2(0.32f, 0.95f),
            5 => new Vector2(0.36f, 1.45f),
            _ => new Vector2(0.40f, 1.05f)
        };

        Main.EntitySpriteDraw(glowBall, drawPos, null, col * 0.55f, 0f, glowOrigin, 0.30f, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tear, drawPos, null, col * 0.95f, rot, tearOrigin, scale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tear, drawPos, null, core, rot, tearOrigin, scale * 0.52f, SpriteEffects.None, 0);
        return false;
    }
}