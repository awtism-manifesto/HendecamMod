using HendecamMod.Content.NPCs.Bosses;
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

    public override string Texture => "Terraria/Images/MagicPixel";

    public int BossIndex => (int)Projectile.ai[0];
    public int TargetIndex => (int)Projectile.ai[1];
    public ref float FrameState => ref Projectile.ai[2];

    private float prevState;
    private float frameAlpha;
    private float coneAlpha;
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

        bool bossValid = BossIndex >= 0
            && BossIndex < Main.maxNPCs
            && Main.npc[BossIndex].active
            && Main.npc[BossIndex].type == ModContent.NPCType<FreeestBird>()
            && Main.npc[BossIndex].ai[0] == (float)FreeestBird.ActionState.Screenshot;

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
                Projectile.Center = Vector2.Lerp(Projectile.Center, Main.player[TargetIndex].Center, 0.07f);

            frameAlpha = MathHelper.Min(1f, frameAlpha + 0.08f);
            coneAlpha = MathHelper.Min(1f, coneAlpha + 0.07f);
            aimProgress = MathHelper.Min(1f, aimProgress + 1f / 60f);
        }
        else if (FrameState == 1f)
        {
            frameAlpha = 1f;
            coneAlpha = MathHelper.Lerp(coneAlpha, 0.42f, 0.08f);
            snapFlash = MathHelper.Max(0f, snapFlash - 0.065f);
        }
        else
        {
            float fadeOutEndTimer = 15f;
            fadeOutTimer++;
            float t = 1f - Utils.GetLerpValue(0f, fadeOutEndTimer, fadeOutTimer, true);
            frameAlpha = t;
            coneAlpha = MathHelper.Min(coneAlpha, t);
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

        Vector2 center = Projectile.Center - Main.screenPosition;
        float halfW = BoxWidth * 0.5f;
        float halfH = BoxHeight * 0.5f;
        Vector2 topLeft = center - new Vector2(halfW, halfH);

        if (frameAlpha > 0.01f)
        {
            float veilAlpha = FrameState == 1f ? 0.24f : 0.12f;
            Main.EntitySpriteDraw(pixel, topLeft, unit, new Color(6, 22, 12) * (veilAlpha * frameAlpha), 0f, Vector2.Zero, new Vector2(BoxWidth, BoxHeight), SpriteEffects.None, 0);

            if (FrameState == 1f)
                DrawOuterMask(pixel, unit, topLeft, BoxWidth, BoxHeight, Color.Black * (0.5f * frameAlpha));
        }

        if (coneAlpha > 0.01f && BossIndex >= 0 && BossIndex < Main.maxNPCs && Main.npc[BossIndex].active && Main.npc[BossIndex].ModNPC is FreeestBird bird)
            DrawCone(pixel, glowBall, bird.GetEyeWorldPosition() - Main.screenPosition, center, halfW, halfH);

        if (frameAlpha > 0.01f)
            DrawViewfinder(pixel, glowBall, center, halfW, halfH);

        if (snapFlash > 0.01f)
        {
            Color flashColor = new Color(225, 255, 220, 0) * (snapFlash * snapFlash * 0.5f);
            Main.EntitySpriteDraw(pixel, topLeft, unit, flashColor, 0f, Vector2.Zero, new Vector2(BoxWidth, BoxHeight), SpriteEffects.None, 0);
        }

        return false;
    }

    private void DrawCone(Texture2D pixel, Texture2D glowBall, Vector2 eyePos, Vector2 boxCenter, float halfW, float halfH)
    {
        int slices = 64;
        float time = Main.GlobalTimeWrappedHourly;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;

        for (int i = 1; i <= slices; i++)
        {
            float raw = i / (float)slices;
            float t = MathF.Pow(raw, 1.75f);
            Vector2 pos = Vector2.Lerp(eyePos, boxCenter, t);
            float w = halfW * 2f * t;
            float h = halfH * 2f * t;

            float wave = 0.72f + 0.28f * MathF.Sin(raw * MathHelper.TwoPi * 6f - time * 9f);
            float depthFade = MathHelper.Lerp(1.35f, 0.45f, raw);
            Color wallTint = Color.Lerp(new Color(225, 255, 230, 0), new Color(55, 255, 80, 0), raw);

            float wallThickness = MathHelper.Lerp(3f, 22f, t);
            DrawBox(pixel, pos, w, h, wallTint * (0.042f * depthFade * wave * coneAlpha), wallThickness);
            DrawBox(pixel, pos, w, h, wallTint * (0.095f * depthFade * wave * coneAlpha), MathHelper.Lerp(1f, 3.5f, t));

            if (i % 2 == 0)
            {
                Vector2 bloomScale = new Vector2(w, h) / glowBall.Size() * 1.1f;
                Main.EntitySpriteDraw(glowBall, pos, null, wallTint * (0.032f * depthFade * coneAlpha), 0f, glowOrigin, bloomScale, SpriteEffects.None, 0);
            }
        }

        Color edgeOuter = new Color(55, 255, 80, 0) * (0.28f * coneAlpha);
        Color edgeMid = new Color(135, 255, 145, 0) * (0.48f * coneAlpha);
        Color edgeCore = new Color(235, 255, 235, 0) * (0.75f * coneAlpha);

        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 corner = boxCenter + new Vector2(sx * halfW, sy * halfH);
                DrawLine(pixel, eyePos, corner, edgeOuter, 12f);
                DrawLine(pixel, eyePos, corner, edgeMid, 5f);
                DrawLine(pixel, eyePos, corner, edgeCore, 2f);
            }
        }

        Main.EntitySpriteDraw(glowBall, eyePos, null, new Color(75, 255, 90, 0) * (0.75f * coneAlpha), 0f, glowOrigin, 0.58f, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(glowBall, eyePos, null, new Color(240, 255, 240, 0) * (0.9f * coneAlpha), 0f, glowOrigin, 0.24f, SpriteEffects.None, 0);
    }

    private void DrawViewfinder(Texture2D pixel, Texture2D glowBall, Vector2 center, float halfW, float halfH)
    {
        bool locked = FrameState == 1f;
        Color green = new(65, 255, 85, 0);
        Color white = new(225, 255, 220, 0);

        float borderThick = locked ? 4f : 2f;
        DrawBox(pixel, center, BoxWidth, BoxHeight, green * ((locked ? 0.32f : 0.18f) * frameAlpha), borderThick + 6f);
        DrawBox(pixel, center, BoxWidth, BoxHeight, Color.Lerp(green, white, snapFlash) * ((locked ? 0.9f : 0.55f) * frameAlpha), borderThick);

        float bracketLen = locked ? 72f : MathHelper.Lerp(92f, 62f, aimProgress);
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
            float r = MathHelper.Lerp(82f, 34f, aimProgress);
            Color retColor = new Color(155, 255, 145, 0) * (0.65f * frameAlpha);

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
                hitBorder = true;
            }
            else if (Player.position.Y > maxY)
            {
                Player.position.Y = maxY;
                if (Player.velocity.Y > 0f)
                    Player.velocity.Y = 0f;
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
        float rangeSq = 2000f * 2000f;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == frameType && proj.ai[2] == 1f && Vector2.DistanceSquared(Player.Center, proj.Center) <= rangeSq)
                return proj;
        }

        return null;
    }
}