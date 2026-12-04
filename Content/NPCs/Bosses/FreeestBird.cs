using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.NPCs.Bosses;

[AutoloadBossHead]
public class FreeestBird : ModNPC
{
    private const string BossPath = "HendecamMod/Content/NPCs/Bosses/";
    private const float FlapCycleTicks = 32f;
    private const float WingSizeMultiplier = 1.15f;
    private const float AsymmetryWarp = 0.24f;
    private const float IntroDurationTicks = 95f;
    private const float IntroBlendStartTicks = 65f;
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

    private static Asset<Texture2D> bodyTex;
    private static Asset<Texture2D> headTex;
    private static Asset<Texture2D> innerWingTex;
    private static Asset<Texture2D> outerWingTex;
    private static Asset<Texture2D> tailTex;

    public enum ActionState
    {
        Intro,
        Chase,
        Retreat
    }

    public ActionState AIState
    {
        get => (ActionState)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }

    public ref float StateTimer => ref NPC.ai[1];
    public ref float AttackTimer => ref NPC.ai[2];
    public ref float AttackStep => ref NPC.ai[3];

    public int TargetFacing = -1;
    public int DesiredSide = -1;
    public float HoverTimer;

    public Vector2 BodyPos;
    public Vector2 BodyRecoilOffset;

    private float rawPhase = 0.85f;
    private float landingSpreadBlend = 1f;
    private float headLookRot;
    private bool facingRight;
    private bool hasReachedPlayer;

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

        public WingPose(
            float innerElev,
            float outerElev,
            float innerSweep,
            float outerSweep,
            float depth,
            float upFold,
            float downVel,
            float bodyBob,
            float tailFlop,
            float tailSway)
        {
            InnerElev = innerElev;
            OuterElev = outerElev;
            InnerSweep = innerSweep;
            OuterSweep = outerSweep;
            Depth = depth;
            UpFold = upFold;
            DownVel = downVel;
            BodyBob = bodyBob;
            TailFlop = tailFlop;
            TailSway = tailSway;
        }

        public bool IsOuterInFront => MathF.Cos(OuterSweep) < 0f;

        public static WingPose FromFlapPhase(float rawPhase)
        {
            float phi = rawPhase - AsymmetryWarp * (MathF.Cos(rawPhase) - 1f);
            float cosPhi = MathF.Cos(phi);
            float sinPhi = MathF.Sin(phi);
            float forwardT = (1f - cosPhi) * 0.5f;

            return new WingPose(
                innerElev: InnerElevCenter + InnerElevAmp * MathF.Cos(phi + InnerElevLead),
                outerElev: OuterElevCenter + OuterElevAmp * MathF.Cos(phi - OuterElevLag),
                innerSweep: MathHelper.Lerp(InnerSweepBack, InnerSweepForward, forwardT),
                outerSweep: MathHelper.Lerp(OuterSweepBack, OuterSweepForward, forwardT),
                depth: -cosPhi,
                upFold: MathF.Max(0f, -sinPhi),
                downVel: sinPhi,
                bodyBob: -MathF.Sin(phi - 0.55f) * 10f,
                tailFlop: MathF.Sin(phi - 0.95f),
                tailSway: MathF.Sin(rawPhase * 0.5f) * 0.03f
            );
        }

        public static WingPose WideLanding(float time)
        {
            float breath = MathF.Sin(time * 0.12f) * MathHelper.ToRadians(3f);
            return new WingPose(
                innerElev: MathHelper.ToRadians(16f) + breath,
                outerElev: MathHelper.ToRadians(32f) + breath * 1.4f,
                innerSweep: MathHelper.ToRadians(0f),
                outerSweep: MathHelper.ToRadians(8f),
                depth: 0f,
                upFold: 0f,
                downVel: 0.85f,
                bodyBob: MathF.Sin(time * 0.10f) * 3f,
                tailFlop: -0.35f,
                tailSway: 0f
            );
        }

        public static WingPose Lerp(in WingPose a, in WingPose b, float t)
        {
            return new WingPose(
                MathHelper.Lerp(a.InnerElev, b.InnerElev, t),
                MathHelper.Lerp(a.OuterElev, b.OuterElev, t),
                MathHelper.Lerp(a.InnerSweep, b.InnerSweep, t),
                MathHelper.Lerp(a.OuterSweep, b.OuterSweep, t),
                MathHelper.Lerp(a.Depth, b.Depth, t),
                MathHelper.Lerp(a.UpFold, b.UpFold, t),
                MathHelper.Lerp(a.DownVel, b.DownVel, t),
                MathHelper.Lerp(a.BodyBob, b.BodyBob, t),
                MathHelper.Lerp(a.TailFlop, b.TailFlop, t),
                MathHelper.Lerp(a.TailSway, b.TailSway, t)
            );
        }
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
    private float introTrailAlpha;

    protected float LifeRatio => NPC.life / (float)NPC.lifeMax;
    protected static bool IsServer => Main.netMode != NetmodeID.MultiplayerClient;
    public static bool ExpertMode => Main.expertMode;
    public static bool MasterMode => Main.masterMode;
    public static bool LegendaryMode => (Main.getGoodWorld || Main.zenithWorld) && Main.masterMode;

    public override void Unload()
    {
        bodyTex = null;
        headTex = null;
        innerWingTex = null;
        outerWingTex = null;
        tailTex = null;
    }

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;

        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Poisoned] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.BoneJavelin] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.TentacleSpike] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.BloodButcherer] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Shimmer] = true;
    }

    public override void SetDefaults()
    {
        NPC.damage = 32;
        NPC.defense = 10;
        NPC.lifeMax = 3600;
        NPC.width = 110;
        NPC.height = 160;
        NPC.value = Item.buyPrice(gold: 5);
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.SpawnWithHigherTime(30);
        NPC.boss = true;
        NPC.npcSlots = 10f;
        NPC.aiStyle = -1;
        NPC.netAlways = true;

        AIState = ActionState.Intro;

        if (!Main.dedServ)
            Music = MusicID.Boss1;
    }

    public override bool CheckActive() => false;

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * 0.7f * balance * bossAdjustment);
        NPC.damage = (int)(NPC.damage * 0.75f);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return AIState is not (ActionState.Intro or ActionState.Retreat);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        BitsByte flags = new(hasReachedPlayer);
        writer.Write(flags);
        writer.Write((sbyte)DesiredSide);
        writer.Write(HoverTimer);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        hasReachedPlayer = flags[0];
        DesiredSide = reader.ReadSByte();
        HoverTimer = reader.ReadSingle();
    }

    public override void OnSpawn(IEntitySource source)
    {
        AIState = ActionState.Intro;
        StateTimer = 0f;
        AttackTimer = 0f;
        AttackStep = 0f;
        HoverTimer = 0f;
        hasReachedPlayer = false;
        trailCount = 0;
        introTrailAlpha = 1f;
        rawPhase = 0.85f;
        landingSpreadBlend = 1f;

        NPC.TargetClosest(true);
        if (NPC.HasValidTarget)
        {
            Player player = Main.player[NPC.target];
            TargetFacing = player.Center.X < NPC.Center.X ? -1 : 1;
            DesiredSide = -TargetFacing;
            facingRight = TargetFacing == 1;
        }

        NPC.velocity = new Vector2(0f, 32f);
        NPC.rotation = 0f;
        NPC.netUpdate = true;
    }

    public int ProjectileDamage(int damage)
    {
        if (Main.masterMode)
            return (int)(damage / 3.5f);
        if (Main.expertMode)
            return (int)(damage / 2.5f);
        return damage;
    }

    public override void AI()
    {
        HoverTimer++;
        NPC.dontTakeDamage = AIState is ActionState.Intro or ActionState.Retreat;

        if (AIState == ActionState.Retreat)
        {
            Retreat();
        }
        else if (EnsureValidTarget(out Player player))
        {
            UpdateHeadTracking(player);

            switch (AIState)
            {
                case ActionState.Intro: Intro(player); break;
                case ActionState.Chase: Chase(player); break;
            }
        }

        UpdateKinematicsAndAnimations();
    }

    private bool EnsureValidTarget(out Player player)
    {
        player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;

        if (!IsServer)
        {
            if (NPC.timeLeft < 600)
                NPC.timeLeft = 600;
            return player != null && player.active && !player.dead;
        }

        bool invalid = player == null || !player.active || player.dead || (hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) > 4000f);

        if (invalid)
        {
            int previousTarget = NPC.target;
            NPC.TargetClosest(false);
            player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;
            invalid = player == null || !player.active || player.dead || (hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) > 4000f);

            if (invalid)
            {
                SwitchState(ActionState.Retreat);
                return false;
            }

            if (NPC.target != previousTarget)
                NPC.netUpdate = true;
        }

        if (!hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) <= 1000f)
        {
            hasReachedPlayer = true;
            NPC.netUpdate = true;
        }

        if (NPC.timeLeft < 600)
            NPC.timeLeft = 600;

        return true;
    }

    protected void SwitchState(ActionState next, bool resetAttackStep = true)
    {
        if (!IsServer)
            return;

        AIState = next;
        StateTimer = 0f;
        AttackTimer = 0f;
        if (resetAttackStep)
            AttackStep = 0f;
        NPC.netUpdate = true;
    }

    #region States
    private void Intro(Player target)
    {
        StateTimer++;
        NPC.velocity.X = 0f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.25f);

        if (StateTimer < IntroBlendStartTicks)
        {
            landingSpreadBlend = 1f;
            rawPhase = 0.85f;
        }
        else
        {
            float blendT = Utils.GetLerpValue(IntroBlendStartTicks, IntroDurationTicks, StateTimer, true);
            landingSpreadBlend = 1f - MathHelper.SmoothStep(0f, 1f, blendT);
            rawPhase = (rawPhase + MathHelper.TwoPi / FlapCycleTicks) % MathHelper.TwoPi;
        }

        float landY = target.Center.Y - 175f;
        float dy = landY - NPC.Center.Y;
        float desiredVy = MathHelper.Clamp(dy * 0.048f, -4f, 32f);
        NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, desiredVy, 0.09f);

        if (StateTimer >= IntroDurationTicks && IsServer)
        {
            EnsureSide(target);
            landingSpreadBlend = 0f;
            SwitchState(ActionState.Chase);
        }
    }

    private void Chase(Player target)
    {
        if (StateTimer == 0f)
            EnsureSide(target);

        StateTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, 1f);
    }

    private void Retreat()
    {
        StateTimer++;
        landingSpreadBlend = 0f;

        int exitDir = DesiredSide is -1 or 1 ? DesiredSide : 1;
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, exitDir * 10f, 0.04f);
        NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -12f, 0.05f);
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.2f, 0.2f), 0.08f);

        if (StateTimer >= 90f && IsServer)
        {
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    protected float MoveTowards(Vector2 goal, float responsiveness, float minSpeed, float maxSpeed, float accelLerp, Vector2 inheritVel = default, float stopRadius = 10f)
    {
        Vector2 toGoal = goal - NPC.Center;
        float dist = toGoal.Length();

        Vector2 desiredVel = dist > stopRadius && dist > 0.01f
            ? (toGoal / dist) * MathHelper.Clamp(dist * responsiveness, minSpeed, maxSpeed) + inheritVel
            : inheritVel;

        NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, accelLerp);
        return dist;
    }

    protected void BrakeToStop(float lerp, float snapThreshold = 0.15f)
    {
        NPC.velocity = Vector2.Lerp(NPC.velocity, Vector2.Zero, lerp);
        if (NPC.velocity.LengthSquared() < snapThreshold * snapThreshold)
            NPC.velocity = Vector2.Zero;
    }

    protected int SpawnProjectile(Vector2 position, Vector2 velocity, int type, int damage, float knockback = 0f, float ai0 = 0f, float ai1 = 0f, float ai2 = 0f)
    {
        if (!IsServer)
            return Main.maxProjectiles;

        return Projectile.NewProjectile(
            NPC.GetSource_FromAI(),
            position,
            velocity,
            type,
            ProjectileDamage(damage),
            knockback,
            -1,
            ai0,
            ai1,
            ai2
        );
    }

    private void EnsureSide(Player target)
    {
        if (DesiredSide is not (-1 or 1))
        {
            DesiredSide = NPC.Center.X < target.Center.X ? -1 : 1;
            if (IsServer)
                NPC.netUpdate = true;
        }
    }

    private void HoverMoveTowards(Player target, float speedMultiplier = 1f)
    {
        EnsureSide(target);

        Vector2 desiredPos = target.Center + new Vector2(DesiredSide * 260f, -210f + MathF.Sin(HoverTimer * 0.03f) * 18f);
        float dist = Vector2.Distance(NPC.Center, desiredPos);
        float distT = Utils.GetLerpValue(180f, 900f, dist, true);
        float maxSpeed = MathHelper.Lerp(7.5f, 19f, distT) * speedMultiplier;

        MoveTowards(
            desiredPos,
            MathHelper.Lerp(0.045f, 0.09f, distT),
            1f,
            maxSpeed,
            MathHelper.Lerp(0.06f, 0.13f, distT),
            target.velocity * MathHelper.Lerp(0.25f, 0.7f, distT),
            stopRadius: 12f
        );
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.09f);
    }

    private void UpdateHeadTracking(Player target)
    {
        Vector2 toTarget = target.Center - NPC.Center;
        if (MathF.Abs(toTarget.X) > 24f)
        {
            facingRight = toTarget.X > 0f;
            TargetFacing = facingRight ? 1 : -1;
        }

        float desiredRot = facingRight
            ? MathF.Atan2(toTarget.Y, toTarget.X)
            : MathF.Atan2(-toTarget.Y, -toTarget.X);
        headLookRot = MathHelper.Lerp(headLookRot, Math.Clamp(desiredRot, -0.25f, 0.25f), 0.20f);
    }

    private WingPose GetCurrentWingPose()
    {
        WingPose flapPose = WingPose.FromFlapPhase(rawPhase);
        if (landingSpreadBlend <= 0.001f)
            return flapPose;

        WingPose widePose = WingPose.WideLanding(HoverTimer);
        return landingSpreadBlend >= 0.999f ? widePose : WingPose.Lerp(flapPose, widePose, landingSpreadBlend);
    }

    private void UpdateKinematicsAndAnimations()
    {
        if (AIState != ActionState.Intro)
            rawPhase = (rawPhase + MathHelper.TwoPi / FlapCycleTicks) % MathHelper.TwoPi;

        BodyPos = NPC.Center + BodyRecoilOffset;
        BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.16f);

        if (Main.dedServ)
            return;

        if (AIState == ActionState.Intro)
        {
            float targetAlpha = MathHelper.Clamp(NPC.velocity.Length() / 14f, 0f, 1f);
            introTrailAlpha = MathHelper.Lerp(introTrailAlpha, targetAlpha, 0.18f);
        }
        else
        {
            introTrailAlpha = MathHelper.Max(0f, introTrailAlpha - 0.06f);
        }

        if (introTrailAlpha > 0.01f)
        {
            for (int i = TrailLength - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot
            {
                WorldPos = BodyPos,
                Rotation = NPC.rotation,
                Pose = GetCurrentWingPose(),
                HeadRot = headLookRot,
                FacingRight = facingRight
            };

            if (trailCount < TrailLength)
                trailCount++;
        }
        else
        {
            trailCount = 0;
        }
    }
    #endregion

    #region Drawing
    private static void EnsureTextures()
    {
        bodyTex ??= ModContent.Request<Texture2D>(BossPath + "FreeestBird_Body");
        headTex ??= ModContent.Request<Texture2D>(BossPath + "FreeestBird_Head");
        innerWingTex ??= ModContent.Request<Texture2D>(BossPath + "FreeestBird_InnerWing");
        outerWingTex ??= ModContent.Request<Texture2D>(BossPath + "FreeestBird_OuterWing");
        tailTex ??= ModContent.Request<Texture2D>(BossPath + "FreeestBird_Tail");
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        EnsureTextures();

        if (!bodyTex.IsLoaded || !headTex.IsLoaded || !innerWingTex.IsLoaded || !outerWingTex.IsLoaded || !tailTex.IsLoaded)
            return false;

        if (BodyPos == Vector2.Zero)
            UpdateKinematicsAndAnimations();

        if (trailCount > 0 && introTrailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 0; i--)
            {
                float progress = 1f - (i + 1f) / (trailCount + 1f);
                float alpha = progress * progress * 0.55f * introTrailAlpha;
                TrailSnapshot snap = trail[i];
                DrawOrganicBirdPose(
                    spriteBatch,
                    screenPos,
                    snap.WorldPos,
                    snap.Rotation,
                    snap.Pose,
                    snap.HeadRot,
                    snap.FacingRight,
                    NPC.scale,
                    drawColor * alpha
                );
            }
        }

        DrawOrganicBirdPose(
            spriteBatch,
            screenPos,
            BodyPos,
            NPC.rotation,
            GetCurrentWingPose(),
            headLookRot,
            facingRight,
            NPC.scale,
            drawColor
        );

        return false;
    }

    private static void DrawOrganicBirdPose(
        SpriteBatch spriteBatch,
        Vector2 screenPos,
        Vector2 worldPos,
        float bodyRot,
        in WingPose pose,
        float headRot,
        bool isFacingRight,
        float scale,
        Color drawColor)
    {
        Texture2D body = bodyTex.Value;
        Texture2D head = headTex.Value;
        Texture2D innerWing = innerWingTex.Value;
        Texture2D outerWing = outerWingTex.Value;
        Texture2D tail = tailTex.Value;

        float bodyBobY = pose.BodyBob * scale;
        Vector2 bodyPos = worldPos - screenPos + new Vector2(0f, bodyBobY);

        Vector2 tailOffset = new Vector2(0f, (body.Height * 0.34f + pose.TailFlop * 4.5f) * scale).RotatedBy(bodyRot);
        Vector2 tailScale = new Vector2(1f + MathF.Max(0f, pose.DownVel) * 0.08f, 1f - pose.TailFlop * 0.13f) * scale;
        spriteBatch.Draw(
            tail,
            bodyPos + tailOffset,
            null,
            drawColor,
            bodyRot + pose.TailSway,
            new Vector2(tail.Width * 0.5f, tail.Height * 0.12f),
            tailScale,
            SpriteEffects.None,
            0f
        );

        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, pose, scale, drawColor, frontPass: false);
        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, pose, scale, drawColor, frontPass: false);

        spriteBatch.Draw(body, bodyPos, null, drawColor, bodyRot, body.Size() * 0.5f, scale, SpriteEffects.None, 0f);

        if (pose.IsOuterInFront)
        {
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, pose, scale, drawColor, frontPass: true);
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, pose, scale, drawColor, frontPass: true);
        }

        Vector2 headOffset = new Vector2(0f, -body.Height * 0.39f * scale).RotatedBy(bodyRot);
        Vector2 headPos = bodyPos + headOffset + new Vector2(0f, -bodyBobY * 0.35f);
        Vector2 headOrigin = new(head.Width * 0.58f, head.Height * 0.78f);
        SpriteEffects headEffects = SpriteEffects.None;
        if (isFacingRight)
        {
            headOrigin.X = head.Width - headOrigin.X;
            headEffects = SpriteEffects.FlipHorizontally;
        }

        spriteBatch.Draw(head, headPos, null, drawColor, bodyRot + headRot, headOrigin, scale, headEffects, 0f);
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
        Color drawColor,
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

        float behind01 = MathHelper.Clamp(-pose.Depth, 0f, 1f);
        Color depthTint = Color.Lerp(Color.White, new Color(125, 115, 160), behind01);
        Color innerColor = MultiplyColors(drawColor, depthTint);
        Color outerTint = curledInward ? Color.Lerp(depthTint, new Color(210, 195, 225), 0.75f) : depthTint;
        Color outerColor = MultiplyColors(drawColor, outerTint);

        SpriteEffects innerFx = innerFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        SpriteEffects outerFx = outerFlip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        if (!frontPass)
        {
            if (!curledInward)
                spriteBatch.Draw(outerWing, wristPos, null, outerColor, outerRot, outerOrigin, outerScale, outerFx, 0f);

            spriteBatch.Draw(innerWing, shoulderPos, null, innerColor, innerRot, innerOrigin, innerScale, innerFx, 0f);
        }
        else
        {
            spriteBatch.Draw(outerWing, wristPos, null, outerColor, outerRot, outerOrigin, outerScale, outerFx, 0f);
        }
    }

    private static Color MultiplyColors(Color a, Color b)
    {
        return new Color((a.R * b.R) / 255, (a.G * b.G) / 255, (a.B * b.B) / 255, (a.A * b.A) / 255);
    }
    #endregion
}