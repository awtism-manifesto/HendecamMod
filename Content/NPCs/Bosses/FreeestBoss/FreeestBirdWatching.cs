using HendecamMod.Common.Systems;
using HendecamMod.DetoursIL;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.NPCs.Bosses.FreeestBoss;

public class FreeestBirdWatching : ModNPC, ISurfaceBGDrawable
{
    public const float StateWatching = 0f;
    public const float StateLaunching = 1f;
    public const float StateStalking = 2f;

    private const float BackgroundScale = 0.19f;
    private const float ParallaxFactor = 0.62f;
    private const float FlapCycleTicks = 38f;
    private const float WingSizeMultiplier = 1.15f;
    private const float AsymmetryWarp = 0.24f;
    private const float LaunchToSpawnTicks = 135f;
    private const float StalkMaxTicks = 43200f;
    private const float LowHealthRatio = 0.4f;
    private const int DebuffThreshold = 5;
    private const int TrailLength = 10;

    private static readonly float InnerElevCenter = MathHelper.ToRadians(12f);
    private static readonly float InnerElevAmp = MathHelper.ToRadians(46f);
    private static readonly float InnerElevLead = MathHelper.ToRadians(24f);
    private static readonly float OuterElevCenter = MathHelper.ToRadians(11f);
    private static readonly float OuterElevAmp = MathHelper.ToRadians(44f);
    private static readonly float OuterElevLag = MathHelper.ToRadians(26f);
    private static readonly float InnerSweepBack = MathHelper.ToRadians(-22f);
    private static readonly float InnerSweepForward = MathHelper.ToRadians(62f);
    private static readonly float OuterSweepBack = MathHelper.ToRadians(-50f);
    private static readonly float OuterSweepForward = MathHelper.ToRadians(120f);

    private static readonly Color SilhouetteBaseColor = new(24, 22, 30, 255);

    private static Asset<Texture2D> bodyTex;
    private static Asset<Texture2D> headTex;
    private static Asset<Texture2D> innerWingTex;
    private static Asset<Texture2D> outerWingTex;
    private static Asset<Texture2D> tailTex;

    private static Texture2D bodySil;
    private static Texture2D headSil;
    private static Texture2D innerWingSil;
    private static Texture2D outerWingSil;
    private static Texture2D tailSil;

    private readonly struct WingPose
    {
        public readonly float InnerElev;
        public readonly float OuterElev;
        public readonly float InnerSweep;
        public readonly float OuterSweep;
        public readonly float Depth;
        public readonly float UpFold;
        public readonly float DownVel;
        public readonly float BodyBob;
        public readonly float TailFlop;
        public readonly float TailSway;

        public WingPose(float rawPhase)
        {
            float phi = rawPhase - AsymmetryWarp * (MathF.Cos(rawPhase) - 1f);
            float cosPhi = MathF.Cos(phi);
            float sinPhi = MathF.Sin(phi);
            float forwardT = (1f - cosPhi) * 0.5f;

            InnerElev = InnerElevCenter + InnerElevAmp * MathF.Cos(phi + InnerElevLead);
            OuterElev = OuterElevCenter + OuterElevAmp * MathF.Cos(phi - OuterElevLag);
            InnerSweep = MathHelper.Lerp(InnerSweepBack, InnerSweepForward, forwardT);
            OuterSweep = MathHelper.Lerp(OuterSweepBack, OuterSweepForward, forwardT);

            Depth = -cosPhi;
            UpFold = MathF.Max(0f, -sinPhi);
            DownVel = sinPhi;
            BodyBob = -MathF.Sin(phi - 0.55f) * 10f;
            TailFlop = MathF.Sin(phi - 0.95f);
            TailSway = MathF.Sin(rawPhase * 0.5f) * 0.03f;
        }

        public bool IsOuterInFront => MathF.Cos(OuterSweep) < 0f;
    }

    private struct TrailSnapshot
    {
        public Vector2 WorldPos;
        public float Rotation;
        public WingPose Pose;
        public float HeadRot;
        public bool FacingRight;
    }

    private readonly TrailSnapshot[] trail = new TrailSnapshot[TrailLength];
    private int trailCount;

    private float rawPhase;
    private float eyeTimer;
    private float headLookRot;
    private bool facingRight;
    private bool drawnInSurfaceBG;
    private bool playedLaunchRoar;

    public override string Texture => "HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird";

    public SurfaceBGLayer BackgroundLayer => SurfaceBGLayer.BeforeClose;

    public override void Unload()
    {
        Texture2D[] textures = [bodySil, headSil, innerWingSil, outerWingSil, tailSil];
        bodySil = null;
        headSil = null;
        innerWingSil = null;
        outerWingSil = null;
        tailSil = null;

        Main.QueueMainThreadAction(() =>
        {
            foreach (Texture2D tex in textures)
                tex?.Dispose();
        });
    }

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
    }

    public override void SetDefaults()
    {
        NPC.damage = 0;
        NPC.defense = 0;
        NPC.lifeMax = 1000;
        NPC.width = 60;
        NPC.height = 60;
        NPC.scale = BackgroundScale;
        NPC.knockBackResist = 0f;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;
        NPC.ShowNameOnHover = false;
        NPC.aiStyle = -1;
        NPC.hide = true;
        NPC.netAlways = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int bossType = ModContent.NPCType<FreeestBird>();
        foreach (NPC other in Main.ActiveNPCs)
        {
            if (other.whoAmI != NPC.whoAmI && (other.type == Type || other.type == bossType))
            {
                NPC.active = false;
                return;
            }
        }
    }

    public override bool CheckActive() => NPC.ai[0] == StateWatching;

    public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

    public override void DrawBehind(int index)
    {
        Main.instance.DrawCacheNPCsMoonMoon.Add(index);
    }

    public override float SpawnChance(NPCSpawnInfo spawnInfo)
    {
        if (!spawnInfo.Player.ZoneOverworldHeight)
            return 0f;

        if (NPC.AnyNPCs(Type) || NPC.AnyNPCs(ModContent.NPCType<FreeestBird>()))
            return 0f;

        if (BossDownedSystem.downedFreeestBird)
            return 0.015f;

        if (NPC.downedBoss2)
            return 0.45f;

        return 0.04f;
    }

    public override void AI()
    {
        eyeTimer += 1f / 60f;
        bool launching = NPC.ai[0] == StateLaunching;
        bool stalking = NPC.ai[0] == StateStalking;

        NPC.TargetClosest(false);
        if (!NPC.HasValidTarget)
        {
            if (launching)
            {
                NPC.active = false;
                return;
            }

            if (stalking)
            {
                NPC.timeLeft = 600;
                NPC.ai[1] += MathF.Max(1f, (float)Main.dayRate);
            }

            rawPhase = (rawPhase + MathHelper.TwoPi / FlapCycleTicks) % MathHelper.TwoPi;
            return;
        }

        Player target = Main.player[NPC.target];
        Vector2 toTarget = target.Center - NPC.Center;

        if (MathF.Abs(toTarget.X) > 16f)
            facingRight = toTarget.X > 0f;

        float desiredRot = facingRight
            ? MathF.Atan2(toTarget.Y, toTarget.X)
            : MathF.Atan2(-toTarget.Y, -toTarget.X);
        headLookRot = MathHelper.Lerp(headLookRot, Math.Clamp(desiredRot, -0.30f, 0.30f), 0.16f);

        if (launching)
        {
            if (!playedLaunchRoar)
            {
                playedLaunchRoar = true;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Roar, target.position);
            }

            NPC.timeLeft = 240;
            NPC.ai[1]++;
            NPC.velocity.X *= 0.88f;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.18f);

            if (NPC.ai[1] <= 14f)
            {
                rawPhase = Utils.AngleLerp(rawPhase, 0f, 0.28f);
                NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, 3.2f, 0.22f);
            }
            else if (NPC.ai[1] <= 25f)
            {
                float strokeT = (NPC.ai[1] - 14f) / 11f;
                rawPhase = MathHelper.Lerp(0f, 2.75f, strokeT * strokeT);

                if (NPC.ai[1] == 17f)
                    NPC.velocity.Y = -24f;
                else if (NPC.ai[1] > 17f)
                    NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -34f, 0.24f);
            }
            else
            {
                rawPhase = 2.82f + MathF.Sin(NPC.ai[1] * 0.35f) * 0.05f;
                if (NPC.Center.Y < target.Center.Y - 1250f)
                    NPC.velocity = Vector2.Zero;
                else
                    NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -36f, 0.12f);
            }

            if (!Main.dedServ && NPC.ai[1] >= 17f && NPC.velocity.LengthSquared() > 1f)
            {
                for (int i = TrailLength - 1; i > 0; i--)
                    trail[i] = trail[i - 1];

                trail[0] = new TrailSnapshot
                {
                    WorldPos = NPC.Center,
                    Rotation = NPC.rotation,
                    Pose = new WingPose(rawPhase),
                    HeadRot = headLookRot,
                    FacingRight = facingRight
                };

                if (trailCount < TrailLength)
                    trailCount++;
            }

            if (NPC.ai[1] >= LaunchToSpawnTicks)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 skySpawn = target.Center + new Vector2(0f, -850f);
                    int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)skySpawn.X, (int)skySpawn.Y, ModContent.NPCType<FreeestBird>(), ai0: 0f);
                    if (idx < Main.maxNPCs)
                        Main.npc[idx].netUpdate = true;
                }

                NPC.active = false;
            }
            return;
        }

        playedLaunchRoar = false;
        trailCount = 0;
        rawPhase = (rawPhase + MathHelper.TwoPi / FlapCycleTicks) % MathHelper.TwoPi;

        if (stalking)
        {
            NPC.timeLeft = 600;
            NPC.ai[1] += MathF.Max(1f, (float)Main.dayRate);

            if (Main.netMode != NetmodeID.MultiplayerClient && (NPC.ai[1] >= StalkMaxTicks || ShouldAmbush(target)))
            {
                NPC.ai[0] = StateLaunching;
                NPC.ai[1] = 0f;
                NPC.netUpdate = true;
                return;
            }
        }
        else if (toTarget.LengthSquared() < 1800f * 1800f)
        {
            NPC.timeLeft = 600;
        }

        float sideSign = NPC.Center.X >= target.Center.X ? 1f : -1f;
        float desiredX = target.Center.X + sideSign * (260f / ParallaxFactor);
        float groundY = FindSurfaceY(target.Center.X + sideSign * 260f, target.Center.Y);
        float desiredY = MathF.Min(groundY - 130f, target.Center.Y - 100f);

        Vector2 delta = new Vector2(desiredX, desiredY) - NPC.Center;
        Vector2 desiredVel = delta.Length() > 24f ? Vector2.Normalize(delta) * MathF.Min(delta.Length() * 0.035f, 5.5f) : Vector2.Zero;
        NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.04f);
        NPC.rotation = MathHelper.Lerp(NPC.rotation, Math.Clamp(NPC.velocity.X * 0.015f, -0.10f, 0.10f), 0.10f);
    }

    private static bool ShouldAmbush(Player target)
    {
        if (target.HasBuff(BuffID.PotionSickness))
            return true;

        if (target.statLife <= target.statLifeMax2 * LowHealthRatio)
            return true;

        int debuffCount = 0;
        for (int i = 0; i < Player.MaxBuffs; i++)
        {
            int buffType = target.buffType[i];
            if (buffType > 0 && target.buffTime[i] > 0 && Main.debuff[buffType])
                debuffCount++;
        }

        return debuffCount > DebuffThreshold;
    }

    private static float FindSurfaceY(float worldX, float fallbackY)
    {
        int tileX = Math.Clamp((int)(worldX / 16f), 10, Main.maxTilesX - 10);
        int startY = Math.Clamp((int)(fallbackY / 16f), 10, Main.maxTilesY - 20);

        while (startY > 10 && WorldGen.SolidOrSlopedTile(tileX, startY))
            startY--;

        for (int y = startY; y < Math.Min(Main.maxTilesY - 10, startY + 50); y++)
        {
            if (WorldGen.SolidOrSlopedTile(tileX, y))
                return y * 16f;
        }

        return fallbackY + 120f;
    }

    public void DrawInSurfaceBG(SpriteBatch spriteBatch, Vector2 screenPos, Color lightColor)
    {
        drawnInSurfaceBG = true;
        DrawWatcher(spriteBatch, screenPos, lightColor);
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        if (drawnInSurfaceBG)
        {
            drawnInSurfaceBG = false;
            if (Main.BackgroundEnabled)
                return false;
        }

        DrawWatcher(spriteBatch, screenPos, drawColor);
        return false;
    }

    private void DrawWatcher(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        bodyTex ??= ModContent.Request<Texture2D>(Texture + "_Body");
        headTex ??= ModContent.Request<Texture2D>(Texture + "_Head");
        innerWingTex ??= ModContent.Request<Texture2D>(Texture + "_InnerWing");
        outerWingTex ??= ModContent.Request<Texture2D>(Texture + "_OuterWing");
        tailTex ??= ModContent.Request<Texture2D>(Texture + "_Tail");

        if (!bodyTex.IsLoaded || !headTex.IsLoaded || !innerWingTex.IsLoaded || !outerWingTex.IsLoaded || !tailTex.IsLoaded)
            return;

        Texture2D body = EnsureSilhouette(ref bodySil, bodyTex.Value);
        Texture2D head = EnsureSilhouette(ref headSil, headTex.Value);
        Texture2D innerWing = EnsureSilhouette(ref innerWingSil, innerWingTex.Value);
        Texture2D outerWing = EnsureSilhouette(ref outerWingSil, outerWingTex.Value);
        Texture2D tail = EnsureSilhouette(ref tailSil, tailTex.Value);

        Color bodyColor = new(
            (drawColor.R * SilhouetteBaseColor.R) / 255,
            (drawColor.G * SilhouetteBaseColor.G) / 255,
            (drawColor.B * SilhouetteBaseColor.B) / 255,
            255
        );

        Vector2 screenCenter = new(Main.screenWidth * 0.5f, Main.screenHeight * 0.5f);
        float scale = NPC.scale;

        for (int i = trailCount - 1; i >= 0; i--)
        {
            float progress = 1f - (i + 1f) / (trailCount + 1f);
            float alpha = progress * progress * 0.55f;
            TrailSnapshot snap = trail[i];
            DrawBirdPose(
                spriteBatch,
                body,
                head,
                innerWing,
                outerWing,
                tail,
                screenCenter,
                screenPos,
                snap.WorldPos,
                snap.Rotation,
                snap.Pose,
                snap.HeadRot,
                snap.FacingRight,
                scale,
                bodyColor * alpha,
                out _
            );
        }

        DrawBirdPose(
            spriteBatch,
            body,
            head,
            innerWing,
            outerWing,
            tail,
            screenCenter,
            screenPos,
            NPC.Center,
            NPC.rotation,
            new WingPose(rawPhase),
            headLookRot,
            facingRight,
            scale,
            bodyColor,
            out Vector2 headPos
        );

        bool launching = NPC.ai[0] == StateLaunching;
        float rawGlow = MathHelper.Clamp((MathF.Sin(eyeTimer * 1.5f) - 0.25f) / 0.75f, 0f, 1f);
        float eyeGlow = launching ? 1f : rawGlow * rawGlow * (3f - 2f * rawGlow);

        if (eyeGlow > 0.01f)
        {
            Texture2D sharpTear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 eyeOffset = new Vector2(0f, -head.Height * 0.45f * scale).RotatedBy(NPC.rotation + headLookRot);
            Vector2 eyePos = headPos + eyeOffset;
            Vector2 tearOrigin = sharpTear.Size() * 0.5f;

            float glintScale = MathHelper.Lerp(0.45f, 1.0f, eyeGlow) + (launching ? 0.30f : 0f);
            Vector2 outerXScale = new Vector2(0.14f, 0.46f) * glintScale;
            Vector2 coreXScale = new Vector2(0.07f, 0.30f) * glintScale;

            Color glowRed = new Color(255, 45, 55, 0) * eyeGlow;
            Color glowCore = new Color(255, 235, 220, 0) * eyeGlow;
            float rotA = NPC.rotation + headLookRot + MathHelper.PiOver4;
            float rotB = NPC.rotation + headLookRot - MathHelper.PiOver4;

            spriteBatch.Draw(sharpTear, eyePos, null, glowRed, rotA, tearOrigin, outerXScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(sharpTear, eyePos, null, glowRed, rotB, tearOrigin, outerXScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(sharpTear, eyePos, null, glowCore, rotA, tearOrigin, coreXScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(sharpTear, eyePos, null, glowCore, rotB, tearOrigin, coreXScale, SpriteEffects.None, 0f);
        }
    }

    private static Texture2D EnsureSilhouette(ref Texture2D cache, Texture2D source)
    {
        if (cache != null && !cache.IsDisposed && cache.Width == source.Width && cache.Height == source.Height)
            return cache;

        cache?.Dispose();

        Color[] data = new Color[source.Width * source.Height];
        source.GetData(data);
        for (int i = 0; i < data.Length; i++)
        {
            byte a = data[i].A;
            data[i] = new Color(a, a, a, a);
        }

        cache = new Texture2D(Main.graphics.GraphicsDevice, source.Width, source.Height);
        cache.SetData(data);
        return cache;
    }

    private static void DrawBirdPose(
        SpriteBatch spriteBatch,
        Texture2D body,
        Texture2D head,
        Texture2D innerWing,
        Texture2D outerWing,
        Texture2D tail,
        Vector2 screenCenter,
        Vector2 screenPos,
        Vector2 worldPos,
        float bodyRot,
        in WingPose pose,
        float headRot,
        bool isFacingRight,
        float scale,
        Color color,
        out Vector2 headPos)
    {
        float bodyBobY = pose.BodyBob * scale;
        Vector2 bodyPos = Vector2.Lerp(screenCenter, worldPos - screenPos, ParallaxFactor) + new Vector2(0f, bodyBobY);

        Vector2 tailOffset = new Vector2(0f, (body.Height * 0.34f + pose.TailFlop * 4.5f) * scale).RotatedBy(bodyRot);
        Vector2 tailScale = new Vector2(1f + MathF.Max(0f, pose.DownVel) * 0.08f, 1f - pose.TailFlop * 0.13f) * scale;
        spriteBatch.Draw(
            tail,
            bodyPos + tailOffset,
            null,
            color,
            bodyRot + pose.TailSway,
            new Vector2(tail.Width * 0.5f, tail.Height * 0.12f),
            tailScale,
            SpriteEffects.None,
            0f
        );

        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, pose, scale, color, frontPass: false);
        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, pose, scale, color, frontPass: false);

        spriteBatch.Draw(body, bodyPos, null, color, bodyRot, body.Size() * 0.5f, scale, SpriteEffects.None, 0f);

        if (pose.IsOuterInFront)
        {
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, pose, scale, color, frontPass: true);
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, pose, scale, color, frontPass: true);
        }

        Vector2 headOffset = new Vector2(0f, -body.Height * 0.39f * scale).RotatedBy(bodyRot);
        headPos = bodyPos + headOffset + new Vector2(0f, -bodyBobY * 0.35f);
        Vector2 headOrigin = new(head.Width * 0.58f, head.Height * 0.78f);
        SpriteEffects headEffects = SpriteEffects.None;
        if (isFacingRight)
        {
            headOrigin.X = head.Width - headOrigin.X;
            headEffects = SpriteEffects.FlipHorizontally;
        }

        spriteBatch.Draw(head, headPos, null, color, bodyRot + headRot, headOrigin, scale, headEffects, 0f);
    }

    private static void DrawWing(
        SpriteBatch spriteBatch,
        Texture2D innerWing,
        Texture2D outerWing,
        Texture2D body,
        Vector2 bodyPos,
        float bodyRot,
        int side,
        in WingPose pose,
        float scale,
        Color color,
        bool frontPass)
    {
        float cosInner = MathF.Cos(pose.InnerSweep);
        float cosOuter = MathF.Cos(pose.OuterSweep);
        bool curledInward = cosOuter < 0f;

        if (frontPass && !curledInward)
            return;

        float persp = 1f + 0.12f * pose.Depth;
        float baseScale = scale * WingSizeMultiplier * persp;
        float chordY = 1f - 0.22f * pose.UpFold;

        float pinch = MathF.Max(0f, pose.Depth);
        Vector2 shoulderOffset = new Vector2(
            side * body.Width * (0.34f - 0.08f * pinch),
            -body.Height * (0.24f - 0.04f * pinch)
        ) * scale;
        Vector2 shoulderPos = bodyPos + shoulderOffset.RotatedBy(bodyRot);

        bool innerFlip = side == 1;
        int innerDir = innerFlip ? 1 : -1;
        float innerRot = bodyRot - innerDir * pose.InnerElev;
        Vector2 innerScale = new Vector2(MathF.Max(0.28f, MathF.Abs(cosInner)), chordY) * baseScale;
        Vector2 innerOrigin = new(innerWing.Width * 0.88f, innerWing.Height * 0.18f);
        if (innerFlip)
            innerOrigin.X = innerWing.Width - innerOrigin.X;

        Vector2 wristLocal = new(
            innerDir * innerWing.Width * 0.76f * innerScale.X,
            innerWing.Height * 0.02f * innerScale.Y
        );
        Vector2 wristPos = shoulderPos + wristLocal.RotatedBy(innerRot);

        bool outerFlip = (side == 1) ^ curledInward;
        int outerDir = outerFlip ? 1 : -1;
        float outerRot = bodyRot - outerDir * pose.OuterElev;
        Vector2 outerScale = new Vector2(MathF.Max(0.10f, MathF.Abs(cosOuter)), chordY * 0.96f) * baseScale;
        Vector2 outerOrigin = new(outerWing.Width * 0.86f, outerWing.Height * 0.22f);
        if (outerFlip)
            outerOrigin.X = outerWing.Width - outerOrigin.X;

        SpriteEffects innerFx = innerFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        SpriteEffects outerFx = outerFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        if (!frontPass)
        {
            if (!curledInward)
                spriteBatch.Draw(outerWing, wristPos, null, outerColor(color), outerRot, outerOrigin, outerScale, outerFx, 0f);

            spriteBatch.Draw(innerWing, shoulderPos, null, color, innerRot, innerOrigin, innerScale, innerFx, 0f);
        }
        else
        {
            spriteBatch.Draw(outerWing, wristPos, null, outerColor(color), outerRot, outerOrigin, outerScale, outerFx, 0f);
        }
    }

    private static Color outerColor(Color color) => color;
}