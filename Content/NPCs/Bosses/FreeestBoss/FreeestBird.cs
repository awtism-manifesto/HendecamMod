using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Projectiles.Enemies.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace HendecamMod.Content.NPCs.Bosses.FreeestBoss;

[AutoloadBossHead]
public class FreeestBird : ModNPC
{
    public static readonly Asset<Texture2D> bodyTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_Body");
    public static readonly Asset<Texture2D> headTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_Head");
    public static readonly Asset<Texture2D> innerWingTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_InnerWing");
    public static readonly Asset<Texture2D> outerWingTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_OuterWing");
    public static readonly Asset<Texture2D> tailTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_Tail");
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public enum ActionState
    {
        Intro,
        Chase,
        BigFlap,
        BigFlapMaster,
        FeatherChomp,
        FeatherChompMaster,
        FeatherCrossing,
        Screenshot,
        TornadoBlender,
        Transition,
        Despawn
    }

    public ActionState AIState
    {
        get => (ActionState)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }

    public ref float aiTimer => ref NPC.ai[1];
    public ref float attackTimer => ref NPC.ai[2];
    public ref float attackCount => ref NPC.ai[3];

    public float HoverTimer;
    public Vector2 BodyRecoilOffset;

    private int attackCycle;
    private int screenshotFrameIdx;
    private int blendnadoIdx;
    private long collectedCopper;
    private float rawPhase;
    private float landingSpreadBlend;
    private float leftWingOverrideBlend;
    private float rightWingOverrideBlend;
    private float eyeGlowBlend;
    private float burstGlowAlpha;
    private float screenshotDepthBlend;
    private float explodeCharge;
    private float explodeFade;
    private WingPose leftWingOverride;
    private WingPose rightWingOverride;
    private Vector2 crossingAimPos;
    private Vector2 screenshotBoxCenter;
    private Vector2 screenshotTargetPos;
    private Vector2 tornadoCenter;
    private float tornadoPerchY;
    private float tornadoBaseAngle;
    private float headLookRot;
    private bool facingRight;
    private bool hasReachedPlayer;

    private bool fastFlapping;
    private bool bigFlapping;
    private bool lockFlapPhase;
    private bool wingOverrideActive;
    private float targetTrailAlpha;

    private TrailSnapshot[] trail;
    private int trailCount;
    private float trailAlpha;

    private WingPose[] oldLeftWings;
    private WingPose[] oldRightWings;
    private Vector2[] oldWingPositions;
    private float[] oldWingRotations;
    private int wingBlurCount;
    private float wingBlurAlpha;

    private ExplosionBeam[] beams;
    private int beamCount;
    private VertexStrip beamStrip;
    private Vector2[] beamPositions;
    private float[] beamRotations;

    private bool IsSmoking => NPC.life <= NPC.lifeMax * 0.5f;
    private float BrokenSeverity => IsSmoking ? Utils.GetLerpValue(0.5f, 0.08f, NPC.life / (float)NPC.lifeMax, true) : 0f;
    private float RenderScale => NPC.scale * MathHelper.Lerp(1f, 0.90f, screenshotDepthBlend);
    public static bool ExpertMode => Main.expertMode;
    public static bool MasterMode => Main.masterMode;
    public static bool LegendaryMode => (Main.getGoodWorld || Main.zenithWorld) && Main.masterMode;

    private struct WingPose
    {
        public float InnerElev;
        public float OuterElev;
        public float InnerSweep;
        public float OuterSweep;
        public float Depth;
        public float UpFold;
        public float DownVel;
        public float BodyBob;
        public float TailFlop;
        public float TailSway;

        public bool IsOuterInFront => MathF.Cos(OuterSweep) < 0f;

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

        public static WingPose WideLanding(float time)
        {
            float breath = MathF.Sin(time * 0.12f) * MathHelper.ToRadians(3f);
            return new WingPose(
                MathHelper.ToRadians(16f) + breath,
                MathHelper.ToRadians(32f) + breath * 1.4f,
                0f,
                MathHelper.ToRadians(8f),
                0f,
                0f,
                0.85f,
                MathF.Sin(time * 0.10f) * 3f,
                -0.35f,
                0f
            );
        }

        public static WingPose HoverSteady()
        {
            return new WingPose(
                MathHelper.ToRadians(14f),
                MathHelper.ToRadians(24f),
                MathHelper.ToRadians(4f),
                MathHelper.ToRadians(12f),
                0f,
                0f,
                0.4f,
                0f,
                -0.2f,
                0f
            );
        }

        public static WingPose BigFlapRaise(float t)
        {
            return new WingPose(
                MathHelper.Lerp(MathHelper.ToRadians(22f), MathHelper.ToRadians(66f), t),
                MathHelper.Lerp(MathHelper.ToRadians(26f), MathHelper.ToRadians(80f), t),
                MathHelper.Lerp(MathHelper.ToRadians(-8f), MathHelper.ToRadians(-22f), t),
                MathHelper.Lerp(MathHelper.ToRadians(-14f), MathHelper.ToRadians(-36f), t),
                MathHelper.Lerp(-0.35f, -0.85f, t),
                MathHelper.Lerp(0.12f, 0.04f, t),
                MathHelper.Lerp(0f, -0.65f, t),
                MathHelper.Lerp(2f, 10f, t),
                MathHelper.Lerp(0f, 0.55f, t),
                0f
            );
        }

        public static WingPose BigFlapSlam()
        {
            return new WingPose(
                MathHelper.ToRadians(-28f),
                MathHelper.ToRadians(-24f),
                MathHelper.ToRadians(56f),
                MathHelper.ToRadians(124f),
                0.95f,
                0f,
                1f,
                -14f,
                -0.85f,
                0f
            );
        }

        public static WingPose Lerp(WingPose a, WingPose b, float t)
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
        public WingPose LeftPose;
        public WingPose RightPose;
        public float HeadRot;
        public bool FacingRight;
    }

    private struct ExplosionBeam
    {
        public float Angle;
        public float Spin;
        public float MaxWidth;
        public float Timer;
        public bool Bright;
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
        NPC.lifeMax = 6500;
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

        trail = new TrailSnapshot[10];
        oldLeftWings = new WingPose[6];
        oldRightWings = new WingPose[6];
        oldWingPositions = new Vector2[6];
        oldWingRotations = new float[6];
        beams = new ExplosionBeam[22];
        beamPositions = new Vector2[4];
        beamRotations = new float[4];
        beamStrip = new VertexStrip();

        screenshotFrameIdx = -1;
        blendnadoIdx = -1;
        rawPhase = 0.85f;
        landingSpreadBlend = 1f;
        explodeFade = 1f;
        trailAlpha = 1f;
        AIState = ActionState.Intro;

        if (!Main.dedServ)
        {
            Music = MusicID.Boss1;
        }
    }

    public override bool CheckActive() => false;

    public override bool CheckDead()
    {
        NPC.life = 1;
        NPC.dontTakeDamage = true;

        if (AIState != ActionState.Transition && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ReleaseScreenshotFrame();
            ReleaseBlendnado();
            SwitchState(ActionState.Transition);
        }

        return false;
    }

    public override void OnKill()
    {
        ReleaseScreenshotFrame();
        ReleaseBlendnado();
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * 0.7f * balance * bossAdjustment);
        NPC.damage = (int)(NPC.damage * 0.75f);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return AIState is not (ActionState.Intro or ActionState.Screenshot or ActionState.TornadoBlender or ActionState.Transition or ActionState.Despawn);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(hasReachedPlayer);
        writer.Write((byte)attackCycle);
        writer.Write((short)screenshotFrameIdx);
        writer.Write((short)blendnadoIdx);
        writer.Write(HoverTimer);
        writer.WriteVector2(crossingAimPos);
        writer.WriteVector2(screenshotBoxCenter);
        writer.WriteVector2(screenshotTargetPos);
        writer.WriteVector2(tornadoCenter);
        writer.Write(tornadoPerchY);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        hasReachedPlayer = reader.ReadBoolean();
        attackCycle = reader.ReadByte();
        screenshotFrameIdx = reader.ReadInt16();
        blendnadoIdx = reader.ReadInt16();
        HoverTimer = reader.ReadSingle();
        crossingAimPos = reader.ReadVector2();
        screenshotBoxCenter = reader.ReadVector2();
        screenshotTargetPos = reader.ReadVector2();
        tornadoCenter = reader.ReadVector2();
        tornadoPerchY = reader.ReadSingle();
    }

    public override void OnSpawn(IEntitySource source)
    {
        Main.NewText("cver");
        AIState = ActionState.Intro;
        aiTimer = 0f;
        attackTimer = 0f;
        attackCount = 0f;
        HoverTimer = 0f;
        BodyRecoilOffset = Vector2.Zero;
        attackCycle = 0;
        screenshotFrameIdx = -1;
        blendnadoIdx = -1;
        collectedCopper = 0;
        hasReachedPlayer = false;
        trailCount = 0;
        trailAlpha = 1f;
        wingBlurCount = 0;
        wingBlurAlpha = 0f;
        beamCount = 0;
        rawPhase = 0.85f;
        landingSpreadBlend = 1f;
        leftWingOverrideBlend = 0f;
        rightWingOverrideBlend = 0f;
        eyeGlowBlend = 0f;
        burstGlowAlpha = 0f;
        screenshotDepthBlend = 0f;
        explodeCharge = 0f;
        explodeFade = 1f;
        tornadoCenter = NPC.Center;
        tornadoPerchY = NPC.Center.Y;

        NPC.TargetClosest(true);
        if (NPC.HasValidTarget)
        {
            Player player = Main.player[NPC.target];
            facingRight = player.Center.X >= NPC.Center.X;
            crossingAimPos = player.Center;
            screenshotBoxCenter = player.Center;
            screenshotTargetPos = NPC.Center;
            tornadoCenter = player.Center;
        }

        NPC.velocity = new Vector2(0f, 32f);
        NPC.rotation = 0f;
        NPC.netUpdate = true;
    }

    public int ProjectileDamage(int damage)
    {
        if (MasterMode)
            return (int)(damage / 3.5f);
        if (ExpertMode)
            return (int)(damage / 2.5f);
        return damage;
    }

    public override void AI()
    {
        HoverTimer++;
        fastFlapping = false;
        bigFlapping = false;
        lockFlapPhase = false;
        wingOverrideActive = false;
        targetTrailAlpha = 0f;

        NPC.dontTakeDamage = AIState is ActionState.Intro or ActionState.Transition or ActionState.Despawn;
        if (NPC.timeLeft < 600)
            NPC.timeLeft = 600;

        if (AIState == ActionState.Despawn)
        {
            Despawn();
        }
        else
        {
            Player player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;
            bool validTarget;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                validTarget = player != null && player.active && !player.dead;
            }
            else
            {
                bool invalid = player == null || !player.active || player.dead || (hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) > 4000f);
                if (invalid)
                {
                    int previousTarget = NPC.target;
                    NPC.TargetClosest(false);
                    player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;
                    invalid = player == null || !player.active || player.dead || (hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) > 4000f);

                    if (invalid)
                    {
                        ReleaseScreenshotFrame();
                        ReleaseBlendnado();
                        SwitchState(ActionState.Despawn);
                        validTarget = false;
                    }
                    else
                    {
                        if (NPC.target != previousTarget)
                            NPC.netUpdate = true;
                        validTarget = true;
                    }
                }
                else
                {
                    validTarget = true;
                }

                if (validTarget && !hasReachedPlayer && Vector2.Distance(NPC.Center, player.Center) <= 1000f)
                {
                    hasReachedPlayer = true;
                    NPC.netUpdate = true;
                }
            }

            if (validTarget)
            {
                UpdateHeadTracking(player.Center);

                switch (AIState)
                {
                    case ActionState.Intro: Intro(player); break;
                    case ActionState.Chase: DoChase(player); break;
                    case ActionState.BigFlap: BigFlap(player); break;
                    case ActionState.BigFlapMaster: BigFlapMaster(player); break;
                    case ActionState.FeatherChomp: FeatherChomp(player); break;
                    case ActionState.FeatherChompMaster: FeatherChompMaster(player); break;
                    case ActionState.FeatherCrossing: FeatherCrossing(player); break;
                    case ActionState.Screenshot: Screenshot(player); break;
                    case ActionState.TornadoBlender: TornadoBlender(player); break;
                    case ActionState.Transition: Transition(player); break;
                }
            }
        }

        if (!lockFlapPhase)
        {
            float flapTicks = fastFlapping ? 20f : 30f;
            rawPhase = (rawPhase + MathHelper.TwoPi / flapTicks) % MathHelper.TwoPi;
        }

        if (!wingOverrideActive)
        {
            leftWingOverrideBlend = MathHelper.Max(0f, leftWingOverrideBlend - 0.12f);
            rightWingOverrideBlend = MathHelper.Max(0f, rightWingOverrideBlend - 0.12f);
        }

        if (AIState != ActionState.Transition)
        {
            explodeCharge = MathHelper.Max(0f, explodeCharge - 0.12f);
            explodeFade = 1f;
            if (explodeCharge <= 0f)
                beamCount = 0;
        }

        BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.16f);

        float targetEyeGlow = 0f;
        if (AIState == ActionState.Screenshot)
            targetEyeGlow = attackCount == 0f ? 1f : 0.5f;
        else if (AIState == ActionState.Transition)
            targetEyeGlow = 1f;

        eyeGlowBlend = MathHelper.Lerp(eyeGlowBlend, targetEyeGlow, 0.14f);
        if (eyeGlowBlend < 0.005f)
            eyeGlowBlend = 0f;

        float targetDepth = (AIState == ActionState.Screenshot && (attackCount >= 1f || attackTimer >= 25f))
            || (AIState == ActionState.TornadoBlender && attackCount == 6f)
            ? 1f
            : 0f;
        screenshotDepthBlend = MathHelper.Lerp(screenshotDepthBlend, targetDepth, 0.10f);
        if (screenshotDepthBlend < 0.005f)
            screenshotDepthBlend = 0f;

        if (burstGlowAlpha > 0f)
            burstGlowAlpha = MathHelper.Max(0f, burstGlowAlpha - 0.06f);

        if (bigFlapping)
            wingBlurAlpha = MathHelper.Min(1f, wingBlurAlpha + 0.28f);
        else
            wingBlurAlpha = MathHelper.Max(0f, wingBlurAlpha - 0.1f);

        if (Main.dedServ)
            return;

        GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose);

        if (targetTrailAlpha > 0f)
            trailAlpha = MathHelper.Lerp(trailAlpha, targetTrailAlpha, AIState == ActionState.Intro ? 0.18f : 0.25f);
        else
            trailAlpha = MathHelper.Max(0f, trailAlpha - 0.06f);

        if (trailAlpha > 0.01f)
        {
            for (int i = trail.Length - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot
            {
                WorldPos = NPC.Center + BodyRecoilOffset,
                Rotation = NPC.rotation,
                LeftPose = leftPose,
                RightPose = rightPose,
                HeadRot = headLookRot,
                FacingRight = facingRight
            };
            trailCount = Math.Min(trailCount + 1, trail.Length);
        }
        else
        {
            trailCount = 0;
        }

        if (wingBlurAlpha > 0.01f)
        {
            for (int i = oldLeftWings.Length - 1; i > 0; i--)
            {
                oldLeftWings[i] = oldLeftWings[i - 1];
                oldRightWings[i] = oldRightWings[i - 1];
                oldWingPositions[i] = oldWingPositions[i - 1];
                oldWingRotations[i] = oldWingRotations[i - 1];
            }

            oldLeftWings[0] = leftPose;
            oldRightWings[0] = rightPose;
            oldWingPositions[0] = NPC.Center + BodyRecoilOffset;
            oldWingRotations[0] = NPC.rotation;
            wingBlurCount = Math.Min(wingBlurCount + 1, oldLeftWings.Length);
        }
        else
        {
            wingBlurCount = 0;
        }

        UpdateBrokenEffects(leftPose, rightPose);
    }

    #region Attacks
    public void Intro(Player target)
    {
        aiTimer++;
        lockFlapPhase = true;
        targetTrailAlpha = MathHelper.Clamp(NPC.velocity.Length() / 14f, 0f, 1f);
        NPC.velocity.X = 0f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.25f);

        if (aiTimer < 65f)
        {
            landingSpreadBlend = 1f;
            rawPhase = 0.85f;
        }
        else
        {
            landingSpreadBlend = 1f - MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(65f, 95f, aiTimer, true));
            rawPhase = (rawPhase + MathHelper.TwoPi / 30f) % MathHelper.TwoPi;
        }

        float desiredVy = MathHelper.Clamp((target.Center.Y - 360f - NPC.Center.Y) * 0.048f, -4f, 32f);
        NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, desiredVy, 0.09f);

        if (aiTimer >= 95f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            landingSpreadBlend = 0f;
            SwitchState(ActionState.Chase);
        }
    }

    public void DoChase(Player target)
    {
        aiTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, 1f);

        if (aiTimer >= 135f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ActionState nextAttack = (attackCycle % 5) switch
            {
                0 => MasterMode && Main.rand.NextBool() ? ActionState.BigFlapMaster : ActionState.BigFlap,
                1 => MasterMode && Main.rand.NextBool() ? ActionState.FeatherChompMaster : ActionState.FeatherChomp,
                2 => ActionState.FeatherCrossing,
                3 => ActionState.Screenshot,
                _ => ActionState.TornadoBlender
            };

            attackCycle++;
            SwitchState(nextAttack);
        }
    }

    public void BigFlap(Player target)
    {
        int bigFlapCount = MasterMode ? 5 : (ExpertMode ? 4 : 3);

        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (attackCount == 0f)
        {
            Vector2 overheadPos = target.Center + new Vector2(0f, -380f);
            MoveTowards(overheadPos, 0.10f, 3f, 22f, 0.14f, target.velocity * 0.55f, stopRadius: 10f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.10f);

            bool aligned = MathF.Abs(NPC.Center.X - overheadPos.X) <= 44f && MathF.Abs(NPC.Center.Y - overheadPos.Y) <= 56f;
            if (Main.netMode != NetmodeID.MultiplayerClient && ((attackTimer >= 15f && aligned) || attackTimer >= 55f))
            {
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        bigFlapping = true;
        WingPose flapPose = EvalFlapPose(attackTimer, 0f, 25f, 35f, 55f, WingPose.BigFlapRaise(0f));
        SetSymmetricWingOverride(flapPose, 0.16f);

        if (attackTimer >= 30f && attackTimer <= 45f)
            targetTrailAlpha = 0.65f;

        if (attackTimer <= 25f)
        {
            NPC.velocity *= 0.90f;
        }
        else if (attackTimer <= 35f)
        {
            if (attackTimer == 30f)
            {
                NPC.velocity = new Vector2(0f, -9f);
                BodyRecoilOffset.Y = -10f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.25f, Volume = 0.95f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int featherCount = (ExpertMode ? 12 : 8) + ((int)attackCount);
                    float spreadRad = MathHelper.ToRadians(120f);
                    int featherType = ModContent.ProjectileType<FreeFeather>();

                    for (int i = 0; i < featherCount; i++)
                    {
                        float frac = featherCount > 1 ? (i / (float)(featherCount - 1)) - 0.5f : 0f;
                        float angle = MathHelper.PiOver2 + frac * spreadRad;
                        Vector2 dir = angle.ToRotationVector2();
                        Vector2 spawnPos = NPC.Center + new Vector2(dir.X * 155f, dir.Y * 105f + 24f);
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, Vector2.Zero, featherType, ProjectileDamage(30), 0f, -1, angle, 0f, 30f);
                    }

                    NPC.netUpdate = true;
                }
            }
            else
            {
                NPC.velocity *= 0.95f;
            }
        }
        else
        {
            NPC.velocity *= 0.94f;
            NPC.velocity.Y += 0.12f;
        }

        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);

        if (attackTimer >= 55f)
        {
            if (attackCount < bigFlapCount)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    attackCount++;
                    attackTimer = 0f;
                    NPC.netUpdate = true;
                }
            }
            else
            {
                rawPhase = 0.85f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    SwitchState(ActionState.Chase);
            }
        }
    }

    public void BigFlapMaster(Player target)
    {
        int bigFlapCount = 5;

        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (attackCount == 0f)
        {
            Vector2 overheadPos = target.Center + new Vector2(0f, -380f);
            MoveTowards(overheadPos, 0.10f, 3f, 22f, 0.14f, target.velocity * 0.55f, stopRadius: 10f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.10f);

            bool aligned = MathF.Abs(NPC.Center.X - overheadPos.X) <= 44f && MathF.Abs(NPC.Center.Y - overheadPos.Y) <= 56f;
            if (Main.netMode != NetmodeID.MultiplayerClient && ((attackTimer >= 15f && aligned) || attackTimer >= 55f))
            {
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        bigFlapping = true;
        WingPose flapPose = EvalFlapPose(attackTimer, 0f, 25f, 35f, 55f, WingPose.BigFlapRaise(0f));
        SetSymmetricWingOverride(flapPose, 0.16f);

        if (attackTimer >= 30f && attackTimer <= 45f)
            targetTrailAlpha = 0.65f;

        if (attackTimer <= 25f)
        {
            NPC.velocity *= 0.90f;
        }
        else if (attackTimer <= 35f)
        {
            if (attackTimer == 30f)
            {
                NPC.velocity = new Vector2(0f, -5f);
                BodyRecoilOffset.Y = -10f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.25f, Volume = 0.95f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int featherCount = (int)attackCount % 2 == 0 ? 10 : 11;
                    float spreadRad = MathHelper.ToRadians(100f);
                    int featherType = ModContent.ProjectileType<FreeFeather>();

                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 wingCenter = NPC.Center + new Vector2(side * 150f, 12f);
                        float centerAngle = MathHelper.PiOver2 + side * MathHelper.ToRadians(15f);

                        for (int i = 0; i < featherCount; i++)
                        {
                            float frac = featherCount > 1 ? (i / (float)(featherCount - 1)) - 0.5f : 0f;
                            float angle = centerAngle + frac * spreadRad;
                            Vector2 dir = angle.ToRotationVector2();
                            Vector2 spawnPos = wingCenter + dir * 55f;
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, Vector2.Zero, featherType, ProjectileDamage(30), 0f, -1, angle, 0f, 30f);
                        }
                    }

                    NPC.netUpdate = true;
                }
            }
            else
            {
                NPC.velocity *= 0.95f;
            }
        }
        else
        {
            NPC.velocity *= 0.94f;
            NPC.velocity.Y += 0.12f;
        }

        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);

        if (attackTimer >= 55f)
        {
            if (attackCount < bigFlapCount)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    attackCount++;
                    attackTimer = 0f;
                    NPC.netUpdate = true;
                }
            }
            else
            {
                rawPhase = 0.85f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    SwitchState(ActionState.Chase);
            }
        }
    }

    public void FeatherChomp(Player target)
    {
        int chompSets = 6;
        int chompDelayTimer = 55;

        aiTimer++;
        fastFlapping = attackCount < chompSets;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, fastFlapping ? 0.75f : 0.95f);

        if (attackCount < chompSets)
        {
            attackTimer++;

            if (attackTimer == 10f)
            {
                BodyRecoilOffset.Y = -6f;
                burstGlowAlpha = 0.65f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = 0.15f, Volume = 0.75f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int featherType = ModContent.ProjectileType<MawFeather>();
                    float chompAngle = (int)attackCount * (MathHelper.Pi / 3f) + Main.rand.NextFloat(-0.18f, 0.18f);

                    for (int sideIndex = 0; sideIndex < 2; sideIndex++)
                    {
                        int jawSide = sideIndex == 0 ? -1 : 1;

                        for (int tooth = 0; tooth < 8; tooth++)
                        {
                            Vector2 wingOffset = new(jawSide * Main.rand.NextFloat(90f, 165f), Main.rand.NextFloat(-40f, 48f));
                            Vector2 fallVel = new(jawSide * Main.rand.NextFloat(5.5f, 11.5f), Main.rand.NextFloat(-3.5f, 2.5f));
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + wingOffset, fallVel, featherType, ProjectileDamage(32), 0f, -1, MawFeather.PackConfig(tooth, jawSide, NPC.target), chompAngle);
                        }
                    }
                }
            }

            if (attackTimer >= chompDelayTimer)
            {
                attackTimer = 0f;
                attackCount++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
        }
        else if (aiTimer >= chompSets * chompDelayTimer + 125f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            SwitchState(ActionState.Chase);
        }
    }

    public void FeatherChompMaster(Player target)
    {
        int chompSets = 5;
        int chompDelayTimer = 80;

        aiTimer++;
        fastFlapping = attackCount < chompSets;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, fastFlapping ? 0.75f : 0.95f);

        if (attackCount < chompSets)
        {
            attackTimer++;

            if (attackTimer == 10f)
            {
                BodyRecoilOffset.Y = -6f;
                burstGlowAlpha = 0.65f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = 0.15f, Volume = 0.75f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int featherType = ModContent.ProjectileType<MawFeatherMaster>();

                    int SpawnTooth(int tooth, int jawSide, int leaderOrTarget)
                    {
                        Vector2 wingOffset = new(jawSide * Main.rand.NextFloat(90f, 165f), Main.rand.NextFloat(-40f, 48f));
                        Vector2 fallVel = new(jawSide * Main.rand.NextFloat(5.5f, 11.5f), Main.rand.NextFloat(-3.5f, 2.5f));
                        return Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + wingOffset, fallVel, featherType, ProjectileDamage(32), 0f, -1, tooth, jawSide, leaderOrTarget);
                    }

                    int leaderIdx = SpawnTooth(5, -1, NPC.target);
                    if (leaderIdx < Main.maxProjectiles)
                    {
                        int leaderId = Main.projectile[leaderIdx].identity;

                        for (int jawSide = -1; jawSide <= 1; jawSide += 2)
                        {
                            for (int tooth = 0; tooth < 11; tooth++)
                            {
                                if (jawSide == -1 && tooth == 5)
                                    continue;

                                SpawnTooth(tooth, jawSide, leaderId);
                            }
                        }
                    }
                }
            }

            if (attackTimer >= chompDelayTimer)
            {
                attackTimer = 0f;
                attackCount++;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
        }
        else if (aiTimer >= chompSets * chompDelayTimer + 170f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            SwitchState(ActionState.Chase);
        }
    }

    public void FeatherCrossing(Player target)
    {
        int sweeps = 5;
        float hoverHeight = 500f;

        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (attackCount == 0f)
        {
            bigFlapping = true;
            WingPose prepPose = EvalFlapPose(attackTimer, 0f, 20f, 40f, 60f, WingPose.HoverSteady());
            SetSymmetricWingOverride(prepPose, 0.16f);

            if (attackTimer >= 25f && attackTimer <= 40f)
                targetTrailAlpha = 0.65f;

            if (attackTimer <= 20f)
            {
                NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(0f, 1.5f), 0.08f);
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);
            }
            else if (attackTimer <= 40f)
            {
                if (attackTimer == 25f)
                {
                    Vector2 toHover = (target.Center - new Vector2(0f, hoverHeight)) - NPC.Center;
                    NPC.velocity = new Vector2(MathHelper.Clamp(toHover.X * 0.06f, -12f, 12f), MathHelper.Clamp(toHover.Y * 0.075f - 4f, -15f, -7f));
                    BodyRecoilOffset.Y = -10f;
                    burstGlowAlpha = 0.9f;

                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.25f, Volume = 0.95f }, NPC.Center);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity *= 0.95f;
                }

                NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.015f, -0.14f, 0.14f), 0.14f);
            }
            else
            {
                NPC.velocity *= 0.93f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.14f);
            }

            if (attackTimer >= 60f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                crossingAimPos = target.Center;
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        int sweepIndex = (int)attackCount - 1;
        bool leftWing = sweepIndex % 2 == 0;
        float windupEndTimer = 20f;
        float swingEndTimer = 40f;
        float restEndTimer = 50f;
        int burstsPerSweep = 14;
        int feathersPerBurst = 5;

        float arcSpan = MathHelper.ToRadians(130f);
        float startAngleOffset = leftWing ? arcSpan * 0.5f : -arcSpan * 0.5f;
        float endAngleOffset = leftWing ? -arcSpan * 0.5f : arcSpan * 0.5f;

        lockFlapPhase = true;
        wingOverrideActive = true;
        NPC.velocity *= 0.92f;

        WingPose activeWingPose;
        if (attackTimer < windupEndTimer)
        {
            crossingAimPos = target.Center;
            activeWingPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(0f, windupEndTimer, attackTimer, true)));
            NPC.rotation = MathHelper.Lerp(NPC.rotation, leftWing ? -0.12f : 0.12f, 0.16f);
        }
        else if (attackTimer <= swingEndTimer)
        {
            bigFlapping = true;

            if (attackTimer == windupEndTimer)
            {
                BodyRecoilOffset.Y = -5f;
                burstGlowAlpha = 0.75f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.1f, Volume = 0.85f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }

            float snap = 1f - MathF.Pow(1f - Utils.GetLerpValue(windupEndTimer, windupEndTimer + 10f, attackTimer, true), 2.5f);
            activeWingPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, leftWing ? 0.14f : -0.14f, 0.18f);

            float swingDuration = swingEndTimer - windupEndTimer;
            Vector2 lockedAim = NPC.DirectionTo(crossingAimPos);
            float progress = (attackTimer - windupEndTimer) / swingDuration;
            float previousProgress = MathF.Max(0f, attackTimer - windupEndTimer - 1f) / swingDuration;

            int startIndex = attackTimer == windupEndTimer ? 0 : (int)(previousProgress * (burstsPerSweep - 1)) + 1;
            int endIndex = (int)(progress * (burstsPerSweep - 1));

            int telegraphType = ModContent.ProjectileType<FreeTelegraph>();
            int featherType = ModContent.ProjectileType<FreeFeather>();

            for (int i = startIndex; i <= endIndex; i++)
            {
                float exactAngle = MathHelper.Lerp(startAngleOffset, endAngleOffset, MathHelper.SmoothStep(0f, 1f, i / (float)(burstsPerSweep - 1)));
                Vector2 exactOffsetDir = lockedAim.RotatedBy(exactAngle);
                Vector2 spawnPos = NPC.Center + exactOffsetDir * 160f;
                Vector2 fireDir = exactOffsetDir.RotatedBy(MathHelper.ToRadians(30f) * (leftWing ? -1f : 1f));

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.25f, Volume = 0.4f }, spawnPos);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, fireDir, telegraphType, 0, 0f, -1, 0f, 2400f, 50f);

                    float fireRot = fireDir.ToRotation();
                    for (int j = 0; j < feathersPerBurst; j++)
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, Vector2.Zero, featherType, ProjectileDamage(28), 0f, -1, fireRot, -1f, 15f + j * 5f);
                }
            }
        }
        else
        {
            activeWingPose = WingPose.BigFlapSlam();
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);
        }

        WingPose steadyPose = WingPose.HoverSteady();
        leftWingOverrideBlend = 1f;
        rightWingOverrideBlend = 1f;

        if (leftWing)
        {
            leftWingOverride = activeWingPose;
            rightWingOverride = WingPose.Lerp(rightWingOverride, steadyPose, 0.22f);
        }
        else
        {
            rightWingOverride = activeWingPose;
            leftWingOverride = WingPose.Lerp(leftWingOverride, steadyPose, 0.22f);
        }

        if (attackTimer >= restEndTimer)
        {
            if (sweepIndex + 1 < sweeps)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    attackCount++;
                    attackTimer = 0f;
                    NPC.netUpdate = true;
                }
            }
            else
            {
                rawPhase = 0.85f;
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    SwitchState(ActionState.Chase);
            }
        }
    }

    public void Screenshot(Player target)
    {
        int volleys = 3;
        int ringCount = ExpertMode ? 10 : 8;
        float ringRadius = 50f;
        float ringSpeed = 12f;
        int hopCount = 4;
        float hopIntervalTimer = 55f;

        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (attackCount == 0f)
        {
            float spawnFrameTimer = 25f;
            float snapTimer = 140f;

            NPC.velocity *= 0.84f;
            if (NPC.velocity.LengthSquared() < 0.04f)
                NPC.velocity = Vector2.Zero;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);

            if (attackTimer == 5f && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.4f, Volume = 0.7f }, GetEyeWorldPosition());

            if (attackTimer == spawnFrameTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), target.Center, Vector2.Zero, ModContent.ProjectileType<ScreenshotFrame>(), 0, 0f, -1, NPC.whoAmI, NPC.target, 0f);
                screenshotFrameIdx = idx < Main.maxProjectiles ? idx : -1;
                NPC.netUpdate = true;
            }

            if (attackTimer >= snapTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (TryGetScreenshotFrame(out Projectile frame))
                {
                    frame.ai[2] = 1f;
                    frame.netUpdate = true;
                    screenshotBoxCenter = frame.Center;
                }
                else
                {
                    screenshotBoxCenter = target.Center;
                }

                screenshotTargetPos = PickScreenshotPosition(target.Center, screenshotBoxCenter);
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (attackCount <= volleys)
        {
            float moveEndTimer = 35f;
            float raiseEndTimer = 60f;
            float slamEndTimer = 70f;
            float stepEndTimer = 85f;

            if (attackTimer < moveEndTimer)
            {
                targetTrailAlpha = 0.65f;
                MoveTowards(screenshotTargetPos, 0.16f, 5f, 34f, 0.18f, stopRadius: 12f);
                NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.12f);
                return;
            }

            bigFlapping = true;
            SetSymmetricWingOverride(EvalFlapPose(attackTimer, moveEndTimer, raiseEndTimer, slamEndTimer, stepEndTimer, WingPose.BigFlapRaise(0f)), 0.18f);

            if (attackTimer >= slamEndTimer && attackTimer <= slamEndTimer + 10f)
                targetTrailAlpha = 0.65f;

            if (attackTimer <= raiseEndTimer)
            {
                NPC.velocity *= 0.88f;
            }
            else if (attackTimer <= slamEndTimer)
            {
                if (attackTimer == slamEndTimer)
                {
                    NPC.velocity = new Vector2(0f, -7.5f);
                    BodyRecoilOffset.Y = -9f;
                    burstGlowAlpha = 1f;

                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.2f, Volume = 0.95f }, NPC.Center);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        int featherType = ModContent.ProjectileType<SeekingFeather>();
                        float baseAngle = Main.rand.NextFloat(MathHelper.TwoPi);

                        for (int i = 0; i < ringCount; i++)
                        {
                            float angle = baseAngle + MathHelper.TwoPi * (i / (float)ringCount);
                            Vector2 dir = angle.ToRotationVector2();
                            Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + dir * ringRadius, dir * ringSpeed, featherType, ProjectileDamage(30), 0f, -1, NPC.target, angle, 0f);
                        }

                        NPC.netUpdate = true;
                    }
                }
                else
                {
                    NPC.velocity *= 0.94f;
                }
            }
            else
            {
                NPC.velocity *= 0.93f;
                NPC.velocity.Y += 0.10f;
            }

            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);

            if (attackTimer >= stepEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (attackCount < volleys)
                {
                    screenshotTargetPos = PickScreenshotPosition(target.Center, screenshotBoxCenter);
                    attackCount++;
                    attackTimer = 0f;
                }
                else
                {
                    rawPhase = 0.85f;
                    attackCount = volleys + 1f;
                    attackTimer = 0f;
                }

                NPC.netUpdate = true;
            }

            return;
        }

        NPC.velocity *= 0.90f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.14f);

        float firstHopTimer = 20f;
        float hopWindowEnd = firstHopTimer + hopCount * hopIntervalTimer;
        float finalLaunchTimer = hopWindowEnd + 25f;
        float unlockCamTimer = finalLaunchTimer + 15f;
        float finishTimer = unlockCamTimer + 15f;

        float hopElapsed = attackTimer - firstHopTimer;
        if (hopElapsed >= 0f && attackTimer < hopWindowEnd && hopElapsed % hopIntervalTimer == 0f)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.35f, Volume = 0.65f }, target.Center);

            TriggerSeekingFeathers(target.Center, false);
        }
        else if (attackTimer == hopWindowEnd)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.5f, Volume = 0.8f }, target.Center);

            TriggerSeekingFeathers(target.Center, true);
        }
        else if (attackTimer == finalLaunchTimer)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.1f, Volume = 0.9f }, target.Center);
        }
        else if (attackTimer == unlockCamTimer)
        {
            ReleaseScreenshotFrame();
        }

        if (attackTimer >= finishTimer && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ReleaseScreenshotFrame();
            SwitchState(ActionState.Chase);
        }
    }

    public void TornadoBlender(Player target)
    {
        float stormDuration = MasterMode ? 1200f : 900f;
        int featherColumns = 6;
        int flapFeatherRows = 20;
        int bgFeatherRows = 16;
        float featherHeightSpan = 3750f;

        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (attackCount == 0f)
        {
            bigFlapping = true;

            if (attackTimer == 1f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                tornadoBaseAngle = Main.rand.NextFloat(MathHelper.TwoPi);
                NPC.netUpdate = true;
            }

            SetSymmetricWingOverride(EvalFlapPose(attackTimer, 0f, 20f, 32f, 50f, WingPose.BigFlapRaise(0f)), 0.18f);

            if (attackTimer >= 25f && attackTimer <= 44f)
                targetTrailAlpha = 0.75f;

            if (attackTimer <= 20f)
            {
                NPC.velocity *= 0.88f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);
            }
            else if (attackTimer == 25f)
            {
                NPC.velocity = new Vector2(MathHelper.Clamp((target.Center.X - NPC.Center.X) * 0.04f, -10f, 10f), -26f);
                BodyRecoilOffset.Y = -12f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.3f, Volume = 1f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SpawnStormFeathers(0, featherColumns, flapFeatherRows, -1, featherHeightSpan);
                    NPC.netUpdate = true;
                }
            }
            else
            {
                NPC.velocity *= 0.88f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.015f, -0.15f, 0.15f), 0.15f);
            }

            if (attackTimer >= 50f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                RaycastData ground = Helpers.QuickRaycast(
                    new Vector2(NPC.Center.X, target.Center.Y),
                    Vector2.UnitY,
                    point =>
                    {
                        Tile tile = Framing.GetTileSafely(point);
                        return tile.IsActuated || Main.tileSolidTop[tile.TileType] || TileID.Sets.Platforms[tile.TileType];
                    },
                    80f
                );

                tornadoCenter = ground.End;
                tornadoPerchY = NPC.Center.Y;
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        Vector2 perchPos = new(tornadoCenter.X, tornadoPerchY);

        if (attackCount <= 5f)
        {
            bigFlapping = true;
            int flap = (int)attackCount;
            int flapTime = 44 - flap * 6;
            int slamTick = flapTime / 2;

            MoveTowards(perchPos, 0.12f, 1f, 16f, 0.14f, stopRadius: 6f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.15f, 0.15f), 0.14f);
            SetSymmetricWingOverride(EvalFlapPose(attackTimer, 0f, flapTime * 0.4f, flapTime * 0.65f, flapTime, WingPose.BigFlapRaise(0f)), 0.25f);

            if (!Main.dedServ)
            {
                for (int i = 0; i < 3; i++)
                {
                    Vector2 gPos = new(tornadoCenter.X + Main.rand.NextFloat(-280f, 280f), tornadoCenter.Y + Main.rand.NextFloat(-16f, 4f));
                    Vector2 gVel = new(Main.rand.NextFloat(-4f, 4f), Main.rand.NextFloat(-2f, -0.4f));
                    Color gCol = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.7f));
                    gCol.A = (byte)Main.rand.Next(80, 140);
                    ParticleSystem.SpawnParticle(ParticleID.Gas, gPos, gVel, gCol, 0.35f + flap * 0.1f, Main.rand.NextFloat(1f, 1.5f), data0: Main.rand.NextFloat(0.03f, 0.06f));
                }
            }

            if ((int)attackTimer == slamTick)
            {
                BodyRecoilOffset.Y = -7f;
                burstGlowAlpha = 0.45f + flap * 0.11f;

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.35f + flap * 0.16f, Volume = 0.85f }, NPC.Center);

                    for (int i = 0; i < 10 + flap * 2; i++)
                    {
                        float dir = Main.rand.NextBool() ? -1f : 1f;
                        Vector2 pos = NPC.Center + new Vector2(dir * Main.rand.NextFloat(55f, 175f), Main.rand.NextFloat(-15f, 55f));
                        Vector2 vel = new(dir * Main.rand.NextFloat(2f, 7f), Main.rand.NextFloat(4f, 11f));
                        Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.75f));
                        col.A = (byte)Main.rand.Next(85, 145);
                        ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, Main.rand.NextFloat(0.55f, 0.9f), Main.rand.NextFloat(1f, 1.6f), data0: Main.rand.NextFloat(0.025f, 0.055f));
                    }

                    for (int i = 0; i < 5 + flap; i++)
                    {
                        Vector2 pos = NPC.Center + new Vector2(Main.rand.NextFloat(-140f, 140f), Main.rand.NextFloat(10f, 55f));
                        Vector2 vel = new(Main.rand.NextFloat(-5f, 5f), Main.rand.NextFloat(10f, 18f));
                        Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.7f));
                        ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, col, 0.85f, Main.rand.NextFloat(0.65f, 1.05f));
                    }
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    SpawnStormFeathers(flap, featherColumns, flapFeatherRows, -1, featherHeightSpan);
            }

            if (attackTimer >= flapTime && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackCount++;
                attackTimer = 0f;

                if (attackCount > 5f)
                {
                    float spinDir = Main.rand.NextBool() ? 1f : -1f;
                    blendnadoIdx = Projectile.NewProjectile(NPC.GetSource_FromAI(), tornadoCenter, Vector2.Zero, ModContent.ProjectileType<Blendnado>(), 0, 0f, -1, NPC.whoAmI, spinDir, 0f);

                    for (int i = 0; i < Main.maxProjectiles; i++)
                    {
                        Projectile proj = Main.projectile[i];
                        if (proj.active && proj.ModProjectile is StormFeather feather && feather.NadoIndex == -1f)
                        {
                            feather.NadoIndex = blendnadoIdx;
                            proj.netUpdate = true;
                        }
                    }
                }

                NPC.netUpdate = true;
            }

            return;
        }

        if (attackCount == 6f)
        {
            bigFlapping = true;
            MoveTowards(perchPos, 0.12f, 1f, 16f, 0.14f, stopRadius: 6f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.15f, 0.15f), 0.14f);

            if (attackTimer == 1f)
            {
                burstGlowAlpha = 1f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.15f, Volume = 0.85f }, NPC.Center);
            }

            if (MasterMode && attackTimer >= 570f && attackTimer < 626f)
            {
                float flipTimer = attackTimer - 570f;
                SetSymmetricWingOverride(EvalFlapPose(flipTimer, 0f, 24f, 34f, 56f, WingPose.BigFlapRaise(0f)), 0.35f);

                if (flipTimer == 30f)
                {
                    BodyRecoilOffset.Y = -12f;
                    burstGlowAlpha = 1f;

                    if (!Main.dedServ)
                    {
                        SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.35f, Volume = 0.9f }, NPC.Center);
                        SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.3f, Volume = 1f }, NPC.Center);

                        for (int i = 0; i < 10; i++)
                        {
                            Vector2 pos = NPC.Center + new Vector2(Main.rand.NextFloat(-160f, 160f), Main.rand.NextFloat(10f, 55f));
                            Vector2 vel = new(Main.rand.NextFloat(-6f, 6f), Main.rand.NextFloat(12f, 20f));
                            Color col = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.7f));
                            ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, col, 0.9f, Main.rand.NextFloat(0.75f, 1.15f));
                        }
                    }

                    if (Main.netMode != NetmodeID.MultiplayerClient && blendnadoIdx >= 0)
                    {
                        Projectile nado = Main.projectile[blendnadoIdx];
                        if (nado.active && nado.ModProjectile is Blendnado blend)
                        {
                            blend.TargetDir = -blend.TargetDir;
                            nado.netUpdate = true;
                        }

                        SpawnStormFeathers(0, 1, bgFeatherRows, blendnadoIdx, featherHeightSpan, true);
                    }
                }
            }
            else
            {
                int cycle = (int)attackTimer % 14;
                int flapNum = (int)attackTimer / 14;
                SetSymmetricWingOverride(EvalFlapPose(cycle, 0f, 6f, 9f, 14f, WingPose.BigFlapRaise(0f)), 0.3f);

                if (cycle == 7)
                {
                    BodyRecoilOffset.Y = -5f;
                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item32 with { Pitch = 0.45f, Volume = 0.65f }, NPC.Center);

                    if (Main.netMode != NetmodeID.MultiplayerClient && blendnadoIdx >= 0)
                    {
                        if (MasterMode && flapNum == 6)
                            SpawnStormFeathers(0, 1, bgFeatherRows, blendnadoIdx, featherHeightSpan, true);
                        else if (ExpertMode && !MasterMode && flapNum == 32)
                            SpawnStormFeathers(0, 1, bgFeatherRows, blendnadoIdx, featherHeightSpan, true);
                    }
                }
            }

            if (attackTimer >= stormDuration && Main.netMode != NetmodeID.MultiplayerClient)
            {
                ReleaseBlendnado();
                attackCount++;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        NPC.velocity *= 0.9f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);

        if (attackTimer >= 35f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            rawPhase = 0.85f;
            SwitchState(ActionState.Chase);
        }
    }

    public void Transition(Player target)
    {
        aiTimer++;
        attackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (!Main.dedServ)
        {
            for (int i = 0; i < beamCount; i++)
            {
                beams[i].Angle += beams[i].Spin;
                beams[i].Timer++;
            }
        }

        if (attackCount == 0f)
        {
            float chargeEndTimer = 110f;
            float t = Utils.GetLerpValue(0f, chargeEndTimer, attackTimer, true);
            explodeCharge = t;
            explodeFade = 1f;

            SetSymmetricWingOverride(WingPose.Lerp(WingPose.WideLanding(HoverTimer), WingPose.BigFlapRaise(1f), t * 0.85f), 0.12f);
            NPC.velocity *= 0.84f;
            NPC.rotation = MathF.Sin(attackTimer * 0.95f) * 0.08f * t;

            if (!Main.dedServ)
            {
                if (attackTimer % 5f == 1f && beamCount < beams.Length)
                {
                    beams[beamCount] = new ExplosionBeam
                    {
                        Angle = Main.rand.NextFloat(MathHelper.TwoPi),
                        Spin = Main.rand.NextFloat(0.002f, 0.005f) * (Main.rand.NextBool() ? 1f : -1f),
                        MaxWidth = Main.rand.NextFloat(28f, 92f),
                        Timer = 0f,
                        Bright = Main.rand.NextBool(3)
                    };
                    beamCount++;
                }

                if (attackTimer % 15f == 0f)
                {
                    SoundEngine.PlaySound(SoundID.Item14 with { Pitch = MathHelper.Lerp(-0.35f, 0.45f, t), Volume = 0.85f }, NPC.Center);
                    burstGlowAlpha = 0.9f;
                    BodyRecoilOffset = Main.rand.NextVector2Circular(10f * t, 10f * t);

                    for (int i = 0; i < 14; i++)
                    {
                        Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 2 == 0 ? DustID.CursedTorch : DustID.Torch, 0f, 0f, 40, default, Main.rand.NextFloat(1.4f, 2.2f));
                        dust.noGravity = true;
                        dust.velocity = Main.rand.NextVector2Circular(9f, 9f);
                    }
                }

                if (Main.rand.NextBool(2))
                {
                    Color gasColor = Color.Lerp(new Color(55, 255, 70), new Color(195, 255, 175), Main.rand.NextFloat());
                    ParticleSystem.SpawnParticle(ParticleID.Gas, NPC.Center + Main.rand.NextVector2Circular(55f, 55f), Main.rand.NextVector2Circular(3.5f, 3.5f), gasColor, 0.9f, Main.rand.NextFloat(0.6f, 0.95f), data0: 0.03f);
                }
            }

            if (attackTimer >= chargeEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        float launchTimer = 5f;
        float spawnFedTimer = 50f;

        SetSymmetricWingOverride(WingPose.BigFlapSlam(), 1f);
        explodeCharge = 1f;
        explodeFade = 1f - Utils.GetLerpValue(launchTimer, spawnFedTimer - 10f, attackTimer, true);
        targetTrailAlpha = 0.85f;

        if (attackTimer == launchTimer)
        {
            NPC.velocity = new Vector2(0f, -34f);
            burstGlowAlpha = 1f;

            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.NPCDeath14 with { Pitch = -0.15f, Volume = 1f }, NPC.Center);

                for (int i = 0; i < 38; i++)
                {
                    Dust dust = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, i % 3 == 0 ? DustID.CursedTorch : DustID.Smoke, 0f, 0f, 40, default, Main.rand.NextFloat(1.6f, 2.6f));
                    dust.noGravity = true;
                    dust.velocity = Main.rand.NextVector2Circular(15f, 15f);
                }
            }

            if (Main.netMode != NetmodeID.MultiplayerClient)
                NPC.netUpdate = true;
        }
        else if (attackTimer > launchTimer)
        {
            NPC.velocity.X *= 0.85f;
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -48f, 0.14f);
        }

        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.2f);

        if (attackTimer >= spawnFedTimer && Main.netMode != NetmodeID.MultiplayerClient)
        {
            Vector2 skySpawn = target.Center + new Vector2(0f, -920f);
            int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)skySpawn.X, (int)skySpawn.Y, ModContent.NPCType<FedBird>());
            if (idx < Main.maxNPCs)
            {
                Main.npc[idx].target = NPC.target;
                Main.npc[idx].netUpdate = true;
            }

            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }

    public void Despawn()
    {
        aiTimer++;
        landingSpreadBlend = 0f;

        if (attackCount == 0f)
        {
            float minCollectTimer = 25f;
            float maxCollectTimer = 300f;
            float searchRangeSq = 1600f * 1600f;
            float pickupRangeSq = 75f * 75f;

            int nearestCoinIdx = -1;
            float nearestDistSq = searchRangeSq;
            bool pickedUpAny = false;

            for (int i = 0; i < Main.maxItems; i++)
            {
                Item item = Main.item[i];
                if (!item.active || item.stack <= 0)
                    continue;

                long coinValue = item.type switch
                {
                    ItemID.CopperCoin => 1L,
                    ItemID.SilverCoin => 100L,
                    ItemID.GoldCoin => 10_000L,
                    ItemID.PlatinumCoin => 1_000_000L,
                    _ => 0L
                };
                if (coinValue <= 0)
                    continue;

                float distSq = Vector2.DistanceSquared(NPC.Center, item.Center);
                if (distSq <= pickupRangeSq || NPC.Hitbox.Intersects(item.Hitbox))
                {
                    pickedUpAny = true;

                    if (!Main.dedServ)
                    {
                        for (int d = 0; d < 4; d++)
                        {
                            Dust dust = Dust.NewDustDirect(item.position, item.width, item.height, DustID.GoldCoin, 0f, 0f, 0, default, 1.1f);
                            dust.noGravity = true;
                            dust.velocity = Main.rand.NextVector2Circular(3f, 3f);
                        }
                    }

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        collectedCopper += coinValue * item.stack;
                        item.TurnToAir();
                        item.active = false;
                        if (Main.netMode == NetmodeID.Server)
                            NetMessage.SendData(MessageID.SyncItem, -1, -1, null, i);
                    }

                    continue;
                }

                if (distSq < nearestDistSq)
                {
                    nearestDistSq = distSq;
                    nearestCoinIdx = i;
                }
            }

            if (pickedUpAny && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Coins, NPC.Center);

            if (nearestCoinIdx != -1)
            {
                Vector2 coinPos = Main.item[nearestCoinIdx].Center;
                UpdateHeadTracking(coinPos);
                MoveTowards(coinPos, 0.14f, 6f, 22f, 0.16f, stopRadius: 0f);
                NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.10f);
            }
            else
            {
                NPC.velocity *= 0.90f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.12f);
                headLookRot = MathHelper.Lerp(headLookRot, 0f, 0.15f);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient && ((nearestCoinIdx == -1 && aiTimer >= minCollectTimer) || aiTimer >= maxCollectTimer))
            {
                attackCount = 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        attackTimer++;
        float raiseEndTimer = 25f;
        float slamEndTimer = 35f;
        float launchTickTimer = 30f;
        float despawnEndTimer = 75f;

        bigFlapping = true;
        SetSymmetricWingOverride(EvalFlapPose(attackTimer, 0f, raiseEndTimer, slamEndTimer, despawnEndTimer, WingPose.BigFlapSlam()), 0.16f);
        headLookRot = MathHelper.Lerp(headLookRot, 0f, 0.18f);

        if (attackTimer >= launchTickTimer)
            targetTrailAlpha = 0.65f;

        if (attackTimer <= raiseEndTimer)
        {
            NPC.velocity *= 0.88f;
        }
        else if (attackTimer <= slamEndTimer)
        {
            if (attackTimer == launchTickTimer)
            {
                NPC.velocity = new Vector2(0f, -24f);
                BodyRecoilOffset.Y = -12f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.3f, Volume = 1f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
        }
        else
        {
            NPC.velocity.X *= 0.90f;
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -36f, 0.08f);
        }

        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.20f);

        if (attackTimer >= despawnEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
        {
            string message = collectedCopper > 0
                ? $"Thank you for your valuable donation of {Main.ValueToCoins(collectedCopper)}!\nThanks to you, sand people of the third world may now receive the next barrage of missiles!"
                : "brokeass...";

            Color textColor = new(165, 255, 145);
            if (Main.netMode == NetmodeID.SinglePlayer)
                Main.NewText(message, textColor);
            else if (Main.netMode == NetmodeID.Server)
                ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), textColor);

            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    private void SwitchState(ActionState next)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        if (AIState == ActionState.Screenshot && next != ActionState.Screenshot)
            ReleaseScreenshotFrame();

        if (AIState == ActionState.TornadoBlender && next != ActionState.TornadoBlender)
            ReleaseBlendnado();

        AIState = next;
        aiTimer = 0f;
        attackTimer = 0f;
        attackCount = 0f;
        if (next == ActionState.Despawn)
            collectedCopper = 0;
        NPC.netUpdate = true;
    }

    private float MoveTowards(Vector2 goal, float responsiveness, float minSpeed, float maxSpeed, float accelLerp, Vector2 inheritVel = default, float stopRadius = 10f)
    {
        Vector2 toGoal = goal - NPC.Center;
        float dist = toGoal.Length();

        Vector2 desiredVel = dist > stopRadius && dist > 0.01f
            ? (toGoal / dist) * MathHelper.Clamp(dist * responsiveness, minSpeed, maxSpeed) + inheritVel
            : inheritVel;

        NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, accelLerp);
        return dist;
    }

    private void HoverMoveTowards(Player target, float speedMultiplier = 1f)
    {
        Vector2 desiredPos = target.Center + new Vector2(MathF.Sin(HoverTimer * 0.025f) * 55f, -400f + MathF.Sin(HoverTimer * 0.03f) * 18f);
        float distT = Utils.GetLerpValue(180f, 900f, Vector2.Distance(NPC.Center, desiredPos), true);

        MoveTowards(
            desiredPos,
            MathHelper.Lerp(0.045f, 0.09f, distT),
            1f,
            MathHelper.Lerp(7.5f, 19f, distT) * speedMultiplier,
            MathHelper.Lerp(0.06f, 0.13f, distT),
            target.velocity * MathHelper.Lerp(0.25f, 0.7f, distT),
            stopRadius: 12f
        );
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.09f);
    }

    private void UpdateHeadTracking(Vector2 targetPos)
    {
        Vector2 toTarget = targetPos - NPC.Center;
        if (MathF.Abs(toTarget.X) > 24f)
            facingRight = toTarget.X > 0f;

        float desiredRot = facingRight
            ? MathF.Atan2(toTarget.Y, toTarget.X)
            : MathF.Atan2(-toTarget.Y, -toTarget.X);
        headLookRot = MathHelper.Lerp(headLookRot, Math.Clamp(desiredRot, -0.25f, 0.25f), 0.20f);
    }

    private static float EvalTwitch(float time, float interval, float seed)
    {
        float shifted = time + seed;
        float slot = MathF.Floor(shifted / interval);
        float frac = (shifted - slot * interval) / interval;
        float hash = MathF.Sin(slot * 127.1f + seed * 311.7f) * 43758.5453f;
        hash -= MathF.Floor(hash);
        if (hash < 0.35f || frac > 0.26f)
            return 0f;

        float signed = ((hash - 0.35f) / 0.65f) * 2f - 1f;
        float env = MathF.Sin(frac / 0.26f * MathHelper.Pi);
        return signed * env * env;
    }

    private Vector2 GetBrokenSpotWorldPosition(int spot, WingPose leftPose, WingPose rightPose)
    {
        Texture2D body = bodyTex.Value;
        float scale = RenderScale;
        Vector2 bodyWorld = GetBodyWorld(leftPose, rightPose, scale);

        return spot switch
        {
            0 => GetNeckWorldPosition(leftPose, rightPose),
            1 => GetWingJointWorldPosition(leftPose, rightPose, 1),
            2 => GetWingJointWorldPosition(leftPose, rightPose, -1),
            3 => bodyWorld + (new Vector2(body.Width * 0.33f, -body.Height * 0.22f) * scale).RotatedBy(NPC.rotation),
            4 => bodyWorld + (new Vector2(-body.Width * 0.33f, -body.Height * 0.22f) * scale).RotatedBy(NPC.rotation),
            5 => bodyWorld + (new Vector2(-body.Width * 0.12f, body.Height * 0.08f) * scale).RotatedBy(NPC.rotation),
            _ => bodyWorld + (new Vector2(body.Width * 0.08f, body.Height * 0.29f) * scale).RotatedBy(NPC.rotation)
        };
    }

    private void UpdateBrokenEffects(WingPose leftPose, WingPose rightPose)
    {
        if (!IsSmoking || AIState == ActionState.Transition)
            return;

        float severity = BrokenSeverity;
        float scale = RenderScale;

        int smokeChance = severity > 0.55f ? 3 : 4;
        if (Main.rand.NextBool(smokeChance))
        {
            Vector2 spot = GetBrokenSpotWorldPosition(Main.rand.Next(7), leftPose, rightPose) + Main.rand.NextVector2Circular(12f, 10f);
            bool darkSmoke = Main.rand.NextBool(3);
            Color gasColor = darkSmoke
                ? Color.Lerp(new Color(42, 52, 46), new Color(82, 98, 86), Main.rand.NextFloat())
                : Color.Lerp(new Color(55, 255, 70), new Color(130, 255, 100), Main.rand.NextFloat());

            ParticleSystem.SpawnParticle(
                ParticleID.Gas,
                spot,
                -Vector2.UnitY.RotatedByRandom(1.25f) * Main.rand.NextFloat(0.7f, 2.1f) + NPC.velocity * 0.2f,
                gasColor,
                darkSmoke ? 0.65f : 0.82f,
                Main.rand.NextFloat(0.45f, 0.80f),
                data0: 0.032f
            );
        }

        if (Main.rand.NextBool(severity > 0.5f ? 4 : 6))
        {
            Vector2 sparkPos = GetBrokenSpotWorldPosition(Main.rand.Next(7), leftPose, rightPose) + Main.rand.NextVector2Circular(7f, 7f);
            int sputterCount = Main.rand.Next(1, 3);
            for (int i = 0; i < sputterCount; i++)
            {
                Vector2 vel = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(5.5f, 12.5f) + new Vector2(0f, -1.8f);
                Color sparkColor = Main.rand.NextBool(3) ? new Color(95, 255, 115) : new Color(255, 225, 110);
                ParticleSystem.SpawnParticle(
                    ParticleID.Streak,
                    sparkPos,
                    vel,
                    sparkColor,
                    1f,
                    Main.rand.NextFloat(0.25f, 0.44f) * scale,
                    data0: Main.rand.NextFloat(6f, 11f),
                    data2: 0.28f
                );
            }
        }

        if (Main.rand.NextBool(Math.Max(14, (int)MathHelper.Lerp(32f, 14f, severity))))
        {
            Vector2 burstPos = GetBrokenSpotWorldPosition(Main.rand.Next(7), leftPose, rightPose);
            int burstStreaks = Main.rand.Next(5, 9) + (severity > 0.5f ? 2 : 0);

            for (int i = 0; i < burstStreaks; i++)
            {
                Vector2 vel = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(6.5f, 15f) + new Vector2(0f, -2.5f);
                Color sparkColor = Main.rand.NextBool(3) ? new Color(95, 255, 115) : new Color(255, 232, 120);
                ParticleSystem.SpawnParticle(
                    ParticleID.Streak,
                    burstPos + Main.rand.NextVector2Circular(5f, 5f),
                    vel,
                    sparkColor,
                    1f,
                    Main.rand.NextFloat(0.30f, 0.52f) * scale,
                    data0: Main.rand.NextFloat(7f, 12f),
                    data2: 0.30f
                );
            }

            for (int i = 0; i < 3; i++)
            {
                Color glowCol = i == 0 ? new Color(255, 250, 195) : new Color(80, 255, 100);
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                    ParticleID.Glowy,
                    burstPos + Main.rand.NextVector2Circular(5f, 5f),
                    Main.rand.NextVector2Circular(2.6f, 2.6f),
                    glowCol,
                    0.95f,
                    Main.rand.NextFloat(0.32f, 0.54f) * scale,
                    data0: 13f,
                    data1: 2f,
                    data2: 7f,
                    data3: 0.88f
                );
            }

            headLookRot = Math.Clamp(headLookRot + Main.rand.NextFloat(0.18f, 0.34f) * (Main.rand.NextBool() ? 1f : -1f), -0.5f, 0.5f);
            BodyRecoilOffset += Main.rand.NextVector2Circular(3.8f, 3.8f);
            if (Main.rand.NextBool(2))
                eyeGlowBlend = MathF.Max(eyeGlowBlend, Main.rand.NextFloat(0.55f, 0.95f));
        }
    }

    private static WingPose EvalFlapPose(float timer, float start, float raiseEnd, float slamEnd, float end, WingPose recoverPose)
    {
        if (timer <= raiseEnd)
            return WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(start, raiseEnd, timer, true)));

        if (timer <= slamEnd)
        {
            float snap = 1f - MathF.Pow(1f - Utils.GetLerpValue(raiseEnd, slamEnd, timer, true), 2.5f);
            return WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);
        }

        return WingPose.Lerp(WingPose.BigFlapSlam(), recoverPose, MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(slamEnd, end, timer, true)));
    }

    private void SetSymmetricWingOverride(WingPose pose, float blendStep)
    {
        lockFlapPhase = true;
        wingOverrideActive = true;
        leftWingOverrideBlend = MathHelper.Min(1f, leftWingOverrideBlend + blendStep);
        rightWingOverrideBlend = MathHelper.Min(1f, rightWingOverrideBlend + blendStep);
        leftWingOverride = pose;
        rightWingOverride = pose;
    }

    private void GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose)
    {
        float phi = rawPhase - 0.24f * (MathF.Cos(rawPhase) - 1f);
        float cosPhi = MathF.Cos(phi);
        float sinPhi = MathF.Sin(phi);
        float forwardT = (1f - cosPhi) * 0.5f;

        WingPose basePose = new(
            MathHelper.ToRadians(12f) + MathHelper.ToRadians(46f) * MathF.Cos(phi + MathHelper.ToRadians(24f)),
            MathHelper.ToRadians(11f) + MathHelper.ToRadians(44f) * MathF.Cos(phi - MathHelper.ToRadians(26f)),
            MathHelper.Lerp(MathHelper.ToRadians(-22f), MathHelper.ToRadians(60f), forwardT),
            MathHelper.Lerp(MathHelper.ToRadians(-50f), MathHelper.ToRadians(122f), forwardT),
            -cosPhi,
            MathF.Max(0f, -sinPhi),
            sinPhi,
            -MathF.Sin(phi - 0.55f) * 10f,
            MathF.Sin(phi - 0.95f),
            MathF.Sin(rawPhase * 0.5f) * 0.03f
        );

        if (landingSpreadBlend > 0.001f)
            basePose = landingSpreadBlend >= 0.999f ? WingPose.WideLanding(HoverTimer) : WingPose.Lerp(basePose, WingPose.WideLanding(HoverTimer), landingSpreadBlend);

        leftPose = leftWingOverrideBlend > 0.001f
            ? (leftWingOverrideBlend >= 0.999f ? leftWingOverride : WingPose.Lerp(basePose, leftWingOverride, leftWingOverrideBlend))
            : basePose;

        rightPose = rightWingOverrideBlend > 0.001f
            ? (rightWingOverrideBlend >= 0.999f ? rightWingOverride : WingPose.Lerp(basePose, rightWingOverride, rightWingOverrideBlend))
            : basePose;

        if (IsSmoking && AIState != ActionState.Transition)
        {
            float amp = 0.65f + 0.65f * BrokenSeverity;
            float droop = MathHelper.ToRadians(4f + 5f * BrokenSeverity);

            float lInnerTwitch = EvalTwitch(HoverTimer, 27f, 3.1f) * 0.22f * amp;
            float lOuterTwitch = EvalTwitch(HoverTimer, 21f, 11.7f) * 0.34f * amp;
            float rInnerTwitch = EvalTwitch(HoverTimer, 23f, 19.4f) * 0.26f * amp;
            float rOuterTwitch = EvalTwitch(HoverTimer, 18f, 29.2f) * 0.38f * amp;
            float tailTwitch = EvalTwitch(HoverTimer, 25f, 41.8f) * 0.22f * amp;

            leftPose.InnerElev += lInnerTwitch;
            leftPose.OuterElev += lOuterTwitch;
            leftPose.InnerSweep += lInnerTwitch * 0.5f;

            rightPose.InnerElev += rInnerTwitch - droop;
            rightPose.OuterElev += rOuterTwitch - droop * 1.25f;
            rightPose.InnerSweep += rInnerTwitch * 0.5f;

            leftPose.TailSway += tailTwitch;
            rightPose.TailSway += tailTwitch;
            leftPose.TailFlop += tailTwitch * 1.2f;
            rightPose.TailFlop += tailTwitch * 1.2f;
        }
    }

    private Vector2 GetBodyWorld(WingPose leftPose, WingPose rightPose, float scale)
    {
        return NPC.Center + BodyRecoilOffset + new Vector2(0f, (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale);
    }

    public Vector2 GetEyeWorldPosition()
    {
        GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose);
        Texture2D body = bodyTex.Value;
        Texture2D head = headTex.Value;
        float scale = RenderScale;
        float bodyBobY = (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale;
        Vector2 bodyWorld = NPC.Center + BodyRecoilOffset + new Vector2(0f, bodyBobY);
        Vector2 headWorld = bodyWorld + new Vector2(0f, -body.Height * 0.39f * scale).RotatedBy(NPC.rotation) + new Vector2(0f, -bodyBobY * 0.35f);
        Vector2 eyeLocal = new Vector2(facingRight ? head.Width * 0.02f : -head.Width * 0.02f, -head.Height * 0.44f) * scale;
        return headWorld + eyeLocal.RotatedBy(NPC.rotation + headLookRot);
    }

    private Vector2 GetNeckWorldPosition(WingPose leftPose, WingPose rightPose)
    {
        float scale = RenderScale;
        return GetBodyWorld(leftPose, rightPose, scale) + new Vector2(0f, -bodyTex.Value.Height * 0.33f * scale).RotatedBy(NPC.rotation);
    }

    private Vector2 GetWingJointWorldPosition(WingPose leftPose, WingPose rightPose, int side = 1)
    {
        WingPose pose = side == -1 ? leftPose : rightPose;
        Texture2D body = bodyTex.Value;
        Texture2D innerWing = innerWingTex.Value;
        float scale = RenderScale;
        Vector2 bodyWorld = GetBodyWorld(leftPose, rightPose, scale);

        float pinch = MathF.Max(0f, pose.Depth);
        Vector2 shoulderWorld = bodyWorld + (new Vector2(side * body.Width * (0.36f - 0.05f * pinch), -body.Height * (0.24f - 0.04f * pinch)) * scale).RotatedBy(NPC.rotation);

        float baseScale = scale * 1.15f * (1f + 0.12f * pose.Depth);
        float innerRot = NPC.rotation - side * pose.InnerElev;
        Vector2 innerScale = new Vector2(MathF.Max(0.28f, MathF.Abs(MathF.Cos(pose.InnerSweep))), 1f - 0.22f * pose.UpFold) * baseScale;
        float foldT = Utils.GetLerpValue(MathHelper.ToRadians(60f), MathHelper.ToRadians(90f), pose.OuterSweep, true);

        return shoulderWorld + new Vector2(
            side * innerWing.Width * MathHelper.Lerp(0.78f, 0.86f, foldT) * innerScale.X,
            -innerWing.Height * 0.02f * innerScale.Y
        ).RotatedBy(innerRot);
    }

    private void TriggerSeekingFeathers(Vector2 targetPos, bool finalShot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int featherType = ModContent.ProjectileType<SeekingFeather>();
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile proj = Main.projectile[i];
            if (proj.active && proj.type == featherType && proj.ModProjectile is SeekingFeather feather)
            {
                if (finalShot)
                    feather.StartFinalShot(targetPos);
                else
                    feather.StartHop(targetPos);
            }
        }
    }

    private Vector2 PickScreenshotPosition(Vector2 playerPos, Vector2 boxCenter)
    {
        float halfW = ScreenshotFrame.BoxWidth * 0.5f - 140f;
        float halfH = ScreenshotFrame.BoxHeight * 0.5f - 120f;

        Vector2 best = boxCenter + new Vector2(0f, -halfH * 0.5f);
        float bestScore = -1f;

        for (int i = 0; i < 20; i++)
        {
            Vector2 candidate = boxCenter + new Vector2(Main.rand.NextFloat(-halfW, halfW), Main.rand.NextFloat(-halfH, halfH));
            float distPlayer = Vector2.Distance(candidate, playerPos);
            float distSelf = Vector2.Distance(candidate, NPC.Center);

            if (distPlayer >= 340f && distSelf >= 320f)
                return candidate;

            float score = MathF.Min(distPlayer, distSelf);
            if (score > bestScore)
            {
                bestScore = score;
                best = candidate;
            }
        }

        return best;
    }

    private bool TryGetScreenshotFrame(out Projectile frame)
    {
        int frameType = ModContent.ProjectileType<ScreenshotFrame>();
        if (screenshotFrameIdx >= 0 && screenshotFrameIdx < Main.maxProjectiles)
        {
            Projectile candidate = Main.projectile[screenshotFrameIdx];
            if (candidate.active && candidate.type == frameType)
            {
                frame = candidate;
                return true;
            }
        }

        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile proj = Main.projectile[i];
            if (proj.active && proj.type == frameType && (int)proj.ai[0] == NPC.whoAmI)
            {
                screenshotFrameIdx = proj.whoAmI;
                frame = proj;
                return true;
            }
        }

        frame = null;
        return false;
    }

    private void ReleaseScreenshotFrame()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        if (TryGetScreenshotFrame(out Projectile frame) && frame.ai[2] < 2f)
        {
            frame.ai[2] = 2f;
            frame.netUpdate = true;
        }

        screenshotFrameIdx = -1;
    }

    private void ReleaseBlendnado()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        if (blendnadoIdx >= 0 && blendnadoIdx < Main.maxProjectiles)
        {
            Projectile nado = Main.projectile[blendnadoIdx];
            if (nado.active && nado.ModProjectile is Blendnado blend && blend.FadeOut == 0f)
            {
                blend.FadeOut = 1f;
                nado.netUpdate = true;
            }
        }

        blendnadoIdx = -1;
    }

    private void SpawnStormFeathers(int col, int totalCols, int rows, int nadoIdx, float heightSpan, bool inBackground = false)
    {
        int type = ModContent.ProjectileType<StormFeather>();
        float baseAngle = tornadoBaseAngle + MathHelper.TwoPi * col / totalCols + Main.rand.NextFloat(-0.15f, 0.15f);
        if (inBackground)
            baseAngle = -MathHelper.PiOver2 + Main.rand.NextFloat(-0.8f, 0.8f);

        float spacing = rows > 1 ? heightSpan / (rows - 1) : 0f;
        int groupSize = inBackground ? 5 : 4;

        for (int start = 0; start < rows; start += groupSize)
        {
            int end = Math.Min(start + groupSize, rows);
            int gap = Main.rand.Next(start, end);

            for (int r = start; r < end; r++)
            {
                if (r == gap)
                    continue;

                int side = Main.rand.NextBool() ? 1 : -1;
                Vector2 spawnPos = NPC.Center + new Vector2(side * Main.rand.NextFloat(80f, 160f), Main.rand.NextFloat(-35f, 45f));
                Vector2 vel = new(side * Main.rand.NextFloat(6f, 12f), Main.rand.NextFloat(-4f, 2f));
                float rowY = -60f - r * spacing + Main.rand.NextFloat(-16f, 16f);
                float angle = baseAngle + Main.rand.NextFloat(-0.08f, 0.08f);

                Projectile proj = Projectile.NewProjectileDirect(NPC.GetSource_FromAI(), spawnPos, vel, type, ProjectileDamage(30), 0f, -1, nadoIdx, angle, rowY);
                if (proj.ModProjectile is StormFeather feather)
                    feather.SetupOrbit(Main.rand.NextFloat(-35f, 35f), Main.rand.NextFloat(-0.25f, 0.25f), inBackground);
            }
        }
    }
    #endregion

    #region Drawing
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose);
        Texture2D glowBall = glowBallTexture.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        float scale = RenderScale;
        float time = Main.GlobalTimeWrappedHourly;
        Color bodyColor = Color.Lerp(drawColor, drawColor.MultiplyRGBA(new Color(100, 125, 114)), screenshotDepthBlend * 0.72f);

        float slowPulse = 0.5f + 0.5f * MathF.Sin(time * 4f);
        float auraIntensity = ((IsSmoking ? 0.34f + 0.14f * BrokenSeverity : 0.18f) + burstGlowAlpha * 0.45f) * MathHelper.Lerp(1f, 0.65f, screenshotDepthBlend);
        float auraScale = (MathHelper.Lerp(1.1f, 1.32f, slowPulse) + burstGlowAlpha * 0.65f) * scale;
        spriteBatch.Draw(glowBall, GetBodyWorld(leftPose, rightPose, scale) - screenPos, null, new Color(55, 255, 75, 0) * auraIntensity, 0f, glowOrigin, auraScale, SpriteEffects.None, 0f);

        if (trailCount > 0 && trailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 0; i--)
            {
                float progress = 1f - (i + 1f) / (trailCount + 1f);
                TrailSnapshot snap = trail[i];
                DrawBird(spriteBatch, screenPos, snap.WorldPos, snap.Rotation, snap.LeftPose, snap.RightPose, snap.HeadRot, snap.FacingRight, scale, bodyColor * (progress * progress * 0.55f * trailAlpha), 0f);
            }
        }

        if (wingBlurCount > 1 && wingBlurAlpha > 0.01f)
        {
            Texture2D body = bodyTex.Value;
            Texture2D innerWing = innerWingTex.Value;
            Texture2D outerWing = outerWingTex.Value;

            for (int i = wingBlurCount - 1; i >= 1; i--)
            {
                WingPose oldLeft = oldLeftWings[i];
                WingPose oldRight = oldRightWings[i];
                float bobY = (oldLeft.BodyBob + oldRight.BodyBob) * 0.5f * scale;
                Vector2 blurPos = oldWingPositions[i] - screenPos + new Vector2(0f, bobY);
                float fade = (1f - i / (float)wingBlurCount) * wingBlurAlpha;
                Color blurCol = bodyColor * (fade * 0.45f);
                Color glowCol = new Color(170, 255, 195, 0) * (fade * 0.25f);

                DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], -1, oldLeft, scale, blurCol, false);
                DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], 1, oldRight, scale, blurCol, false);
                DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], -1, oldLeft, scale, glowCol, false);
                DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], 1, oldRight, scale, glowCol, false);

                if (oldLeft.IsOuterInFront)
                {
                    DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], -1, oldLeft, scale, blurCol, true);
                    DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], -1, oldLeft, scale, glowCol, true);
                }

                if (oldRight.IsOuterInFront)
                {
                    DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], 1, oldRight, scale, blurCol, true);
                    DrawWing(spriteBatch, innerWing, outerWing, body, blurPos, oldWingRotations[i], 1, oldRight, scale, glowCol, true);
                }
            }
        }

        float brokenShake = IsSmoking && AIState != ActionState.Transition ? MathF.Abs(EvalTwitch(HoverTimer, 29f, 53.6f)) * (0.25f + 0.25f * BrokenSeverity) : 0f;
        float shakeStrength = MathF.Max(explodeCharge * explodeFade, brokenShake);
        DrawBird(spriteBatch, screenPos, NPC.Center + BodyRecoilOffset, NPC.rotation, leftPose, rightPose, headLookRot, facingRight, scale, bodyColor, shakeStrength);

        if (IsSmoking && AIState != ActionState.Transition)
        {
            float severity = BrokenSeverity;
            int[] leakSpots = [0, 1, 4, 6];
            for (int i = 0; i < leakSpots.Length; i++)
            {
                if (i >= 2 && severity < 0.25f * (i - 1))
                    continue;

                float flicker = 0.5f + 0.5f * MathF.Sin(time * (7.5f + i * 2.3f) + i * 1.9f);
                float sputter = MathF.Sin(time * (23f + i * 5f)) > 0.75f ? 1.35f : 1f;
                float sizeMult = i == 0 ? 1f : (i == 1 ? 0.85f : 0.70f);
                Vector2 spotScreen = GetBrokenSpotWorldPosition(leakSpots[i], leftPose, rightPose) - screenPos;

                Color leakOuter = new Color(55, 255, 70, 0) * (MathHelper.Lerp(0.24f, 0.56f, flicker) * sputter);
                Color leakCore = new Color(210, 255, 200, 0) * (MathHelper.Lerp(0.14f, 0.38f, flicker) * sputter);

                spriteBatch.Draw(glowBall, spotScreen, null, leakOuter, 0f, glowOrigin, MathHelper.Lerp(0.24f, 0.38f, flicker) * sizeMult * scale, SpriteEffects.None, 0f);
                spriteBatch.Draw(glowBall, spotScreen, null, leakCore, 0f, glowOrigin, 0.14f * sizeMult * scale, SpriteEffects.None, 0f);
            }
        }

        if (eyeGlowBlend > 0.01f)
        {
            Vector2 eyeScreen = GetEyeWorldPosition() - screenPos;
            float eyePulse = 0.5f + 0.5f * MathF.Sin(time * 16f);

            spriteBatch.Draw(glowBall, eyeScreen, null, new Color(60, 255, 80, 0) * (0.85f * eyeGlowBlend), 0f, glowOrigin, MathHelper.Lerp(0.32f, 0.48f, eyePulse) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, eyeScreen, null, new Color(230, 255, 230, 0) * (0.95f * eyeGlowBlend), 0f, glowOrigin, 0.16f * scale, SpriteEffects.None, 0f);

            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tear.Size() * 0.5f;
            float glintScale = MathHelper.Lerp(0.6f, 1.15f, eyeGlowBlend) * scale;
            float rotA = NPC.rotation + headLookRot + MathHelper.PiOver4;
            float rotB = NPC.rotation + headLookRot - MathHelper.PiOver4;

            spriteBatch.Draw(tear, eyeScreen, null, new Color(75, 255, 90, 0) * eyeGlowBlend, rotA, tearOrigin, new Vector2(0.16f, 0.56f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(75, 255, 90, 0) * eyeGlowBlend, rotB, tearOrigin, new Vector2(0.16f, 0.56f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(235, 255, 230, 0) * eyeGlowBlend, rotA, tearOrigin, new Vector2(0.08f, 0.34f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(235, 255, 230, 0) * eyeGlowBlend, rotB, tearOrigin, new Vector2(0.08f, 0.34f) * glintScale, SpriteEffects.None, 0f);
        }

        if (explodeCharge > 0.01f && explodeFade > 0.01f)
        {
            Vector2 worldOrigin = NPC.Center + BodyRecoilOffset;

            if (beamCount > 0)
            {
                spriteBatch.End();

                MiscShaderData shader = GameShaders.Misc["LightDisc"];
                shader.UseSaturation(-2.8f);
                shader.UseOpacity(3.5f);
                shader.Apply();

                for (int i = 0; i < beamCount; i++)
                {
                    ExplosionBeam beam = beams[i];
                    float grow = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(beam.Timer / 18f, 0f, 1f));
                    if (grow <= 0.01f)
                        continue;

                    Vector2 dir = beam.Angle.ToRotationVector2();
                    float length = MathHelper.Lerp(260f, 1650f, grow);
                    float endHalfWidth = beam.MaxWidth * grow;
                    float rayAlpha = (beam.Bright ? 0.92f : 0.48f) * grow * explodeFade;
                    Color rayColor = beam.Bright ? new Color(248, 255, 248, 0) : new Color(185, 225, 195, 0);

                    for (int p = 0; p < 4; p++)
                    {
                        beamPositions[p] = worldOrigin + dir * (length * (p / 3f));
                        beamRotations[p] = beam.Angle;
                    }

                    beamStrip.PrepareStripWithProceduralPadding(
                        beamPositions,
                        beamRotations,
                        progress => rayColor * (rayAlpha * MathHelper.Lerp(1f, 0.55f, progress)),
                        progress => MathHelper.Lerp(2.5f, endHalfWidth, progress),
                        -screenPos,
                        true
                    );
                    beamStrip.DrawTrail();
                }

                Main.pixelShader.CurrentTechnique.Passes[0].Apply();
                spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
            }

            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 originScreen = worldOrigin - screenPos;
            Vector2 tearOrigin = tear.Size() * 0.5f;
            float corePower = explodeCharge * explodeFade;

            spriteBatch.Draw(glowBall, originScreen, null, new Color(145, 255, 155, 0) * (0.75f * corePower), 0f, glowOrigin, MathHelper.Lerp(0.6f, 2.8f, explodeCharge) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, originScreen, null, new Color(255, 255, 255, 0) * (0.95f * corePower), 0f, glowOrigin, MathHelper.Lerp(0.35f, 1.5f, explodeCharge) * scale, SpriteEffects.None, 0f);

            float starScale = MathHelper.Lerp(0.8f, 2.4f, explodeCharge) * scale;
            spriteBatch.Draw(tear, originScreen, null, new Color(255, 255, 255, 0) * corePower, time * 1.4f, tearOrigin, new Vector2(0.35f, 2.2f) * starScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, originScreen, null, new Color(255, 255, 255, 0) * corePower, time * 1.4f + MathHelper.PiOver2, tearOrigin, new Vector2(0.35f, 2.2f) * starScale, SpriteEffects.None, 0f);
        }

        return false;
    }

    private static void DrawBird(
        SpriteBatch spriteBatch,
        Vector2 screenPos,
        Vector2 worldPos,
        float bodyRot,
        WingPose leftPose,
        WingPose rightPose,
        float headRot,
        bool isFacingRight,
        float scale,
        Color drawColor,
        float shakeStrength)
    {
        Texture2D body = bodyTex.Value;
        Texture2D head = headTex.Value;
        Texture2D innerWing = innerWingTex.Value;
        Texture2D outerWing = outerWingTex.Value;
        Texture2D tail = tailTex.Value;

        float time = Main.GlobalTimeWrappedHourly;
        Vector2 shake = shakeStrength > 0.01f
            ? new Vector2(MathF.Sin(time * 82f), MathF.Cos(time * 67f)) * (4.5f * shakeStrength * scale)
            : Vector2.Zero;

        float bodyBobY = (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale;
        float tailFlop = (leftPose.TailFlop + rightPose.TailFlop) * 0.5f;
        float tailSway = (leftPose.TailSway + rightPose.TailSway) * 0.5f;
        float downVel = (leftPose.DownVel + rightPose.DownVel) * 0.5f;

        Vector2 bodyPos = worldPos - screenPos + new Vector2(0f, bodyBobY) + shake;

        Vector2 tailOffset = new Vector2(0f, (body.Height * 0.34f + tailFlop * 4.5f) * scale).RotatedBy(bodyRot);
        Vector2 tailScale = new Vector2(1f + MathF.Max(0f, downVel) * 0.08f, 1f - tailFlop * 0.13f) * scale;
        spriteBatch.Draw(tail, bodyPos + tailOffset, null, drawColor, bodyRot + tailSway, new Vector2(tail.Width * 0.5f, tail.Height * 0.12f), tailScale, SpriteEffects.None, 0f);

        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, leftPose, scale, drawColor, false);
        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, rightPose, scale, drawColor, false);

        spriteBatch.Draw(body, bodyPos, null, drawColor, bodyRot, body.Size() * 0.5f, scale, SpriteEffects.None, 0f);

        if (leftPose.IsOuterInFront)
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, leftPose, scale, drawColor, true);

        if (rightPose.IsOuterInFront)
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, rightPose, scale, drawColor, true);

        Vector2 headPos = bodyPos + new Vector2(0f, -body.Height * 0.39f * scale).RotatedBy(bodyRot) + new Vector2(0f, -bodyBobY * 0.35f);
        Vector2 headOrigin = new(isFacingRight ? head.Width * 0.42f : head.Width * 0.58f, head.Height * 0.78f);
        SpriteEffects headFx = isFacingRight ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        spriteBatch.Draw(head, headPos, null, drawColor, bodyRot + headRot, headOrigin, scale, headFx, 0f);
    }

    private static void DrawWing(
        SpriteBatch spriteBatch,
        Texture2D innerWing,
        Texture2D outerWing,
        Texture2D body,
        Vector2 bodyPos,
        float bodyRot,
        int side,
        WingPose pose,
        float scale,
        Color drawColor,
        bool frontPass)
    {
        float cosInner = MathF.Cos(pose.InnerSweep);
        float cosOuter = MathF.Cos(pose.OuterSweep);
        bool curledInward = cosOuter < 0f;

        if (frontPass && !curledInward)
            return;

        float baseScale = scale * 1.15f * (1f + 0.12f * pose.Depth);
        float chordY = 1f - 0.22f * pose.UpFold;

        float pinch = MathF.Max(0f, pose.Depth);
        Vector2 shoulderPos = bodyPos + (new Vector2(
            side * body.Width * (0.36f - 0.05f * pinch),
            -body.Height * (0.24f - 0.04f * pinch)
        ) * scale).RotatedBy(bodyRot);

        bool innerFlip = side == 1;
        int innerDir = innerFlip ? 1 : -1;
        float innerRot = bodyRot - innerDir * pose.InnerElev;
        Vector2 innerScale = new Vector2(MathF.Max(0.28f, MathF.Abs(cosInner)), chordY) * baseScale;
        Vector2 innerOrigin = new(innerFlip ? innerWing.Width * 0.12f : innerWing.Width * 0.88f, innerWing.Height * 0.18f);

        float foldT = Utils.GetLerpValue(MathHelper.ToRadians(60f), MathHelper.ToRadians(90f), pose.OuterSweep, true);
        Vector2 wristPos = shoulderPos + new Vector2(
            innerDir * innerWing.Width * MathHelper.Lerp(0.78f, 0.86f, foldT) * innerScale.X,
            -innerWing.Height * 0.02f * innerScale.Y
        ).RotatedBy(innerRot);

        bool outerFlip = (side == 1) ^ curledInward;
        int outerDir = outerFlip ? 1 : -1;
        float outerRot = bodyRot - outerDir * pose.OuterElev;
        Vector2 outerScale = new Vector2(MathF.Max(0.06f, MathF.Abs(cosOuter)), chordY * 0.96f) * baseScale;
        float outerOriginXRatio = MathHelper.Lerp(0.86f, 0.98f, foldT);
        Vector2 outerOrigin = new(outerWing.Width * (outerFlip ? 1f - outerOriginXRatio : outerOriginXRatio), outerWing.Height * 0.24f);

        Color depthTint = Color.Lerp(Color.White, new Color(130, 120, 165), MathHelper.Clamp(-pose.Depth, 0f, 1f));
        Color innerColor = drawColor.MultiplyRGBA(depthTint);
        Color outerColor = drawColor.MultiplyRGBA(curledInward ? Color.Lerp(depthTint, new Color(225, 215, 235), 0.35f) : depthTint);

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
    #endregion
}