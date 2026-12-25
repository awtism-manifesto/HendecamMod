using HendecamMod.Common.Systems.Assets;
using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class ScreenshotFrame : ModProjectile
{
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public static float BoxWidth = 1440f;
    public static float BoxHeight = 820f;

    public override string Texture => HendecamTextures.BlankTexturePath;

    public int BossIndex => (int)Projectile.ai[0];
    public int TargetIndex => (int)Projectile.ai[1];
    public ref float FrameState => ref Projectile.ai[2];

    private float prevState;
    private float frameAlpha;
    private float coneAlpha;
    private float scanAlpha;
    private float snapFlash;
    private float aimProgress;
    private float fadeOutTimer;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.aiStyle = -1;
        Projectile.hostile = false;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 600;
        Projectile.hide = true;
        Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        behindProjectiles.Add(index);
    }

    public override void AI()
    {
        Projectile.timeLeft = Math.Max(Projectile.timeLeft, 600);
        Projectile.velocity = Vector2.Zero;

        bool bossValid = false;
        bool fedScanning = false;

        if (BossIndex >= 0 && BossIndex < Main.maxNPCs && Main.npc[BossIndex].active)
        {
            NPC owner = Main.npc[BossIndex];
            if (owner.type == ModContent.NPCType<FreeestBird>() && owner.ai[0] == (float)FreeestBird.ActionState.Screenshot)
            {
                bossValid = true;
            }
            else if (owner.type == ModContent.NPCType<FedBird>() && owner.ai[0] == (float)FedBird.ActionState.Hologram)
            {
                bossValid = true;
                fedScanning = owner.ai[3] == 1f && owner.ai[2] < 160f;
            }
        }

        if (!bossValid && FrameState < 2f)
        {
            FrameState = 2f;
            if (Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.netUpdate = true;
        }

        if (prevState == 0f && FrameState == 1f)
        {
            snapFlash = 1f;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Camera with { Pitch = -0.15f, Volume = 1f }, Projectile.Center);
        }

        prevState = FrameState;

        if (FrameState == 0f)
        {
            if (TargetIndex >= 0 && TargetIndex < Main.maxPlayers && Main.player[TargetIndex].active)
                Projectile.Center = Vector2.Lerp(Projectile.Center, Main.player[TargetIndex].Center, 0.06f);

            frameAlpha = MathHelper.Min(1f, frameAlpha + 0.07f);
            coneAlpha = MathHelper.Min(1f, coneAlpha + 0.06f);
            scanAlpha = MathHelper.Max(0f, scanAlpha - 0.1f);
            aimProgress = MathHelper.Min(1f, aimProgress + 1f / 115f);
        }
        else if (FrameState == 1f)
        {
            frameAlpha = 1f;
            coneAlpha = MathHelper.Lerp(coneAlpha, 0.45f, 0.08f);
            scanAlpha = MathHelper.Lerp(scanAlpha, fedScanning ? 1f : 0f, 0.12f);
            snapFlash = MathHelper.Max(0f, snapFlash - 0.065f);
        }
        else
        {
            float fadeOutEndTimer = 15f;
            fadeOutTimer++;
            float t = 1f - Utils.GetLerpValue(0f, fadeOutEndTimer, fadeOutTimer, true);
            frameAlpha = t;
            coneAlpha = MathHelper.Min(coneAlpha, t);
            scanAlpha = MathHelper.Min(scanAlpha, t);
            snapFlash = MathHelper.Max(0f, snapFlash - 0.1f);

            if (fadeOutTimer >= fadeOutEndTimer)
                Projectile.Kill();
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (frameAlpha <= 0.01f && coneAlpha <= 0.01f && snapFlash <= 0.01f)
            return false;

        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Texture2D glowBall = glowBallTexture.Value;
        Rectangle unit = new(0, 0, 1, 1);

        float focusScale = FrameState == 0f ? MathHelper.Lerp(1.12f, 1f, MathHelper.SmoothStep(0f, 1f, aimProgress)) : 1f;
        float w = BoxWidth * focusScale;
        float h = BoxHeight * focusScale;
        Vector2 center = Projectile.Center - Main.screenPosition;
        Vector2 topLeft = center - new Vector2(w * 0.5f, h * 0.5f);

        if (frameAlpha > 0.01f)
        {
            float veilAlpha = FrameState == 1f ? 0.24f : 0.10f;
            Main.EntitySpriteDraw(pixel, topLeft, unit, new Color(6, 22, 12) * (veilAlpha * frameAlpha), 0f, Vector2.Zero, new Vector2(w, h), SpriteEffects.None, 0);

            if (FrameState == 1f)
                DrawOuterMask(pixel, unit, topLeft, w, h, Color.Black * (0.5f * frameAlpha));
        }

        if (coneAlpha > 0.01f && BossIndex >= 0 && BossIndex < Main.maxNPCs && Main.npc[BossIndex].active)
        {
            NPC owner = Main.npc[BossIndex];
            if (owner.ModNPC is FreeestBird bird)
                DrawProjection(pixel, glowBall, bird.GetEyeWorldPosition() - Main.screenPosition, center, w, h);
            else if (owner.ModNPC is FedBird fed)
                DrawProjection(pixel, glowBall, fed.GetEyeWorldPosition() - Main.screenPosition, center, w, h);
        }

        if (scanAlpha > 0.01f && BossIndex >= 0 && BossIndex < Main.maxNPCs && Main.npc[BossIndex].active)
            DrawBoxScanner(pixel, glowBall, unit, topLeft, w, h, Main.npc[BossIndex].ai[2], scanAlpha);

        if (frameAlpha > 0.01f)
            DrawViewfinder(pixel, glowBall, center, w, h);

        if (snapFlash > 0.01f)
        {
            Color flashColor = new Color(225, 255, 220, 0) * (snapFlash * snapFlash * 0.5f);
            Main.EntitySpriteDraw(pixel, topLeft, unit, flashColor, 0f, Vector2.Zero, new Vector2(w, h), SpriteEffects.None, 0);
        }

        return false;
    }

    private static void DrawBoxScanner(Texture2D pixel, Texture2D glowBall, Rectangle unit, Vector2 topLeft, float width, float height, float scanTimer, float alpha)
    {
        float cycleTicks = 56f;
        float sweepPhase = (scanTimer % cycleTicks) / cycleTicks;
        float edgeFade = Utils.GetLerpValue(0f, 0.08f, sweepPhase, true) * Utils.GetLerpValue(1f, 0.88f, sweepPhase, true);
        float barAlpha = alpha * edgeFade;
        float barY = topLeft.Y + sweepPhase * height;

        Color greenTint = new(55, 255, 85, 0);
        Color whiteCore = new(230, 255, 230, 0);
        Vector2 glowOrigin = glowBall.Size() * 0.5f;

        float trailHeight = MathF.Min(70f, barY - topLeft.Y);
        if (trailHeight > 1f)
            Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X, barY - trailHeight), unit, greenTint * (0.045f * barAlpha), 0f, Vector2.Zero, new Vector2(width, trailHeight), SpriteEffects.None, 0);

        foreach (Player p in Main.ActivePlayers)
        {
            if (p.dead)
                continue;

            Vector2 pScreen = p.Center - Main.screenPosition;
            if (pScreen.X < topLeft.X || pScreen.X > topLeft.X + width || pScreen.Y < topLeft.Y || pScreen.Y > topLeft.Y + height)
                continue;

            float proximity = 1f - Utils.GetLerpValue(0f, 95f, MathF.Abs(pScreen.Y - barY), true);
            if (proximity > 0.05f)
            {
                Main.EntitySpriteDraw(glowBall, pScreen, null, greenTint * (0.6f * proximity * barAlpha), 0f, glowOrigin, 0.5f * proximity, SpriteEffects.None, 0);
                Main.EntitySpriteDraw(glowBall, pScreen, null, whiteCore * (0.75f * proximity * barAlpha), 0f, glowOrigin, 0.2f * proximity, SpriteEffects.None, 0);
            }
        }

        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X, barY - 4.5f), unit, greenTint * (0.28f * barAlpha), 0f, Vector2.Zero, new Vector2(width, 9f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X, barY - 1.5f), unit, greenTint * (0.75f * barAlpha), 0f, Vector2.Zero, new Vector2(width, 3f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X, barY - 0.5f), unit, whiteCore * (0.95f * barAlpha), 0f, Vector2.Zero, new Vector2(width, 1.2f), SpriteEffects.None, 0);
    }
    private void DrawProjection(Texture2D pixel, Texture2D glowBall, Vector2 eyePos, Vector2 boxCenter, float width, float height)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;

        Color wallGlow = new Color(65, 255, 90, 0) * (0.085f * coneAlpha);
        Color innerGlow = new Color(185, 255, 195, 0) * (0.055f * coneAlpha);

        for (int i = 0; i <= 7; i++)
        {
            float x = MathHelper.Lerp(-halfW, halfW, i / 7f);
            DrawSoftBeam(glowBall, eyePos, boxCenter + new Vector2(x, -halfH), 250f, wallGlow);
            DrawSoftBeam(glowBall, eyePos, boxCenter + new Vector2(x, halfH), 270f, wallGlow);
        }

        for (int i = 1; i <= 4; i++)
        {
            float y = MathHelper.Lerp(-halfH, halfH, i / 5f);
            DrawSoftBeam(glowBall, eyePos, boxCenter + new Vector2(-halfW, y), 240f, wallGlow);
            DrawSoftBeam(glowBall, eyePos, boxCenter + new Vector2(halfW, y), 240f, wallGlow);
        }

        DrawSoftBeam(glowBall, eyePos, boxCenter, width * 0.45f, innerGlow);

        int ringCount = 7;
        float speed = FrameState == 0f ? MathHelper.Lerp(0.55f, 1.15f, aimProgress) : 0.45f;
        float farZ = 6f;

        for (int i = 0; i < ringCount; i++)
        {
            float u = (i / (float)ringCount + Main.GlobalTimeWrappedHourly * speed) % 1f;
            float z = MathHelper.Lerp(farZ, 1f, u);
            float t = (1f / z - 1f / farZ) / (1f - 1f / farZ);

            Vector2 pos = Vector2.Lerp(eyePos, boxCenter, t);
            float fade = MathF.Sin(u * MathHelper.Pi) * coneAlpha;
            Color ringColor = Color.Lerp(new Color(235, 255, 235, 0), new Color(65, 255, 85, 0), t);

            DrawBox(pixel, pos, width * t, height * t, ringColor * (0.14f * fade), MathHelper.Lerp(3f, 14f, t));
            DrawBox(pixel, pos, width * t, height * t, ringColor * (0.50f * fade), MathHelper.Lerp(1.5f, 4f, t));
        }

        Color edgeOuter = new Color(55, 255, 80, 0) * (0.30f * coneAlpha);
        Color edgeMid = new Color(150, 255, 160, 0) * (0.55f * coneAlpha);
        Color edgeCore = new Color(240, 255, 240, 0) * (0.85f * coneAlpha);

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 corner = boxCenter + new Vector2(sx * halfW, sy * halfH);
                DrawLine(pixel, eyePos, corner, edgeOuter, 14f);
                DrawLine(pixel, eyePos, corner, edgeMid, 5f);
                DrawLine(pixel, eyePos, corner, edgeCore, 2f);

                Main.EntitySpriteDraw(glowBall, corner, null, new Color(80, 255, 95, 0) * (0.45f * coneAlpha), 0f, glowOrigin, 0.45f, SpriteEffects.None, 0);
                Main.EntitySpriteDraw(glowBall, corner, null, new Color(235, 255, 235, 0) * (0.55f * coneAlpha), 0f, glowOrigin, 0.18f, SpriteEffects.None, 0);
            }
        }

        Main.EntitySpriteDraw(glowBall, eyePos, null, new Color(75, 255, 90, 0) * (0.85f * coneAlpha), 0f, glowOrigin, 0.72f, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(glowBall, eyePos, null, new Color(245, 255, 245, 0) * coneAlpha, 0f, glowOrigin, 0.30f, SpriteEffects.None, 0);
    }

    private void DrawViewfinder(Texture2D pixel, Texture2D glowBall, Vector2 center, float width, float height)
    {
        bool locked = FrameState == 1f;
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        Color green = new(65, 255, 85, 0);
        Color white = new(225, 255, 220, 0);

        float borderThick = locked ? 4f : 2f;
        DrawBox(pixel, center, width, height, green * ((locked ? 0.35f : 0.22f) * frameAlpha), borderThick + 8f);
        DrawBox(pixel, center, width, height, Color.Lerp(green, white, snapFlash) * ((locked ? 0.95f : 0.65f) * frameAlpha), borderThick);

        float bracketLen = locked ? 72f : MathHelper.Lerp(96f, 64f, aimProgress);
        float bracketThick = locked ? 6f : 5f;
        Color bracketColor = Color.Lerp(new Color(140, 255, 130, 0), white, MathF.Max(snapFlash, locked ? 0.45f : 0f)) * frameAlpha;

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 corner = center + new Vector2(sx * halfW, sy * halfH);
                DrawLine(pixel, corner, corner + new Vector2(-sx * bracketLen, 0f), bracketColor, bracketThick);
                DrawLine(pixel, corner, corner + new Vector2(0f, -sy * bracketLen), bracketColor, bracketThick);
            }
        }

        float recPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * (locked ? 10f : 6f));
        Vector2 recPos = center + new Vector2(-halfW + 34f, -halfH + 30f);
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        Main.EntitySpriteDraw(glowBall, recPos, null, new Color(255, 35, 45, 0) * (MathHelper.Lerp(0.45f, 0.95f, recPulse) * frameAlpha), 0f, glowOrigin, 0.22f, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(glowBall, recPos, null, new Color(255, 210, 200, 0) * (MathHelper.Lerp(0.35f, 0.85f, recPulse) * frameAlpha), 0f, glowOrigin, 0.09f, SpriteEffects.None, 0);

        if (FrameState == 0f)
        {
            float r = MathHelper.Lerp(92f, 34f, aimProgress);
            Color retColor = new Color(155, 255, 145, 0) * (0.70f * frameAlpha);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 c = center + new Vector2(sx * r, sy * r);
                    DrawLine(pixel, c, c + new Vector2(-sx * 16f, 0f), retColor, 2f);
                    DrawLine(pixel, c, c + new Vector2(0f, -sy * 16f), retColor, 2f);
                }
            }

            DrawLine(pixel, center - new Vector2(10f, 0f), center + new Vector2(10f, 0f), retColor, 2f);
            DrawLine(pixel, center - new Vector2(0f, 10f), center + new Vector2(0f, 10f), retColor, 2f);
        }
    }

    private static void DrawSoftBeam(Texture2D glowBall, Vector2 start, Vector2 end, float width, Color color)
    {
        Vector2 diff = end - start;
        float len = diff.Length();
        if (len < 1f)
            return;

        Vector2 mid = Vector2.Lerp(start, end, 0.54f);
        Vector2 scale = new(len * 1.15f / glowBall.Width, width / glowBall.Height);
        Main.EntitySpriteDraw(glowBall, mid, null, color, diff.ToRotation(), glowBall.Size() * 0.5f, scale, SpriteEffects.None, 0);
    }

    private static void DrawOuterMask(Texture2D pixel, Rectangle unit, Vector2 topLeft, float width, float height, Color color)
    {
        float pad = 1600f;
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X - pad, topLeft.Y - pad), unit, color, 0f, Vector2.Zero, new Vector2(width + pad * 2f, pad), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X - pad, topLeft.Y + height), unit, color, 0f, Vector2.Zero, new Vector2(width + pad * 2f, pad), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X - pad, topLeft.Y), unit, color, 0f, Vector2.Zero, new Vector2(pad, height), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(topLeft.X + width, topLeft.Y), unit, color, 0f, Vector2.Zero, new Vector2(pad, height), SpriteEffects.None, 0);
    }

    private static void DrawBox(Texture2D pixel, Vector2 center, float width, float height, Color color, float thickness)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        Rectangle unit = new(0, 0, 1, 1);

        Main.EntitySpriteDraw(pixel, new Vector2(center.X - halfW, center.Y - halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(center.X - halfW, center.Y + halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(center.X - halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, new Vector2(center.X + halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0);
    }

    private static void DrawLine(Texture2D pixel, Vector2 start, Vector2 end, Color color, float thickness)
    {
        Vector2 diff = end - start;
        float len = diff.Length();
        if (len < 0.5f)
            return;

        Main.EntitySpriteDraw(pixel, start, new Rectangle(0, 0, 1, 1), color, diff.ToRotation(), new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0);
    }
}

public class ScreenshotCameraPlayer : ModPlayer
{
    private float lockBlend;
    private Vector2 lockedCenter;

    public override void PostUpdate()
    {
        Projectile frame = FindActiveFrame();
        if (frame != null && !Player.dead)
        {
            lockedCenter = frame.Center;
            lockBlend = MathHelper.Lerp(lockBlend, 1f, 0.25f);

            float halfW = ScreenshotFrame.BoxWidth * 0.5f;
            float halfH = ScreenshotFrame.BoxHeight * 0.5f;
            float minX = frame.Center.X - halfW;
            float maxX = frame.Center.X + halfW - Player.width;
            float minY = frame.Center.Y - halfH;
            float maxY = frame.Center.Y + halfH - Player.height;

            bool hitBorder = false;

            if (Player.position.X < minX)
            {
                Player.position.X = minX;
                if (Player.velocity.X < 0f)
                    Player.velocity.X = 0f;
                hitBorder = true;
            }
            else if (Player.position.X > maxX)
            {
                Player.position.X = maxX;
                if (Player.velocity.X > 0f)
                    Player.velocity.X = 0f;
                hitBorder = true;
            }

            if (Player.position.Y < minY)
            {
                Player.position.Y = minY;
                if (Player.velocity.Y < 0f)
                    Player.velocity.Y = 0f;
                Player.fallStart = (int)(Player.position.Y / 16f);
                hitBorder = true;
            }
            else if (Player.position.Y > maxY)
            {
                Player.position.Y = maxY;
                if (Player.velocity.Y > 0f)
                    Player.velocity.Y = 0f;
                Player.fallStart = (int)(Player.position.Y / 16f);
                hitBorder = true;
            }

            if (hitBorder && !Main.dedServ && Main.rand.NextBool(3))
            {
                Dust dust = Dust.NewDustDirect(Player.position, Player.width, Player.height, DustID.CursedTorch, 0f, 0f, 0, default, 1.1f);
                dust.noGravity = true;
                dust.velocity = Main.rand.NextVector2Circular(2.5f, 2.5f);
            }
        }
        else
        {
            lockBlend = MathHelper.Max(0f, lockBlend - 0.08f);
        }
    }

    public override void ModifyScreenPosition()
    {
        if (lockBlend <= 0.005f)
            return;

        Vector2 targetScreen = lockedCenter - new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
        targetScreen.X = MathHelper.Clamp(targetScreen.X, 0f, MathF.Max(0f, Main.maxTilesX * 16f - Main.screenWidth));
        targetScreen.Y = MathHelper.Clamp(targetScreen.Y, 0f, MathF.Max(0f, Main.maxTilesY * 16f - Main.screenHeight));
        Main.screenPosition = Vector2.Lerp(Main.screenPosition, targetScreen, lockBlend);
    }

    private Projectile FindActiveFrame()
    {
        int frameType = ModContent.ProjectileType<ScreenshotFrame>();
        float rangeSq = 4000f * 4000f;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == frameType && proj.ai[2] == 1f && Vector2.DistanceSquared(Player.Center, proj.Center) <= rangeSq)
                return proj;
        }

        return null;
    }
}