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

public class HoloArrow : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    public MiscShaderData Shader => GameShaders.Misc["MagicMissile"];
    public VertexStrip TrailStrip = new();

    private const float RecallTelegraphDuration = 22f;

    public int OwnerNPC => (int)Projectile.ai[0];
    private int BossIndex => (int)Projectile.ai[1];
    public ref float ArrowState => ref Projectile.ai[2];

    private float stateTimer;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;
        ProjectileID.Sets.TrailCacheLength[Type] = 20;
        ProjectileID.Sets.TrailingMode[Type] = 2;
    }

    public override void SetDefaults()
    {
        Projectile.width = 14;
        Projectile.height = 14;
        Projectile.aiStyle = -1;
        Projectile.friendly = false;
        Projectile.hostile = true;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.timeLeft = 600;
        Projectile.penetrate = -1;
        Projectile.extraUpdates = 1;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(stateTimer);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        stateTimer = reader.ReadSingle();
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();
    }

    public override bool? CanDamage() => ArrowState is 0f or 3f;

    public void StartRecall()
    {
        if (ArrowState >= 2f)
            return;

        ArrowState = 2f;
        stateTimer = 0f;
        Projectile.velocity = Vector2.Zero;
        Projectile.extraUpdates = 0;
        Projectile.netUpdate = true;
    }

    private bool TryGetOwner(out NPC owner)
    {
        if (OwnerNPC >= 0 && OwnerNPC < Main.maxNPCs)
        {
            NPC candidate = Main.npc[OwnerNPC];
            if (candidate.active && candidate.type == ModContent.NPCType<PlayerHologram>() && candidate.ai[0] != (float)PlayerHologram.ActionState.Dissolve)
            {
                owner = candidate;
                return true;
            }
        }

        owner = null;
        return false;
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
        if (!TryGetOwner(out NPC owner))
        {
            Projectile.Kill();
            return;
        }

        Lighting.AddLight(Projectile.Center, 0.2f, 0.85f, 0.45f);
        Projectile.timeLeft = Math.Max(Projectile.timeLeft, 120);
        stateTimer++;

        if (ArrowState == 0f)
        {
            Projectile.extraUpdates = 1;
            if (Projectile.velocity != Vector2.Zero)
                Projectile.rotation = Projectile.velocity.ToRotation();

            if (!Main.dedServ && Main.rand.NextBool(4))
            {
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                    ParticleID.Glowy,
                    Projectile.Center + Main.rand.NextVector2Circular(3f, 3f),
                    -Projectile.velocity * 0.1f,
                    new Color(80, 255, 130),
                    0.75f,
                    0.22f,
                    data0: 12f,
                    data1: 2f,
                    data2: 6f,
                    data3: 0.92f
                );
            }

            if (TryGetBoxCenter(out Vector2 boxCenter))
            {
                float halfW = ScreenshotFrame.BoxWidth * 0.5f - 8f;
                float halfH = ScreenshotFrame.BoxHeight * 0.5f - 8f;
                Vector2 clamped = new(
                    MathHelper.Clamp(Projectile.Center.X, boxCenter.X - halfW, boxCenter.X + halfW),
                    MathHelper.Clamp(Projectile.Center.Y, boxCenter.Y - halfH, boxCenter.Y + halfH)
                );

                if (clamped != Projectile.Center)
                {
                    Projectile.Center = clamped;
                    PinArrow();
                }
            }
            else if (stateTimer >= 80f)
            {
                PinArrow();
            }

            return;
        }

        if (ArrowState == 1f)
        {
            Projectile.extraUpdates = 0;
            Projectile.velocity = Vector2.Zero;
            return;
        }

        if (ArrowState == 2f)
        {
            Projectile.extraUpdates = 0;
            Projectile.velocity = Vector2.Zero;
            float toOwnerRot = (owner.Center - Projectile.Center).ToRotation();
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, toOwnerRot, 0.25f);

            if (stateTimer >= RecallTelegraphDuration)
            {
                ArrowState = 3f;
                stateTimer = 0f;
                Projectile.extraUpdates = 1;
                Vector2 dir = (owner.Center - Projectile.Center).SafeNormalize(Vector2.UnitX);
                Projectile.velocity = dir * 15f;
                Projectile.rotation = dir.ToRotation();
                Array.Fill(Projectile.oldPos, Vector2.Zero);

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item5 with { Pitch = 0.35f, Volume = 0.55f }, Projectile.Center);
                    for (int i = 0; i < 4; i++)
                        ParticleSystem.SpawnParticle(ParticleID.Streak, Projectile.Center, dir.RotatedByRandom(0.45f) * Main.rand.NextFloat(5f, 10f), new Color(115, 255, 145), 0.9f, 0.35f, data0: 9f);
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    Projectile.netUpdate = true;
            }

            return;
        }

        Projectile.extraUpdates = 1;
        Vector2 toOwner = owner.Center - Projectile.Center;
        float dist = toOwner.Length();

        if (dist <= 30f || stateTimer >= 160f)
        {
            if (!Main.dedServ)
            {
                for (int i = 0; i < 4; i++)
                    ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, owner.Center, Main.rand.NextVector2Circular(3f, 3f), new Color(90, 255, 135), 0.85f, 0.3f, data0: 14f, data1: 2f, data2: 7f, data3: 0.9f);
            }

            Projectile.Kill();
            return;
        }

        float speed = MathF.Min(15f + stateTimer * 0.22f, 26f);
        Projectile.velocity = (toOwner / dist) * speed;
        Projectile.rotation = Projectile.velocity.ToRotation();
    }

    private void PinArrow()
    {
        ArrowState = 1f;
        stateTimer = 0f;
        Projectile.velocity = Vector2.Zero;
        Projectile.extraUpdates = 0;

        if (!Main.dedServ)
        {
            SoundEngine.PlaySound(SoundID.Dig with { Pitch = 0.4f, Volume = 0.45f }, Projectile.Center);
            for (int i = 0; i < 4; i++)
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center, Main.rand.NextVector2Circular(3f, 3f), new Color(90, 255, 140), 0.85f, 0.28f, data0: 14f, data1: 2f, data2: 7f, data3: 0.9f);
        }

        if (Main.netMode != NetmodeID.MultiplayerClient)
            Projectile.netUpdate = true;
    }

    private Color StripColors(float p)
    {
        float fade = 1f - p;
        Color c = Color.Lerp(new Color(225, 255, 230), new Color(65, 255, 115), Utils.GetLerpValue(0f, 0.45f, p, true));
        c *= fade * fade * Projectile.Opacity;
        c.A = 0;
        return c;
    }

    private float StripWidth(float p) => MathHelper.Lerp(14f, 2f, p) * Projectile.scale;

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Texture2D orbTex = PlayerHologram.glowBallTexture.Value;
        Rectangle unit = new(0, 0, 1, 1);

        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Vector2 forward = Projectile.rotation.ToRotationVector2();
        Color greenCol = new(65, 255, 115, 0);
        Color coreCol = new(230, 255, 235, 0);

        if (TryGetOwner(out NPC owner))
        {
            Vector2 start = owner.Center - Main.screenPosition;
            Vector2 tail = drawPos - forward * 12f;
            Vector2 diff = tail - start;
            float len = diff.Length();

            if (len > 2f)
            {
                float stringRot = diff.ToRotation();
                bool recalling = ArrowState >= 2f;
                float flash = recalling ? 0.65f + 0.35f * MathF.Sin(Main.GlobalTimeWrappedHourly * 34f) : 0.55f;
                float outerThick = recalling ? 4.5f : 3f;
                float innerThick = recalling ? 1.8f : 1.1f;

                Main.EntitySpriteDraw(pixel, start, unit, greenCol * (0.42f * flash), stringRot, new Vector2(0f, 0.5f), new Vector2(len, outerThick), SpriteEffects.None, 0);
                Main.EntitySpriteDraw(pixel, start, unit, coreCol * (0.75f * flash), stringRot, new Vector2(0f, 0.5f), new Vector2(len, innerThick), SpriteEffects.None, 0);
            }
        }

        if (ArrowState is 0f or 3f && Projectile.velocity.LengthSquared() > 4f)
        {
            Shader.Apply(null);
            TrailStrip.PrepareStrip(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, Projectile.Size * 0.5f - Main.screenPosition, Projectile.oldPos.Length, true);
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        }

        float pulse = ArrowState == 2f ? 0.7f + 0.35f * MathF.Sin(stateTimer * 0.8f) : 1f;
        Vector2 orbOrigin = orbTex.Size() * 0.5f;
        Vector2 tearOrigin = tearTex.Size() * 0.5f;

        Main.EntitySpriteDraw(orbTex, drawPos, null, greenCol * (0.55f * pulse), Projectile.rotation, orbOrigin, new Vector2(0.42f, 0.16f) * pulse, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, drawPos - forward * 16f, unit, greenCol * 0.9f, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(28f, 4.5f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, drawPos - forward * 16f, unit, coreCol, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(26f, 2f), SpriteEffects.None, 0);

        Main.EntitySpriteDraw(tearTex, drawPos + forward * 10f, null, greenCol * pulse, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.32f, 0.65f) * pulse, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos + forward * 10f, null, coreCol * pulse, Projectile.rotation + MathHelper.PiOver2, tearOrigin, new Vector2(0.16f, 0.42f) * pulse, SpriteEffects.None, 0);
        return false;
    }
}