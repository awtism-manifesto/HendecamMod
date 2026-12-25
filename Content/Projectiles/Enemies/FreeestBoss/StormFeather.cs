using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class StormFeather : ModProjectile
{
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public override string Texture => "HendecamMod/Content/Projectiles/Enemies/FreeestBoss/FreeFeather";

    public enum ActionState
    {
        Fall,
        SuckIn,
        SpiralUp,
        Hold,
        Orbit,
        FadeOut
    }

    public ActionState AIState;

    public ref float NadoIndex => ref Projectile.ai[0];
    public ref float OrbitAngle => ref Projectile.ai[1];
    public ref float RowOffset => ref Projectile.ai[2];
    public ref float aiTimer => ref Projectile.localAI[0];

    private bool inFront;
    private bool fromBackground;
    private float radiusOffset;
    private float slope;
    private float currentY;
    private float startY;
    private float depth;
    private float spawnGlow;
    private float flutterSeed;
    private float suckDelay;
    private float entryHeight;
    private float spiralSpeed;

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
        Projectile.timeLeft = 600;
        Projectile.alpha = 255;

        AIState = ActionState.Fall;
        depth = 1f;
        suckDelay = 16f;
        entryHeight = -60f;
        spiralSpeed = 0.055f;
    }

    public void SetupOrbit(float radiusJitter, float initialSlope, bool backgroundSpawn = false)
    {
        radiusOffset = radiusJitter;
        slope = initialSlope;
        fromBackground = backgroundSpawn;
        currentY = RowOffset;
        flutterSeed = Main.rand.NextFloat(MathHelper.TwoPi);
        suckDelay = Main.rand.NextFloat(10f, 24f);
        entryHeight = Main.rand.NextFloat(-140f, -45f);
        spiralSpeed = Main.rand.NextFloat(0.046f, 0.064f);

        if (fromBackground)
        {
            depth = -1f;
            Projectile.hide = true;
        }

        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((byte)AIState);
        writer.Write(fromBackground);
        writer.Write(aiTimer);
        writer.Write(radiusOffset);
        writer.Write(slope);
        writer.Write(currentY);
        writer.Write(startY);
        writer.Write(spawnGlow);
        writer.Write(flutterSeed);
        writer.Write(suckDelay);
        writer.Write(entryHeight);
        writer.Write(spiralSpeed);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        AIState = (ActionState)reader.ReadByte();
        fromBackground = reader.ReadBoolean();
        aiTimer = reader.ReadSingle();
        radiusOffset = reader.ReadSingle();
        slope = reader.ReadSingle();
        currentY = reader.ReadSingle();
        startY = reader.ReadSingle();
        spawnGlow = reader.ReadSingle();
        flutterSeed = reader.ReadSingle();
        suckDelay = reader.ReadSingle();
        entryHeight = reader.ReadSingle();
        spiralSpeed = reader.ReadSingle();
    }

    private float GetOrbitRadius(float yOffset)
    {
        float height = MathF.Max(0f, -yOffset);
        float funnel = 1f + MathF.Max(0f, (height - 900f) / 3100f) * 0.22f;
        return 400f * funnel + radiusOffset;
    }

    private bool IsNadoFlipping()
    {
        int idx = (int)NadoIndex;
        if (idx < 0 || idx >= Main.maxProjectiles)
            return true;

        Projectile proj = Main.projectile[idx];
        if (!proj.active || proj.ModProjectile is not Blendnado nado)
            return true;

        float targetDir = nado.TargetDir < 0f ? -1f : 1f;
        return Math.Abs(nado.SpinSpeed - targetDir) > 0.15f;
    }

    public override bool? CanDamage()
    {
        return AIState == ActionState.Orbit && !IsNadoFlipping() && depth > 0.25f && Projectile.alpha < 80;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        if (depth < 0f)
            behindNPCs.Add(index);
    }

    public override void AI()
    {
        if (AIState == ActionState.FadeOut)
        {
            FadeOut();
            return;
        }

        Projectile.timeLeft = 60;
        Projectile.alpha = Math.Max(0, Projectile.alpha - 30);

        if (!NPC.AnyNPCs(ModContent.NPCType<FreeestBird>()))
        {
            StartFadeOut();
            return;
        }

        if (AIState == ActionState.Fall)
        {
            Fall();
            return;
        }

        int nadoIdx = (int)NadoIndex;
        if (nadoIdx < 0 || nadoIdx >= Main.maxProjectiles || !Main.projectile[nadoIdx].active || Main.projectile[nadoIdx].ModProjectile is not Blendnado nado || nado.FadeOut > 0f)
        {
            StartFadeOut();
            return;
        }

        Projectile nadoProj = Main.projectile[nadoIdx];

        switch (AIState)
        {
            case ActionState.SuckIn: SuckIn(nadoProj, nado); break;
            case ActionState.SpiralUp: SpiralUp(nadoProj, nado); break;
            case ActionState.Hold: Hold(nadoProj, nado); break;
            case ActionState.Orbit: Orbit(nadoProj, nado); break;
        }
    }

    #region States
    private void Fall()
    {
        depth = fromBackground ? -1f : 1f;
        Projectile.hide = fromBackground;
        aiTimer++;

        if (NadoIndex >= 0f && aiTimer >= suckDelay)
        {
            AIState = ActionState.SuckIn;
            aiTimer = 0f;
            return;
        }

        float sway = MathF.Sin(aiTimer * 0.16f + flutterSeed) * 0.25f;
        Projectile.velocity.X = Projectile.velocity.X * 0.96f + sway;
        Projectile.velocity.Y = MathHelper.Lerp(Projectile.velocity.Y, 2.2f + MathF.Cos(aiTimer * 0.12f + flutterSeed) * 0.6f, 0.04f);

        if (Projectile.velocity.LengthSquared() > 0.1f)
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, Projectile.velocity.ToRotation(), 0.18f);
    }

    private void SuckIn(Projectile nadoProj, Blendnado nado)
    {
        aiTimer++;
        OrbitAngle = MathHelper.WrapAngle(OrbitAngle + 0.02f * nado.SpinSpeed);

        float cos = MathF.Cos(OrbitAngle);
        float sin = MathF.Sin(OrbitAngle);
        Vector2 entryPos = nadoProj.Center + new Vector2(cos * 250f, entryHeight);
        Vector2 toEntry = entryPos - Projectile.Center;
        float dist = toEntry.Length();
        Vector2 swirl = new(-sin * nado.SpinSpeed * 5f, MathF.Sin(aiTimer * 0.18f + flutterSeed) * 1.4f);
        float speed = MathHelper.Clamp(dist * 0.065f, 7f, 16f);
        Vector2 desiredVel = toEntry.SafeNormalize(Vector2.Zero) * speed + swirl;

        Projectile.velocity = Vector2.Lerp(Projectile.velocity, desiredVel, 0.1f);

        if (dist <= 65f || aiTimer >= 48f)
        {
            AIState = ActionState.SpiralUp;
            aiTimer = 0f;
            startY = Math.Min(-35f, Projectile.Center.Y - nadoProj.Center.Y);
            currentY = startY;
            Projectile.velocity *= 0.4f;
            return;
        }

        if (Projectile.velocity.LengthSquared() > 0.25f)
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, Projectile.velocity.ToRotation(), 0.16f);

        depth = fromBackground ? -1f : 1f;
        Projectile.hide = fromBackground;
    }

    private void SpiralUp(Projectile nadoProj, Blendnado nado)
    {
        aiTimer++;
        float spiralTime = 45f + MathHelper.Clamp(-RowOffset / 3840f, 0f, 1f) * 45f;
        float t = MathHelper.Clamp(aiTimer / spiralTime, 0f, 1f);

        Vector2 prevPos = Projectile.Center;
        OrbitAngle = MathHelper.WrapAngle(OrbitAngle + spiralSpeed * nado.SpinSpeed);

        float ease = MathHelper.SmoothStep(0f, 1f, t);
        currentY = MathHelper.Lerp(startY, RowOffset, ease) + MathF.Sin(aiTimer * 0.15f + flutterSeed) * (12f * (1f - t));
        float radius = GetOrbitRadius(currentY);
        float spiralRadius = MathHelper.Lerp(250f, radius, Math.Min(1f, -currentY / 420f)) + MathF.Cos(aiTimer * 0.12f + flutterSeed) * (18f * (1f - t));
        float sin = MathF.Sin(OrbitAngle);

        Vector2 targetPos = nadoProj.Center + new Vector2(MathF.Cos(OrbitAngle) * spiralRadius, currentY);
        Projectile.Center = Vector2.Lerp(Projectile.Center, targetPos, MathHelper.Lerp(0.14f, 0.32f, t));
        Projectile.velocity = Vector2.Zero;

        Vector2 move = Projectile.Center - prevPos;
        if (move.LengthSquared() > 0.04f)
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, move.ToRotation(), 0.22f);

        depth = fromBackground ? Math.Min(-0.15f, sin) : sin;
        Projectile.hide = depth < 0f;

        if (t >= 1f)
        {
            if (fromBackground)
            {
                if (sin < -0.1f)
                {
                    fromBackground = false;
                    inFront = false;
                    AIState = ActionState.Orbit;
                    aiTimer = 0f;
                }
            }
            else
            {
                AIState = ActionState.Hold;
                aiTimer = 0f;
                spawnGlow = 0f;
                inFront = sin >= 0f;
            }
        }
    }

    private void Hold(Projectile nadoProj, Blendnado nado)
    {
        float radius = GetOrbitRadius(currentY);
        float cos = MathF.Cos(OrbitAngle);
        float sin = MathF.Sin(OrbitAngle);

        inFront = sin >= 0f;
        depth = sin;
        Projectile.hide = !inFront;

        float hoverY = MathF.Sin(Main.GlobalTimeWrappedHourly * 6f + flutterSeed) * 6f;
        Vector2 holdPos = nadoProj.Center + new Vector2(cos * radius, currentY + hoverY);
        Projectile.Center = Vector2.Lerp(Projectile.Center, holdPos, 0.2f);
        Projectile.velocity = Vector2.Zero;

        float dirX = -sin * nado.SpinSpeed;
        float aimRot = MathF.Atan2(inFront ? dirX * slope : 0f, dirX == 0f ? 1f : dirX);
        Projectile.rotation = Utils.AngleLerp(Projectile.rotation, aimRot, 0.16f);

        if (nado.Rise < 1f)
            return;

        aiTimer++;
        if (aiTimer == 10f)
            spawnGlow = 1f;

        if (spawnGlow > 0f)
            spawnGlow = Math.Max(0f, spawnGlow - 0.05f);

        if (aiTimer >= 32f)
        {
            spawnGlow = 0f;
            AIState = ActionState.Orbit;
            aiTimer = 0f;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.netUpdate = true;
        }
    }

    private void Orbit(Projectile nadoProj, Blendnado nado)
    {
        float radius = GetOrbitRadius(currentY);
        float prevX = MathF.Cos(OrbitAngle) * radius;
        float prevY = currentY;

        OrbitAngle = MathHelper.WrapAngle(OrbitAngle + 0.02f * nado.SpinSpeed);

        float cos = MathF.Cos(OrbitAngle);
        float sin = MathF.Sin(OrbitAngle);
        bool nowFront = sin >= 0f;

        if (nowFront && !inFront && Main.netMode != NetmodeID.MultiplayerClient)
        {
            slope = Main.rand.NextFloat(-0.25f, 0.25f);
            Projectile.netUpdate = true;
        }
        inFront = nowFront;

        float nextX = cos * radius;
        float dx = nextX - prevX;

        if (nowFront)
            currentY = MathHelper.Clamp(currentY + dx * slope, -3880f, -30f);
        else
            currentY = MathHelper.Lerp(currentY, RowOffset, 0.06f);

        float dy = currentY - prevY;
        Projectile.Center = Vector2.Lerp(Projectile.Center, nadoProj.Center + new Vector2(nextX, currentY), 0.45f);
        Projectile.velocity = Vector2.Zero;

        if (dx * dx + dy * dy > 0.01f)
            Projectile.rotation = Utils.AngleLerp(Projectile.rotation, MathF.Atan2(dy, dx), 0.25f);

        depth = sin;
        Projectile.hide = !nowFront;
    }

    private void FadeOut()
    {
        Projectile.hide = false;
        Projectile.velocity *= 0.94f;
        Projectile.alpha += 9;
        if (Projectile.alpha >= 255)
            Projectile.Kill();
    }

    private void StartFadeOut()
    {
        AIState = ActionState.FadeOut;
        spawnGlow = 0f;
        if (Projectile.velocity.LengthSquared() < 4f)
            Projectile.velocity = Projectile.rotation.ToRotationVector2() * 10f;
    }
    #endregion

    public override bool PreDraw(ref Color lightColor)
    {
        float depthT = (depth + 1f) * 0.5f;
        float scale = Projectile.scale * MathHelper.Lerp(0.75f, 1.05f, depthT);
        float opacity = Projectile.Opacity * MathHelper.Lerp(0.55f, 1f, depthT);
        float darkT = depth < 0.2f ? MathHelper.Clamp((0.2f - depth) / 0.45f, 0f, 1f) : 0f;
        bool active = AIState == ActionState.Orbit && !IsNadoFlipping();
        float glowAlpha = (1f - darkT * 0.95f) * (active ? 1f : 0.35f) * opacity;

        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Texture2D glowBall = glowBallTexture.Value;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Vector2 tipPos = drawPos - Projectile.rotation.ToRotationVector2() * (tex.Size().Length() * 0.45f * scale);
        float spriteRot = Projectile.rotation + MathHelper.PiOver4 + MathHelper.Pi;
        float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.whoAmI);
        float tipScale = MathHelper.Lerp(0.2f, 0.35f, pulse) * scale;

        if (glowAlpha > 0.05f)
        {
            Main.EntitySpriteDraw(glowBall, tipPos, null, new Color(255, 195, 25, 0) * (MathHelper.Lerp(0.55f, 0.95f, pulse) * glowAlpha), 0f, glowBall.Size() * 0.5f, tipScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(tex, drawPos, null, new Color(255, 215, 45, 0) * (0.4f * glowAlpha), spriteRot, tex.Size() * 0.5f, scale * 1.15f, SpriteEffects.None, 0);
        }

        Color featherCol = Color.Lerp(Color.Lerp(lightColor, Color.White, 0.45f), new Color(35, 40, 38), darkT * 0.85f) * opacity;
        Main.EntitySpriteDraw(tex, drawPos, null, featherCol, spriteRot, tex.Size() * 0.5f, scale, SpriteEffects.None, 0);

        if (glowAlpha > 0.05f)
            Main.EntitySpriteDraw(glowBall, tipPos, null, new Color(255, 250, 200, 0) * (MathHelper.Lerp(0.4f, 0.85f, pulse) * glowAlpha), 0f, glowBall.Size() * 0.5f, tipScale * 0.5f, SpriteEffects.None, 0);

        if (spawnGlow > 0f)
        {
            float burstScale = 1.6f * scale * MathF.Cos(MathHelper.PiOver2 * spawnGlow);
            float burstAlpha = opacity * (1f - darkT * 0.85f) * MathF.Sqrt(spawnGlow);
            Main.EntitySpriteDraw(glowBall, tipPos, null, new Color(255, 215, 45, 0) * burstAlpha, 0f, glowBall.Size() * 0.5f, burstScale, SpriteEffects.None, 0);
            Main.EntitySpriteDraw(glowBall, tipPos, null, new Color(255, 255, 220, 0) * burstAlpha, 0f, glowBall.Size() * 0.5f, burstScale * 0.55f, SpriteEffects.None, 0);
        }

        return false;
    }
}