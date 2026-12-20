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

public class MawFeatherMaster : ModProjectile
{
    public override string Texture => "HendecamMod/Content/Projectiles/Enemies/FreeestBoss/FreeFeather";

    public ref float ToothIndex => ref Projectile.ai[0];
    public ref float JawSide => ref Projectile.ai[1];
    public ref float LeaderOrTarget => ref Projectile.ai[2];

    public VertexStrip TrailStrip;

    public Vector2 JawCenter;
    public bool CenterLocked;
    public float MasterTimer;

    private Vector2 trackedVel;
    private uint lastUpdateTick;
    private int cachedLeaderWhoAmI;
    private bool canDamage;
    private bool drawTrail;
    private bool spawnedTelegraph;
    private bool playedChompStart;
    private bool playedChompEnd;
    private float telegraphGlow;
    private float biteFlash;

    private bool IsMiddleTooth => (int)ToothIndex >= 4 && (int)ToothIndex <= 6;
    private bool IsLeader => (int)ToothIndex == 5 && JawSide < 0f;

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
        Projectile.timeLeft = 240;
        Projectile.alpha = 255;

        TrailStrip = new VertexStrip();
        lastUpdateTick = uint.MaxValue;
        cachedLeaderWhoAmI = -1;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(MasterTimer);
        writer.Write(CenterLocked);
        writer.WriteVector2(JawCenter);
        writer.WriteVector2(trackedVel);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        MasterTimer = reader.ReadSingle();
        CenterLocked = reader.ReadBoolean();
        JawCenter = reader.ReadVector2();
        trackedVel = reader.ReadVector2();
    }

    public override bool? CanDamage() => canDamage;

    private bool TryGetLeader(out MawFeatherMaster leader)
    {
        if (IsLeader)
        {
            leader = this;
            return true;
        }

        int expectedId = (int)LeaderOrTarget;

        if (cachedLeaderWhoAmI >= 0 && cachedLeaderWhoAmI < Main.maxProjectiles)
        {
            Projectile cached = Main.projectile[cachedLeaderWhoAmI];
            if (cached.active && cached.type == Type && cached.identity == expectedId && cached.ModProjectile is MawFeatherMaster m && m.IsLeader)
            {
                leader = m;
                return true;
            }
        }

        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile proj = Main.projectile[i];
            if (proj.active && proj.type == Type && proj.identity == expectedId && proj.ModProjectile is MawFeatherMaster m && m.IsLeader)
            {
                cachedLeaderWhoAmI = i;
                leader = m;
                return true;
            }
        }

        leader = null;
        return false;
    }

    private void UpdateLeaderState()
    {
        if (lastUpdateTick == Main.GameUpdateCount)
            return;

        lastUpdateTick = Main.GameUpdateCount;
        MasterTimer++;

        int targetIdx = (int)LeaderOrTarget;
        bool hasTarget = targetIdx >= 0 && targetIdx < Main.maxPlayers && Main.player[targetIdx].active;

        if (MasterTimer < 55f)
        {
            JawCenter = Projectile.Center;
            if (hasTarget)
                trackedVel = Main.player[targetIdx].velocity;
            return;
        }

        if (CenterLocked || !hasTarget)
            return;

        Player target = Main.player[targetIdx];
        Vector2 rawVel = target.velocity;
        float velLerp = target.immune ? 0.03f : 0.14f;
        if (Vector2.DistanceSquared(rawVel, trackedVel) > 100f)
            velLerp *= 0.35f;

        trackedVel = Vector2.Lerp(trackedVel, rawVel, velLerp);

        float dist = Vector2.Distance(JawCenter, target.Center);
        float distT = MathHelper.Clamp(dist / 480f, 0f, 1f);
        float leadX = MathHelper.Clamp(trackedVel.X * MathHelper.Lerp(10f, 32f, distT), -360f, 360f);
        float leadY = MathHelper.Clamp(trackedVel.Y * MathHelper.Lerp(5f, 16f, distT), -150f, 150f);
        Vector2 predictedPos = target.Center + new Vector2(leadX, leadY);

        float trackT = Utils.GetLerpValue(55f, 85f, MasterTimer, true);
        Vector2 step = (predictedPos - JawCenter) * MathHelper.Lerp(0.16f, 0.32f, trackT);
        if (step.LengthSquared() > 44f * 44f)
            step = Vector2.Normalize(step) * 44f;

        JawCenter += step;

        if (MasterTimer >= 85f)
        {
            CenterLocked = true;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.netUpdate = true;
        }
        else if (Main.netMode != NetmodeID.MultiplayerClient && (int)MasterTimer % 6 == 0)
        {
            Projectile.netUpdate = true;
        }
    }

    public override void AI()
    {
        float fallEnd = 30f;
        float moveStart = 55f;
        float lockTime = 85f;
        float telegraphStart = IsMiddleTooth ? 120f : 85f;
        float chompStart = IsMiddleTooth ? 155f : 110f;
        float chompEnd = chompStart + 10f;

        if (TryGetLeader(out MawFeatherMaster leader))
        {
            leader.UpdateLeaderState();
            MasterTimer = leader.MasterTimer;
            JawCenter = leader.JawCenter;
            CenterLocked = leader.CenterLocked;
        }
        else
        {
            MasterTimer++;
        }

        float currentTimer = MasterTimer;

        canDamage = currentTimer >= chompStart && currentTimer <= chompEnd;
        telegraphGlow = currentTimer >= telegraphStart && currentTimer < chompStart
            ? Utils.GetLerpValue(telegraphStart, chompStart, currentTimer, true)
            : 0f;
        drawTrail = currentTimer >= chompStart;

        float openDist = 240f;
        float pullback = 24f;
        float collideDist = 14f;

        float side = JawSide < 0f ? -1f : 1f;
        float biteAngle = side < 0f ? MathHelper.PiOver2 : -MathHelper.PiOver2;
        float slot = ToothIndex - 5f;
        float arch = -(slot * slot) * 1.1f;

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
                biteFlash = Math.Max(0f, biteFlash - 0.1f);

            if (Projectile.alpha >= 255)
                Projectile.Kill();

            return;
        }

        if (currentTimer < fallEnd)
        {
            Projectile.velocity.X *= 0.96f;
            Projectile.velocity.Y = Math.Min(Projectile.velocity.Y + 0.3f, 7f);

            if (Projectile.velocity.LengthSquared() > 0.1f)
                Projectile.rotation = Utils.AngleLerp(Projectile.rotation, Projectile.velocity.ToRotation(), 0.2f);

            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (currentTimer < moveStart)
        {
            Projectile.velocity *= 0.9f;
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, biteAngle, 0.08f);
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        Vector2 anchor = JawCenter;

        if (currentTimer < lockTime)
        {
            float t = Utils.GetLerpValue(moveStart, lockTime, currentTimer, true);
            Vector2 goalPos = anchor + new Vector2(slot * 28f, side * (openDist + arch));

            Projectile.velocity *= 0.85f;
            Projectile.Center = Vector2.Lerp(Projectile.Center, goalPos, MathHelper.Lerp(0.12f, 0.45f, t));
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, biteAngle, MathHelper.Lerp(0.12f, 0.35f, t));
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (!spawnedTelegraph && currentTimer >= telegraphStart)
        {
            spawnedTelegraph = true;
            if (Main.netMode != NetmodeID.MultiplayerClient && side < 0f)
            {
                Vector2 rayStart = anchor + new Vector2(slot * 28f, -(openDist + pullback + arch));
                Projectile.NewProjectile(
                    Projectile.GetSource_FromAI(),
                    rayStart,
                    Vector2.UnitY,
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

        if (currentTimer < telegraphStart)
        {
            Vector2 holdPos = anchor + new Vector2(slot * 28f, side * (openDist + arch));
            Projectile.velocity = Vector2.Zero;
            Projectile.Center = Vector2.Lerp(Projectile.Center, holdPos, 0.35f);
            Projectile.rotation = biteAngle;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (currentTimer < chompStart)
        {
            float t = Utils.GetLerpValue(telegraphStart, chompStart, currentTimer, true);
            float pull = MathHelper.SmoothStep(0f, pullback, t);
            Vector2 goalPos = anchor + new Vector2(slot * 28f, side * (openDist + pull + arch));

            Projectile.velocity = Vector2.Zero;
            Projectile.Center = Vector2.Lerp(Projectile.Center, goalPos, 0.35f);
            Projectile.rotation = biteAngle;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            return;
        }

        if (!playedChompStart && currentTimer >= chompStart)
        {
            playedChompStart = true;
            Array.Fill(Projectile.oldPos, Vector2.Zero);
            Array.Fill(Projectile.oldRot, biteAngle);
            biteFlash = 1f;

            if (!Main.dedServ && side < 0f)
            {
                if (!IsMiddleTooth && (int)ToothIndex == 0)
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.2f, Volume = 0.85f }, anchor);
                else if (IsMiddleTooth && (int)ToothIndex == 5)
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.05f, Volume = 0.9f }, anchor);
            }
        }

        float snapT = Utils.GetLerpValue(chompStart, chompEnd, currentTimer, true);
        float snap = MathF.Pow(snapT, 2.2f);
        float dist = MathHelper.Lerp(openDist + pullback, collideDist, snap);
        Vector2 chompGoal = anchor + new Vector2(slot * 28f, side * (dist + arch * (1f - snap)));

        Projectile.velocity = chompGoal - Projectile.Center;
        Projectile.rotation = biteAngle;

        if (!playedChompEnd && currentTimer >= chompEnd)
        {
            playedChompEnd = true;
            biteFlash = 1f;

            if (!Main.dedServ)
            {
                if (side < 0f && ((!IsMiddleTooth && (int)ToothIndex == 0) || (IsMiddleTooth && (int)ToothIndex == 5)))
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = IsMiddleTooth ? 0.35f : 0.2f, Volume = 0.85f }, anchor);

                for (int i = 0; i < 4; i++)
                {
                    Dust dust = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.CursedTorch, 0f, 0f, 60, default, 1.4f);
                    dust.noGravity = true;
                    dust.velocity = new Vector2(Main.rand.NextFloat(-4f, 4f), -side * Main.rand.NextFloat(1f, 3.5f));
                }
            }
        }
        else if (biteFlash > 0f)
        {
            biteFlash = Math.Max(0f, biteFlash - 0.08f);
        }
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
                progress =>
                {
                    float fade = 1f - progress;
                    Color color = Color.Lerp(new Color(95, 255, 110), new Color(25, 185, 45), progress) * (fade * fade * opacity);
                    color.A = 0;
                    return color;
                },
                progress =>
                {
                    float lead = Utils.GetLerpValue(0f, 0.15f, progress, true);
                    float tip = 1f - (1f - lead) * (1f - lead);
                    return MathHelper.Lerp(0f, 14f, tip) * (1f - progress);
                },
                Projectile.Size * 0.5f - Main.screenPosition,
                true
            );
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        }

        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Vector2 texOrigin = tex.Size() * 0.5f;
        float spriteRot = Projectile.rotation + MathHelper.PiOver4;

        Color auraColor = new Color(55, 255, 70, 0) * ((0.35f + 0.55f * Math.Max(telegraphGlow, biteFlash)) * opacity);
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