using HendecamMod.Common.Systems.Particles;
using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class Blendnado : ModProjectile
{
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public ref float BossIndex => ref Projectile.ai[0];
    public ref float TargetDir => ref Projectile.ai[1];
    public ref float FadeOut => ref Projectile.ai[2];

    public float SpinSpeed;
    public float Rise;

    private float spinTimer;
    private int soundTimer;
    private bool drawFront;
    private bool started;

    private VertexStrip windStrip;
    private Vector2[] bandPos;
    private float[] bandRot;

    public override void SetStaticDefaults()
    {
        Main.projFrames[Projectile.type] = 6;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 4400;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 60;
        Projectile.hide = true;
        Projectile.Opacity = 0f;

        windStrip = new VertexStrip();
        bandPos = new Vector2[16];
        bandRot = new float[16];
    }

    public override bool? CanDamage() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(SpinSpeed);
        writer.Write(Rise);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        SpinSpeed = reader.ReadSingle();
        Rise = reader.ReadSingle();
        started = true;
    }

    public override void AI()
    {
        Projectile.timeLeft = 30;

        int bossIdx = (int)BossIndex;
        if (bossIdx < 0 || bossIdx >= Main.maxNPCs || !Main.npc[bossIdx].active || Main.npc[bossIdx].type != ModContent.NPCType<FreeestBird>())
            FadeOut = 1f;

        float targetDir = TargetDir < 0f ? -1f : 1f;
        if (!started)
        {
            SpinSpeed = targetDir;
            started = true;
        }

        if (FadeOut > 0f)
        {
            SpinSpeed = MathHelper.Lerp(SpinSpeed, 0f, 0.04f);
            Projectile.Opacity -= 0.03f;
            if (Projectile.Opacity <= 0f)
            {
                Projectile.Kill();
                return;
            }
        }
        else
        {
            Projectile.Opacity = Math.Min(1f, Projectile.Opacity + 0.05f);
            Rise = Math.Min(1f, Rise + 0.01f);

            if (Math.Abs(targetDir - SpinSpeed) <= 0.025f)
                SpinSpeed = targetDir;
            else
                SpinSpeed += Math.Sign(targetDir - SpinSpeed) * 0.025f;
        }

        spinTimer += 0.25f * SpinSpeed;

        if (Main.dedServ)
            return;

        float groundY = Projectile.Center.Y;
        float currentHeight = 4000f * Rise;

        if (FadeOut == 0f && Rise > 0.35f)
        {
            Player player = Main.LocalPlayer;
            if (player.active && !player.dead && !player.ghost)
            {
                float dx = Projectile.Center.X - player.Center.X;
                float dist = Math.Abs(dx);
                if (dist > 350f && dist < 2400f)
                {
                    float pullDir = Math.Sign(dx);
                    float pull = MathHelper.Clamp((dist - 350f) / 400f, 0f, 1f) * Projectile.Opacity;
                    player.velocity.X += pullDir * MathHelper.Lerp(0.3f, 1.3f, pull);
                    player.AddBuff(BuffID.WindPushed, 2);

                    if (Main.rand.NextBool(2))
                    {
                        Vector2 streakPos = player.Center + new Vector2(-pullDir * Main.rand.NextFloat(16f, 54f), Main.rand.NextFloat(-34f, 34f));
                        Vector2 streakVel = new(pullDir * Main.rand.NextFloat(14f, 22f), Main.rand.NextFloat(-1.5f, 1.5f));
                        Color streakCol = Color.Lerp(Color.LightCyan, Color.White, Main.rand.NextFloat());
                        streakCol.A = (byte)Main.rand.Next(90, 150);
                        ParticleSystem.SpawnParticle(ParticleID.Streak, streakPos, streakVel, streakCol, 0.7f * pull + 0.25f, Main.rand.NextFloat(0.45f, 0.8f));
                    }

                    if (Main.rand.NextBool(4))
                    {
                        Vector2 gasPos = player.Center + Main.rand.NextVector2Circular(18f, 26f);
                        Vector2 gasVel = new(pullDir * Main.rand.NextFloat(4f, 9f), Main.rand.NextFloat(-1.5f, 0.5f));
                        Color gasCol = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.6f));
                        gasCol.A = (byte)Main.rand.Next(70, 120);
                        ParticleSystem.SpawnParticle(ParticleID.Gas, gasPos, gasVel, gasCol, 0.45f * pull + 0.2f, Main.rand.NextFloat(0.55f, 0.9f), data0: 0.02f);
                    }

                    Dust windDust = Dust.NewDustDirect(player.position, player.width, player.height, DustID.Cloud, pullDir * Main.rand.NextFloat(5f, 10f), Main.rand.NextFloat(-1f, 1f), 110, Color.LightCyan, Main.rand.NextFloat(0.8f, 1.3f));
                    windDust.noGravity = true;
                }
            }
        }

        if (++soundTimer >= 35 && FadeOut == 0f)
        {
            soundTimer = 0;
            float soundY = MathHelper.Clamp(Main.LocalPlayer.Center.Y, groundY - currentHeight, groundY);
            SoundEngine.PlaySound(SoundID.DD2_BookStaffTwisterLoop with { Pitch = MathHelper.Lerp(-0.25f, 0.1f, Math.Abs(SpinSpeed)), Volume = 0.4f * Projectile.Opacity }, new Vector2(Projectile.Center.X, soundY));
        }

        if (Projectile.Opacity <= 0.1f || currentHeight < 50f)
            return;

        for (int k = 0; k < 8; k++)
        {
            float t = (k + Main.rand.NextFloat()) / 8f - 0.5f;
            Vector2 pos = new(Projectile.Center.X + t * 540f, groundY + Main.rand.NextFloat(-12f, 4f));
            Vector2 vel = new(SpinSpeed * Main.rand.NextFloat(1.5f, 4f) + t * 2f, Main.rand.NextFloat(-1.5f, -0.2f));
            Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.7f));
            col.A = (byte)Main.rand.Next(85, 145);

            ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, Main.rand.NextFloat(0.55f, 0.9f) * Projectile.Opacity, Main.rand.NextFloat(1f, 1.5f), data0: Main.rand.NextFloat(0.03f, 0.06f));
        }

        float playerHeight = MathHelper.Clamp(groundY - Main.LocalPlayer.Center.Y, 200f, Math.Max(200f, currentHeight - 200f));
        float minBand = Math.Max(25f, playerHeight - 900f);
        float maxBand = Math.Min(currentHeight, playerHeight + 900f);

        for (int i = 0; i < 4; i++)
        {
            float height = Main.rand.NextFloat(minBand, Math.Max(minBand + 10f, maxBand));
            float radius = MathHelper.Lerp(230f, 400f, Math.Min(1f, height / 350f)) * Main.rand.NextFloat(0.65f, 1.05f);
            float ang = Main.rand.NextFloat(MathHelper.TwoPi);
            float sin = MathF.Sin(ang);

            Vector2 pos = new(Projectile.Center.X + MathF.Cos(ang) * radius, Math.Min(groundY - 8f, groundY - height + sin * 24f));
            Vector2 vel = new(-sin * SpinSpeed * Main.rand.NextFloat(14f, 22f), Main.rand.NextFloat(-2.5f, -0.5f));
            Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.8f));
            col.A = (byte)Main.rand.Next(80, 150);
            if (sin < 0f)
                col = Color.Lerp(col, Color.Black, 0.5f);

            ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, col, Main.rand.NextFloat(0.65f, 1f) * Projectile.Opacity * (sin >= 0f ? 1f : 0.45f), Main.rand.NextFloat(0.75f, 1.2f));
        }

        if (Main.rand.NextBool(3) && currentHeight > 80f)
        {
            float height = Main.rand.NextFloat(minBand, Math.Max(minBand + 10f, maxBand));
            float radius = MathHelper.Lerp(210f, 380f, Math.Min(1f, height / 350f)) * Main.rand.NextFloat(0.55f, 1f);
            float ang = Main.rand.NextFloat(MathHelper.TwoPi);
            Vector2 pos = new(Projectile.Center.X + MathF.Cos(ang) * radius, groundY - height);
            Vector2 vel = new(-MathF.Sin(ang) * SpinSpeed * Main.rand.NextFloat(3f, 7f), Main.rand.NextFloat(-2.5f, -0.8f));
            Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.25f, 0.75f));
            col.A = (byte)Main.rand.Next(70, 130);

            ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, Main.rand.NextFloat(0.4f, 0.75f) * Projectile.Opacity, Main.rand.NextFloat(0.8f, 1.2f), data0: Main.rand.NextFloat(0.025f, 0.05f));
        }
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        drawFront = false;
        behindNPCs.Add(index);
        behindProjectiles.Add(index);
    }

    private void DrawColumn(Texture2D tex, float heightLimit, float width, float scaleY, int frameOffset, float alpha, Color tint, SpriteEffects effects)
    {
        int frames = Main.projFrames[Projectile.type];
        int frameHeight = tex.Height / frames;
        Vector2 origin = new(tex.Width * 0.5f, frameHeight * 0.5f);
        int scroll = (int)(spinTimer * 2f) + frameOffset;
        float step = (frameHeight - 6) * scaleY;
        int rings = (int)(heightLimit / step) + 1;
        float baseScaleX = width / tex.Width;
        float minScreenY = Main.screenPosition.Y - 260f;
        float maxScreenY = Main.screenPosition.Y + Main.screenHeight + 260f;

        for (int k = 0; k < rings; k++)
        {
            float y = k * step;
            float drawWorldY = Projectile.Center.Y - frameHeight * 0.5f * scaleY - y;
            if (drawWorldY < minScreenY || drawWorldY > maxScreenY)
                continue;

            float baseT = Math.Min(1f, y / 350f);
            float widthScale = baseScaleX * (MathHelper.Lerp(0.6f, 1f, baseT) + Math.Max(0f, (y - 900f) / 3100f) * 0.25f);
            float fade = MathHelper.Clamp((heightLimit - y) / 350f, 0f, 1f);

            int frame = (k + scroll) % frames;
            if (frame < 0)
                frame += frames;

            Rectangle rect = new(0, frameHeight * frame, tex.Width, frameHeight);
            float sway = MathF.Sin(k * 0.45f - spinTimer * 0.4f + frameOffset) * MathHelper.Lerp(5f, 18f, baseT);
            Vector2 pos = new(Projectile.Center.X + sway, drawWorldY);
            Color col = Color.Lerp(Lighting.GetColor(pos.ToTileCoordinates()), tint, 0.55f) * (Projectile.Opacity * alpha * fade);

            Main.EntitySpriteDraw(tex, pos - Main.screenPosition, rect, col, 0f, origin, new Vector2(widthScale, scaleY), effects);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (Projectile.Opacity <= 0.01f || Rise <= 0.01f)
            return false;

        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Texture2D glowBall = glowBallTexture.Value;
        float groundY = Projectile.Center.Y;
        float currentHeight = 4000f * Rise;

        if (!drawFront)
        {
            drawFront = true;
            Vector2 corePos = new Vector2(Projectile.Center.X, groundY - currentHeight * 0.45f) - Main.screenPosition;
            Main.EntitySpriteDraw(glowBall, corePos, null, new Color(75, 120, 105, 0) * (0.2f * Projectile.Opacity), 0f, glowBall.Size() * 0.5f, new Vector2(4f, 22f * Rise), SpriteEffects.None, 0);
            DrawColumn(tex, currentHeight, 880f, 3.2f, 0, 0.35f, new Color(115, 145, 135), SpriteEffects.None);
            return false;
        }

        DrawColumn(tex, currentHeight, 760f, 2.8f, 3, 0.25f, new Color(215, 235, 225), SpriteEffects.FlipHorizontally);

        int frames = Main.projFrames[Projectile.type];
        int frameHeight = tex.Height / frames;
        int baseFrame = (int)(spinTimer * 2f) % frames;
        if (baseFrame < 0)
            baseFrame += frames;

        Vector2 basePos = new(Projectile.Center.X, groundY - frameHeight * 0.8f);
        Color baseCol = Color.Lerp(Lighting.GetColor(basePos.ToTileCoordinates()), new Color(225, 240, 230), 0.55f) * (Projectile.Opacity * 0.4f);
        Main.EntitySpriteDraw(tex, basePos - Main.screenPosition, new Rectangle(0, frameHeight * baseFrame, tex.Width, frameHeight), baseCol, 0f, new Vector2(tex.Width * 0.5f, frameHeight * 0.5f), new Vector2(780f / tex.Width, 1.8f), SpriteEffects.None);

        float absSpin = Math.Abs(SpinSpeed);
        if (absSpin > 0.1f && currentHeight > 180f)
        {
            Main.spriteBatch.End();

            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.8f);
            shader.UseOpacity(2.2f);
            shader.Apply();

            float dir = SpinSpeed >= 0f ? 1f : -1f;
            float time = Main.GlobalTimeWrappedHourly;
            int bandCount = 6;

            for (int b = 0; b < bandCount; b++)
            {
                float t = (b / (float)bandCount + time * 0.16f) % 1f;
                float height = MathHelper.Lerp(80f, Math.Max(100f, currentHeight - 160f), t);
                float baseT = Math.Min(1f, height / 350f);
                float radius = MathHelper.Lerp(235f, 395f, baseT) * (1f + Math.Max(0f, (height - 900f) / 3100f) * 0.22f);
                float alpha = Projectile.Opacity * absSpin * 0.22f * MathF.Sin(t * MathHelper.Pi);
                float sweep = MathF.Sin(time * 2f + b * 1.5f) * 0.2f;

                for (int i = 0; i < bandPos.Length; i++)
                {
                    float frac = i / (float)(bandPos.Length - 1);
                    float ang = MathHelper.Lerp(0.4f, 2.65f, frac) + sweep;
                    bandPos[i] = new Vector2(Projectile.Center.X + MathF.Cos(ang) * dir * radius, groundY - height + MathF.Sin(ang) * 30f - frac * 40f);
                }

                for (int i = 0; i < bandPos.Length; i++)
                {
                    Vector2 diff = i < bandPos.Length - 1 ? bandPos[i + 1] - bandPos[i] : bandPos[i] - bandPos[i - 1];
                    bandRot[i] = diff.LengthSquared() > 0.001f ? diff.ToRotation() : 0f;
                }

                Color bandCol = new Color(215, 250, 235, 0) * alpha;
                windStrip.PrepareStripWithProceduralPadding(
                    bandPos,
                    bandRot,
                    p => bandCol * MathF.Sin(p * MathHelper.Pi),
                    p => MathHelper.Lerp(5f, 12f, baseT) * MathF.Sin(p * MathHelper.Pi),
                    -Main.screenPosition,
                    true
                );
                windStrip.DrawTrail();
            }

            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        return false;
    }
}