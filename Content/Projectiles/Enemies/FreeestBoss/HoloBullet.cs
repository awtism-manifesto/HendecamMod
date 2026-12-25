using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class HoloBullet : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    public MiscShaderData Shader => GameShaders.Misc["MagicMissile"];
    public VertexStrip TrailStrip = new();

    private const int MaxBounces = 10;
    private const float BouncePauseDuration = 26f;

    private int BossIndex => (int)Projectile.ai[0];
    private float pauseTimer;
    private int bounces;
    private Vector2 nextVelocity;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 30;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 10;
        Projectile.height = 10;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 600;
        Projectile.penetrate = -1;
        Projectile.extraUpdates = 2;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(pauseTimer);
        writer.Write((byte)bounces);
        writer.WriteVector2(nextVelocity);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        pauseTimer = reader.ReadSingle();
        bounces = reader.ReadByte();
        nextVelocity = reader.ReadVector2();
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();
    }

    public override bool? CanDamage() => pauseTimer <= 0f;

    public static float GetDistanceToBoxEdge(Vector2 origin, Vector2 dir, Vector2 boxCenter)
    {
        float halfW = ScreenshotFrame.BoxWidth * 0.5f - 6f;
        float halfH = ScreenshotFrame.BoxHeight * 0.5f - 6f;
        float minX = boxCenter.X - halfW;
        float maxX = boxCenter.X + halfW;
        float minY = boxCenter.Y - halfH;
        float maxY = boxCenter.Y + halfH;

        float tx = float.MaxValue;
        if (dir.X > 0.0001f)
            tx = (maxX - origin.X) / dir.X;
        else if (dir.X < -0.0001f)
            tx = (minX - origin.X) / dir.X;

        float ty = float.MaxValue;
        if (dir.Y > 0.0001f)
            ty = (maxY - origin.Y) / dir.Y;
        else if (dir.Y < -0.0001f)
            ty = (minY - origin.Y) / dir.Y;

        float dist = MathF.Min(tx, ty);
        return dist is > 8f and < 4000f ? dist : 1600f;
    }

    private bool TryGetBoxCenter(out Vector2 boxCenter)
    {
        int frameType = ModContent.ProjectileType<ScreenshotFrame>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == frameType && proj.ai[2] == 1f && (BossIndex < 0 || (int)proj.ai[0] == BossIndex))
            {
                boxCenter = proj.Center;
                return true;
            }
        }

        boxCenter = Vector2.Zero;
        return false;
    }

    public override void AI()
    {
        Lighting.AddLight(Projectile.Center, 0.2f, 0.85f, 0.6f);

        if (pauseTimer > 0f)
        {
            Projectile.extraUpdates = 0;
            Projectile.velocity = Vector2.Zero;
            Projectile.timeLeft = Math.Max(Projectile.timeLeft, 60);
            Projectile.rotation = nextVelocity.ToRotation();
            pauseTimer--;

            if (pauseTimer <= 0f)
            {
                Projectile.extraUpdates = 2;
                Projectile.velocity = nextVelocity;
                Array.Fill(Projectile.oldPos, Vector2.Zero);

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item40 with { Pitch = 0.25f + bounces * 0.04f, Volume = 0.7f }, Projectile.Center);
                    Vector2 dir = nextVelocity.SafeNormalize(Vector2.UnitX);
                    for (int i = 0; i < 4; i++)
                        ParticleSystem.SpawnParticle(ParticleID.Streak, Projectile.Center, dir.RotatedByRandom(0.5f) * Main.rand.NextFloat(5f, 10f), new Color(115, 255, 200), 0.9f, 0.35f, data0: 8f);
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;
            }

            return;
        }

        Projectile.extraUpdates = 2;
        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ && Main.rand.NextBool(6))
        {
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                ParticleID.Glowy,
                Projectile.Center + Main.rand.NextVector2Circular(2f, 2f),
                -Projectile.velocity * 0.1f,
                new Color(85, 255, 190),
                0.75f,
                0.24f,
                data0: 12f,
                data1: 2f,
                data2: 6f,
                data3: 0.92f
            );
        }

        if (!TryGetBoxCenter(out Vector2 boxCenter))
        {
            Projectile.timeLeft = Math.Min(Projectile.timeLeft, 90);
            return;
        }

        Projectile.timeLeft = Math.Max(Projectile.timeLeft, 120);

        float halfW = ScreenshotFrame.BoxWidth * 0.5f - 6f;
        float halfH = ScreenshotFrame.BoxHeight * 0.5f - 6f;
        float minX = boxCenter.X - halfW;
        float maxX = boxCenter.X + halfW;
        float minY = boxCenter.Y - halfH;
        float maxY = boxCenter.Y + halfH;

        bool hitX = false;
        bool hitY = false;
        Vector2 center = Projectile.Center;

        if (center.X <= minX && Projectile.velocity.X < 0f)
        {
            center.X = minX;
            hitX = true;
        }
        else if (center.X >= maxX && Projectile.velocity.X > 0f)
        {
            center.X = maxX;
            hitX = true;
        }

        if (center.Y <= minY && Projectile.velocity.Y < 0f)
        {
            center.Y = minY;
            hitY = true;
        }
        else if (center.Y >= maxY && Projectile.velocity.Y > 0f)
        {
            center.Y = maxY;
            hitY = true;
        }

        if (!hitX && !hitY)
            return;

        Projectile.Center = center;

        if (bounces >= MaxBounces)
        {
            Projectile.Kill();
            return;
        }

        bounces++;
        nextVelocity = new Vector2(hitX ? -Projectile.velocity.X : Projectile.velocity.X, hitY ? -Projectile.velocity.Y : Projectile.velocity.Y);
        Projectile.velocity = Vector2.Zero;
        Projectile.extraUpdates = 0;
        pauseTimer = BouncePauseDuration;
        Projectile.rotation = nextVelocity.ToRotation();

        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Item10 with { Pitch = 0.45f + bounces * 0.03f, Volume = 0.65f }, Projectile.Center);
            for (int i = 0; i < 6; i++)
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center, Main.rand.NextVector2Circular(3.5f, 3.5f), new Color(110, 255, 200), 0.9f, 0.35f, data0: 18f, data1: 2f, data2: 9f, data3: 0.9f);
        }

        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            Vector2 nextDir = nextVelocity.SafeNormalize(Vector2.UnitX);
            float rayLen = GetDistanceToBoxEdge(Projectile.Center, nextDir, boxCenter);
            Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, nextDir, ModContent.ProjectileType<HoloBouncyTelegraph>(), 0, 0f, -1, 0f, rayLen, BouncePauseDuration);
            Projectile.netUpdate = true;
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (Main.dedServ)
            return;

        SoundEngine.PlaySound(SoundID.Item10 with { Pitch = 0.45f, Volume = 0.45f }, Projectile.Center);

        for (int i = 0; i < 6; i++)
        {
            Vector2 vel = Main.rand.NextVector2Circular(4.5f, 4.5f);
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center, vel, new Color(85, 255, 190), 0.9f, 0.35f, data0: 16f, data1: 2f, data2: 8f, data3: 0.92f);
        }
    }

    public override Color? GetAlpha(Color lightColor) => Color.White;

    private Color StripColors(float progressOnStrip)
    {
        float fade = 1f - Utils.GetLerpValue(0f, 0.96f, progressOnStrip, true);
        Color color = Color.Lerp(new Color(225, 255, 245), new Color(65, 255, 180), Utils.GetLerpValue(0f, 0.45f, progressOnStrip, true));
        color *= fade * fade;
        color.A = (byte)(color.A * 0.45f);
        return color * Projectile.Opacity;
    }

    private float StripWidth(float progressOnStrip) => MathHelper.Lerp(20f, 2f, progressOnStrip) * Projectile.scale;

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Texture2D orbTex = PlayerHologram.glowBallTexture.Value;

        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float rot = Projectile.velocity == Vector2.Zero ? Projectile.rotation : Projectile.velocity.ToRotation();
        Color mainCol = new(65, 255, 180, 0);
        Color coreCol = new(235, 255, 245, 0);

        if (pauseTimer > 0f)
        {
            float flash = 0.55f + 0.45f * MathF.Sin((BouncePauseDuration - pauseTimer) * 0.85f);
            Main.EntitySpriteDraw(orbTex, drawPos, null, mainCol * (0.95f * flash), 0f, orbTex.Size() * 0.5f, (0.38f + 0.25f * flash) * Projectile.scale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(orbTex, drawPos, null, coreCol * flash, 0f, orbTex.Size() * 0.5f, (0.18f + 0.1f * flash) * Projectile.scale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, coreCol * flash, rot + MathHelper.PiOver4, tearTex.Size() * 0.5f, new Vector2(0.24f, 1.05f) * flash, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tearTex, drawPos, null, mainCol * flash, rot - MathHelper.PiOver4, tearTex.Size() * 0.5f, new Vector2(0.24f, 1.05f) * flash, SpriteEffects.None, 0);
            return false;
        }

        Shader.Apply(null);
        TrailStrip.PrepareStrip(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, Projectile.Size * 0.5f - Main.screenPosition, Projectile.oldPos.Length, true);
        TrailStrip.DrawTrail();
        Main.pixelShader.CurrentTechnique.Passes[0].Apply();

        Main.EntitySpriteDraw(orbTex, drawPos, null, mainCol * (0.7f * Projectile.Opacity), rot, orbTex.Size() * 0.5f, new Vector2(0.45f, 0.16f) * Projectile.scale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos, null, mainCol * Projectile.Opacity, rot + MathHelper.PiOver2, tearTex.Size() * 0.5f, new Vector2(0.30f, 0.95f) * Projectile.scale, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos, null, coreCol * Projectile.Opacity, rot + MathHelper.PiOver2, tearTex.Size() * 0.5f, new Vector2(0.15f, 0.65f) * Projectile.scale, SpriteEffects.None, 0);
        return false;
    }
}