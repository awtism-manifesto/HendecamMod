using HendecamMod.Common.Systems;
using HendecamMod.Common.Systems.Particles;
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
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace HendecamMod.Content.NPCs.Bosses;

[AutoloadBossHead]
public class FreeestBird : ModNPC
{
    private static readonly Asset<Texture2D> bodyTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBird_Body");
    private static readonly Asset<Texture2D> headTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBird_Head");
    private static readonly Asset<Texture2D> innerWingTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBird_InnerWing");
    private static readonly Asset<Texture2D> outerWingTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBird_OuterWing");
    private static readonly Asset<Texture2D> tailTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBird_Tail");
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public enum ActionState
    {
        Intro,
        Chase,
        BigFlap,
        FeatherChomp,
        FeatherCrossing,
        Screenshot,
        Despawn
    }

    public ActionState AIState
    {
        get => (ActionState)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }

    public ref float aiTimer => ref NPC.ai[1];
    public ref float AttackTimer => ref NPC.ai[2];
    public ref float AttackStep => ref NPC.ai[3];

    public float HoverTimer;
    public Vector2 BodyRecoilOffset;

    private int attackCycle;
    private int screenshotFrameIdx = -1;
    private long collectedCopper;
    private float rawPhase = 0.85f;
    private float landingSpreadBlend = 1f;
    private float leftWingOverrideBlend;
    private float rightWingOverrideBlend;
    private float eyeGlowBlend;
    private float burstGlowAlpha;
    private float screenshotDepthBlend;
    private WingPose leftWingOverride;
    private WingPose rightWingOverride;
    private Vector2 crossingAimPos;
    private Vector2 screenshotBoxCenter;
    private Vector2 screenshotTargetPos;
    private float headLookRot;
    private bool facingRight;
    private bool hasReachedPlayer;

    private bool fastFlapping;
    private bool lockFlapPhase;
    private bool wingOverrideActive;
    private float targetTrailAlpha;

    private readonly TrailSnapshot[] trail = new TrailSnapshot[10];
    private int trailCount;
    private float trailAlpha;

    private bool IsSmoking => NPC.life <= NPC.lifeMax * 0.75f;

    private readonly record struct WingPose(
        float InnerElev,
        float OuterElev,
        float InnerSweep,
        float OuterSweep,
        float Depth,
        float UpFold,
        float DownVel,
        float BodyBob,
        float TailFlop,
        float TailSway)
    {
        public bool IsOuterInFront => MathF.Cos(OuterSweep) < 0f;

        public static WingPose FromFlapPhase(float rawPhase)
        {
            float phi = rawPhase - 0.24f * (MathF.Cos(rawPhase) - 1f);
            float cosPhi = MathF.Cos(phi);
            float sinPhi = MathF.Sin(phi);
            float forwardT = (1f - cosPhi) * 0.5f;

            return new WingPose(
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

        public static WingPose HoverSteady() => new(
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

        public static WingPose BigFlapRaise(float t) => new(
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

        public static WingPose BigFlapSlam() => new(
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

        public static WingPose Lerp(in WingPose a, in WingPose b, float t) => new(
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

    private readonly record struct TrailSnapshot(
        Vector2 WorldPos,
        float Rotation,
        WingPose LeftPose,
        WingPose RightPose,
        float HeadRot,
        bool FacingRight);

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
        NPC.lifeMax = 8000;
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

    public override void OnKill()
    {
        ReleaseScreenshotFrame();

        if (!BossDownedSystem.downedFreeestBird)
            BossDownedSystem.downedFreeestBird = true;
    }

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.lifeMax = (int)(NPC.lifeMax * 0.7f * balance * bossAdjustment);
        NPC.damage = (int)(NPC.damage * 0.75f);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return AIState is not (ActionState.Intro or ActionState.Screenshot or ActionState.Despawn);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(new BitsByte(hasReachedPlayer));
        writer.Write((byte)attackCycle);
        writer.Write((short)screenshotFrameIdx);
        writer.Write(HoverTimer);
        writer.WriteVector2(crossingAimPos);
        writer.WriteVector2(screenshotBoxCenter);
        writer.WriteVector2(screenshotTargetPos);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        hasReachedPlayer = flags[0];
        attackCycle = reader.ReadByte();
        screenshotFrameIdx = reader.ReadInt16();
        HoverTimer = reader.ReadSingle();
        crossingAimPos = reader.ReadVector2();
        screenshotBoxCenter = reader.ReadVector2();
        screenshotTargetPos = reader.ReadVector2();
    }

    public override void OnSpawn(IEntitySource source)
    {
        AIState = ActionState.Intro;
        aiTimer = 0f;
        AttackTimer = 0f;
        AttackStep = 0f;
        HoverTimer = 0f;
        attackCycle = 0;
        screenshotFrameIdx = -1;
        collectedCopper = 0;
        hasReachedPlayer = false;
        trailCount = 0;
        trailAlpha = 1f;
        rawPhase = 0.85f;
        landingSpreadBlend = 1f;
        leftWingOverrideBlend = 0f;
        rightWingOverrideBlend = 0f;
        eyeGlowBlend = 0f;
        burstGlowAlpha = 0f;
        screenshotDepthBlend = 0f;

        NPC.TargetClosest(true);
        if (NPC.HasValidTarget)
        {
            Player player = Main.player[NPC.target];
            facingRight = player.Center.X >= NPC.Center.X;
            crossingAimPos = player.Center;
            screenshotBoxCenter = player.Center;
            screenshotTargetPos = NPC.Center;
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
        fastFlapping = false;
        lockFlapPhase = false;
        wingOverrideActive = false;
        targetTrailAlpha = 0f;

        NPC.dontTakeDamage = AIState is ActionState.Intro or ActionState.Despawn;

        if (AIState == ActionState.Despawn)
        {
            Despawn();
        }
        else if (EnsureValidTarget(out Player player))
        {
            UpdateHeadTracking(player.Center);

            switch (AIState)
            {
                case ActionState.Intro: Intro(player); break;
                case ActionState.Chase: Chase(player); break;
                case ActionState.BigFlap: BigFlap(player); break;
                case ActionState.FeatherChomp: FeatherChomp(player); break;
                case ActionState.FeatherCrossing: FeatherCrossing(player); break;
                case ActionState.Screenshot: Screenshot(player); break;
            }
        }

        UpdateAnimations();
        SpawnRadioactiveSmoke();
    }

    private bool EnsureValidTarget(out Player player)
    {
        player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;
        NPC.timeLeft = Math.Max(NPC.timeLeft, 600);

        if (Main.netMode == NetmodeID.MultiplayerClient)
            return player != null && player.active && !player.dead;

        bool IsInvalid(Player p) => p == null || !p.active || p.dead || (hasReachedPlayer && Vector2.Distance(NPC.Center, p.Center) > 4000f);

        if (IsInvalid(player))
        {
            int previousTarget = NPC.target;
            NPC.TargetClosest(false);
            player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;

            if (IsInvalid(player))
            {
                ReleaseScreenshotFrame();
                SwitchState(ActionState.Despawn);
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

        return true;
    }

    protected void SwitchState(ActionState next, bool resetAttackStep = true)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        if (AIState == ActionState.Screenshot && next != ActionState.Screenshot)
            ReleaseScreenshotFrame();

        AIState = next;
        aiTimer = 0f;
        AttackTimer = 0f;
        if (resetAttackStep)
            AttackStep = 0f;
        if (next == ActionState.Despawn)
            collectedCopper = 0;
        NPC.netUpdate = true;
    }

    #region States
    private void Intro(Player target)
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
            float blendT = Utils.GetLerpValue(65f, 95f, aiTimer, true);
            landingSpreadBlend = 1f - MathHelper.SmoothStep(0f, 1f, blendT);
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

    private void Chase(Player target)
    {
        aiTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, 1f);

        if (aiTimer >= 135f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ActionState nextAttack = (attackCycle % 4) switch
            {
                0 => ActionState.BigFlap,
                1 => ActionState.FeatherChomp,
                2 => ActionState.FeatherCrossing,
                _ => ActionState.Screenshot
            };
            attackCycle++;
            SwitchState(nextAttack);
        }
    }

    private void BigFlap(Player target)
    {
        int bigFlapCount = 4;

        aiTimer++;
        AttackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (AttackStep == 0f)
        {
            Vector2 overheadPos = target.Center + new Vector2(0f, -380f);
            MoveTowards(overheadPos, 0.10f, 3f, 22f, 0.14f, target.velocity * 0.55f, stopRadius: 10f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.10f);

            bool aligned = MathF.Abs(NPC.Center.X - overheadPos.X) <= 44f
                && MathF.Abs(NPC.Center.Y - overheadPos.Y) <= 56f;

            if (Main.netMode != NetmodeID.MultiplayerClient && ((AttackTimer >= 15f && aligned) || AttackTimer >= 55f))
            {
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        lockFlapPhase = true;
        wingOverrideActive = true;
        leftWingOverrideBlend = MathHelper.Min(1f, leftWingOverrideBlend + 0.16f);
        rightWingOverrideBlend = MathHelper.Min(1f, rightWingOverrideBlend + 0.16f);

        if (AttackTimer >= 30f && AttackTimer <= 45f)
            targetTrailAlpha = 0.65f;

        WingPose flapPose;
        if (AttackTimer <= 25f)
        {
            float t = Utils.GetLerpValue(0f, 25f, AttackTimer, true);
            flapPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, t));
            NPC.velocity *= 0.90f;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);
        }
        else if (AttackTimer <= 35f)
        {
            float t = Utils.GetLerpValue(25f, 35f, AttackTimer, true);
            float snap = 1f - MathF.Pow(1f - t, 2.5f);
            flapPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);

            if (AttackTimer == 30f)
            {
                NPC.velocity = new Vector2(0f, -9f);
                BodyRecoilOffset.Y = -10f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.25f, Volume = 0.95f }, NPC.Center);

                FireBigFlapFeathers();

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
            else
            {
                NPC.velocity *= 0.95f;
            }

            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.15f);
        }
        else
        {
            float t = Utils.GetLerpValue(35f, 55f, AttackTimer, true);
            flapPose = WingPose.Lerp(WingPose.BigFlapSlam(), WingPose.BigFlapRaise(0f), MathHelper.SmoothStep(0f, 1f, t));
            NPC.velocity *= 0.94f;
            NPC.velocity.Y += 0.12f;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.12f);
        }

        leftWingOverride = flapPose;
        rightWingOverride = flapPose;

        if (AttackTimer >= 55f)
        {
            if (AttackStep < bigFlapCount)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    AttackStep++;
                    AttackTimer = 0f;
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

    private void FeatherChomp(Player target)
    {
        int chompSets = 6;
        int chompDelayTimer = 60;

        aiTimer++;
        fastFlapping = AttackStep < chompSets;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.08f);
        HoverMoveTowards(target, fastFlapping ? 0.75f : 0.95f);

        if (AttackStep < chompSets)
        {
            AttackTimer++;

            if (AttackTimer == 10f)
            {
                BodyRecoilOffset.Y = -6f;
                burstGlowAlpha = 0.65f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = 0.15f, Volume = 0.75f }, NPC.Center);

                SpawnMawSet((int)AttackStep);
            }

            if (AttackTimer >= chompDelayTimer)
            {
                AttackTimer = 0f;
                AttackStep++;

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
        }
        else if (aiTimer >= chompSets * chompDelayTimer + 125f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            SwitchState(ActionState.Chase);
        }
    }

    private void FeatherCrossing(Player target)
    {
        int sweeps = 6;
        float hoverHeight = 400f;

        aiTimer++;
        AttackTimer++;
        lockFlapPhase = true;
        wingOverrideActive = true;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (AttackStep == 0f)
        {
            float raiseEndTimer = 20f;
            float slamEndTimer = 40f;
            float prepEndTimer = 60f;

            leftWingOverrideBlend = MathHelper.Min(1f, leftWingOverrideBlend + 0.16f);
            rightWingOverrideBlend = MathHelper.Min(1f, rightWingOverrideBlend + 0.16f);

            if (AttackTimer >= 25f && AttackTimer <= 40f)
                targetTrailAlpha = 0.65f;

            WingPose prepPose;
            if (AttackTimer <= raiseEndTimer)
            {
                float t = Utils.GetLerpValue(0f, raiseEndTimer, AttackTimer, true);
                prepPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, t));
                NPC.velocity = Vector2.Lerp(NPC.velocity, new Vector2(0f, 1.5f), 0.08f);
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);
            }
            else if (AttackTimer <= slamEndTimer)
            {
                float t = Utils.GetLerpValue(raiseEndTimer, slamEndTimer, AttackTimer, true);
                float snap = 1f - MathF.Pow(1f - t, 2.5f);
                prepPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);

                if (AttackTimer == 25f)
                {
                    Vector2 toHover = (target.Center - new Vector2(0f, hoverHeight)) - NPC.Center;
                    float vx = MathHelper.Clamp(toHover.X * 0.06f, -12f, 12f);
                    float vy = MathHelper.Clamp(toHover.Y * 0.075f - 4f, -15f, -7f);
                    NPC.velocity = new Vector2(vx, vy);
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
                float t = Utils.GetLerpValue(slamEndTimer, prepEndTimer, AttackTimer, true);
                prepPose = WingPose.Lerp(WingPose.BigFlapSlam(), WingPose.HoverSteady(), MathHelper.SmoothStep(0f, 1f, t));
                NPC.velocity *= 0.93f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.14f);
            }

            leftWingOverride = prepPose;
            rightWingOverride = prepPose;

            if (AttackTimer >= prepEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                crossingAimPos = target.Center;
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        int sweepIndex = (int)AttackStep - 1;
        bool leftWing = sweepIndex % 2 == 0;
        float windupEndTimer = 20f;
        float swingEndTimer = 40f;
        float restEndTimer = 50f;
        int burstsPerSweep = 14;
        int feathersPerBurst = 5;

        float arcSpan = MathHelper.ToRadians(130f);
        float startAngleOffset = leftWing ? arcSpan * 0.5f : -arcSpan * 0.5f;
        float endAngleOffset = leftWing ? -arcSpan * 0.5f : arcSpan * 0.5f;

        NPC.velocity *= 0.92f;

        WingPose activeWingPose;
        if (AttackTimer < windupEndTimer)
        {
            crossingAimPos = target.Center;
            float t = Utils.GetLerpValue(0f, windupEndTimer, AttackTimer, true);
            activeWingPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, t));
            NPC.rotation = MathHelper.Lerp(NPC.rotation, leftWing ? -0.12f : 0.12f, 0.16f);
        }
        else if (AttackTimer <= swingEndTimer)
        {
            if (AttackTimer == windupEndTimer)
            {
                BodyRecoilOffset.Y = -5f;
                burstGlowAlpha = 0.75f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.1f, Volume = 0.85f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }

            float slamT = Utils.GetLerpValue(windupEndTimer, windupEndTimer + 10f, AttackTimer, true);
            float snap = 1f - MathF.Pow(1f - slamT, 2.5f);
            activeWingPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, leftWing ? 0.14f : -0.14f, 0.18f);

            float swingDuration = swingEndTimer - windupEndTimer;
            Vector2 lockedAim = NPC.DirectionTo(crossingAimPos);
            float progress = (AttackTimer - windupEndTimer) / swingDuration;
            float previousProgress = MathF.Max(0f, AttackTimer - windupEndTimer - 1f) / swingDuration;

            int startIndex = AttackTimer == windupEndTimer ? 0 : (int)(previousProgress * (burstsPerSweep - 1)) + 1;
            int endIndex = (int)(progress * (burstsPerSweep - 1));

            int telegraphType = ModContent.ProjectileType<FreeTelegraph>();
            int featherType = ModContent.ProjectileType<FreeFeather>();

            for (int i = startIndex; i <= endIndex; i++)
            {
                float exactLerp = i / (float)(burstsPerSweep - 1);
                float exactAngle = MathHelper.Lerp(startAngleOffset, endAngleOffset, MathHelper.SmoothStep(0f, 1f, exactLerp));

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

        if (AttackTimer >= restEndTimer)
        {
            if (sweepIndex + 1 < sweeps)
            {
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    AttackStep++;
                    AttackTimer = 0f;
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

    private void Screenshot(Player target)
    {
        int volleys = 6;
        int ringCount = Main.expertMode ? 10 : 8;
        float ringRadius = 50f;
        float ringSpeed = 12f;
        int hopCount = 4;
        float hopIntervalTimer = 55f;

        aiTimer++;
        AttackTimer++;
        landingSpreadBlend = MathHelper.Max(0f, landingSpreadBlend - 0.1f);

        if (AttackStep == 0f)
        {
            float spawnFrameTimer = 25f;
            float snapTimer = 85f;

            NPC.velocity *= 0.84f;
            if (NPC.velocity.LengthSquared() < 0.04f)
                NPC.velocity = Vector2.Zero;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);

            if (AttackTimer == 5f && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.4f, Volume = 0.7f }, GetEyeWorldPosition());

            if (AttackTimer == spawnFrameTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int idx = Projectile.NewProjectile(
                    NPC.GetSource_FromAI(),
                    target.Center,
                    Vector2.Zero,
                    ModContent.ProjectileType<ScreenshotFrame>(),
                    0,
                    0f,
                    -1,
                    NPC.whoAmI,
                    NPC.target,
                    0f
                );

                screenshotFrameIdx = idx < Main.maxProjectiles ? idx : -1;
                NPC.netUpdate = true;
            }

            if (AttackTimer >= snapTimer && Main.netMode != NetmodeID.MultiplayerClient)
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
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (AttackStep <= volleys)
        {
            float moveEndTimer = 35f;
            float raiseEndTimer = 60f;
            float slamEndTimer = 70f;
            float fireTimer = 70f;
            float stepEndTimer = 85f;

            if (AttackTimer < moveEndTimer)
            {
                targetTrailAlpha = 0.65f;
                MoveTowards(screenshotTargetPos, 0.16f, 5f, 34f, 0.18f, stopRadius: 12f);
                NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.02f, -0.22f, 0.22f), 0.12f);
                return;
            }

            lockFlapPhase = true;
            wingOverrideActive = true;
            leftWingOverrideBlend = MathHelper.Min(1f, leftWingOverrideBlend + 0.18f);
            rightWingOverrideBlend = MathHelper.Min(1f, rightWingOverrideBlend + 0.18f);

            if (AttackTimer >= fireTimer && AttackTimer <= fireTimer + 10f)
                targetTrailAlpha = 0.65f;

            WingPose flapPose;
            if (AttackTimer <= raiseEndTimer)
            {
                float t = Utils.GetLerpValue(moveEndTimer, raiseEndTimer, AttackTimer, true);
                flapPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, t));
                NPC.velocity *= 0.88f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.18f);
            }
            else if (AttackTimer <= slamEndTimer)
            {
                float t = Utils.GetLerpValue(raiseEndTimer, slamEndTimer, AttackTimer, true);
                float snap = 1f - MathF.Pow(1f - t, 2.5f);
                flapPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);

                if (AttackTimer == fireTimer)
                {
                    NPC.velocity = new Vector2(0f, -7.5f);
                    BodyRecoilOffset.Y = -9f;
                    burstGlowAlpha = 1f;

                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.2f, Volume = 0.95f }, NPC.Center);

                    SpawnSeekingRing(ringCount, ringRadius, ringSpeed);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity *= 0.94f;
                }

                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.16f);
            }
            else
            {
                float t = Utils.GetLerpValue(slamEndTimer, stepEndTimer, AttackTimer, true);
                flapPose = WingPose.Lerp(WingPose.BigFlapSlam(), WingPose.BigFlapRaise(0f), MathHelper.SmoothStep(0f, 1f, t));
                NPC.velocity *= 0.93f;
                NPC.velocity.Y += 0.10f;
                NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.14f);
            }

            leftWingOverride = flapPose;
            rightWingOverride = flapPose;

            if (AttackTimer >= stepEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                if (AttackStep < volleys)
                {
                    screenshotTargetPos = PickScreenshotPosition(target.Center, screenshotBoxCenter);
                    AttackStep++;
                    AttackTimer = 0f;
                }
                else
                {
                    rawPhase = 0.85f;
                    AttackStep = volleys + 1f;
                    AttackTimer = 0f;
                }

                NPC.netUpdate = true;
            }

            return;
        }

        NPC.velocity *= 0.90f;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.14f);

        float firstHopTimer = 20f;
        float hopWindowEnd = firstHopTimer + hopCount * hopIntervalTimer;
        float finalTelegraphTimer = hopWindowEnd;
        float finalLaunchTimer = finalTelegraphTimer + 25f;
        float unlockCamTimer = finalLaunchTimer + 15f;
        float finishTimer = unlockCamTimer + 15f;

        float hopElapsed = AttackTimer - firstHopTimer;
        if (hopElapsed >= 0f && AttackTimer < hopWindowEnd && hopElapsed % hopIntervalTimer == 0f)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.35f, Volume = 0.65f }, target.Center);

            TriggerSeekingFeathers(target.Center, finalShot: false);
        }
        else if (AttackTimer == finalTelegraphTimer)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.5f, Volume = 0.8f }, target.Center);

            TriggerSeekingFeathers(target.Center, finalShot: true);
        }
        else if (AttackTimer == finalLaunchTimer)
        {
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.1f, Volume = 0.9f }, target.Center);
        }
        else if (AttackTimer == unlockCamTimer)
        {
            ReleaseScreenshotFrame();
        }

        if (AttackTimer >= finishTimer && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ReleaseScreenshotFrame();
            SwitchState(ActionState.Chase);
        }
    }

    private void TriggerSeekingFeathers(Vector2 targetPos, bool finalShot)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int featherType = ModContent.ProjectileType<SeekingFeather>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == featherType && proj.ModProjectile is SeekingFeather feather)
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
            float rx = Main.rand.NextFloat(-halfW, halfW);
            float ry = Main.rand.NextFloat(-halfH, halfH);
            Vector2 candidate = boxCenter + new Vector2(rx, ry);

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

    private void SpawnSeekingRing(int count, float radius, float speed)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int featherType = ModContent.ProjectileType<SeekingFeather>();
        float baseAngle = Main.rand.NextFloat(MathHelper.TwoPi);

        for (int i = 0; i < count; i++)
        {
            float angle = baseAngle + MathHelper.TwoPi * (i / (float)count);
            Vector2 dir = angle.ToRotationVector2();
            Vector2 spawnPos = NPC.Center + dir * radius;

            Projectile.NewProjectile(
                NPC.GetSource_FromAI(),
                spawnPos,
                dir * speed,
                featherType,
                ProjectileDamage(30),
                0f,
                -1,
                NPC.target,
                angle,
                0f
            );
        }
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

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == frameType && (int)proj.ai[0] == NPC.whoAmI)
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

    private void SpawnMawSet(int setIndex)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int featherType = ModContent.ProjectileType<MawFeather>();
        float chompAngle = setIndex * (MathHelper.Pi / 3f) + Main.rand.NextFloat(-0.18f, 0.18f);

        for (int sideIndex = 0; sideIndex < 2; sideIndex++)
        {
            int jawSide = sideIndex == 0 ? -1 : 1;

            for (int tooth = 0; tooth < 8; tooth++)
            {
                Vector2 wingOffset = new(jawSide * Main.rand.NextFloat(90f, 165f), Main.rand.NextFloat(-40f, 48f));
                Vector2 fallVel = new(jawSide * Main.rand.NextFloat(5.5f, 11.5f), Main.rand.NextFloat(-3.5f, 2.5f));
                float packed = MawFeather.PackConfig(tooth, jawSide, NPC.target);

                Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + wingOffset, fallVel, featherType, ProjectileDamage(32), 0f, -1, packed, chompAngle);
            }
        }
    }

    private void FireBigFlapFeathers()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        int featherCount = (Main.expertMode ? 12 : 10) + ((int)AttackStep % 2 == 0 ? 1 : 0);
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
    }

    private void Despawn()
    {
        NPC.timeLeft = Math.Max(NPC.timeLeft, 600);
        aiTimer++;
        landingSpreadBlend = 0f;

        if (AttackStep == 0f)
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

                long coinValue = GetCoinValue(item.type);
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
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        AttackTimer++;
        float raiseEndTimer = 25f;
        float slamEndTimer = 35f;
        float launchTickTimer = 30f;
        float despawnEndTimer = 75f;

        lockFlapPhase = true;
        wingOverrideActive = true;
        leftWingOverrideBlend = MathHelper.Min(1f, leftWingOverrideBlend + 0.16f);
        rightWingOverrideBlend = MathHelper.Min(1f, rightWingOverrideBlend + 0.16f);
        headLookRot = MathHelper.Lerp(headLookRot, 0f, 0.18f);

        if (AttackTimer >= launchTickTimer)
            targetTrailAlpha = 0.65f;

        WingPose launchPose;
        if (AttackTimer <= raiseEndTimer)
        {
            float t = Utils.GetLerpValue(0f, raiseEndTimer, AttackTimer, true);
            launchPose = WingPose.BigFlapRaise(MathHelper.SmoothStep(0f, 1f, t));
            NPC.velocity *= 0.88f;
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.20f);
        }
        else if (AttackTimer <= slamEndTimer)
        {
            float t = Utils.GetLerpValue(raiseEndTimer, slamEndTimer, AttackTimer, true);
            float snap = 1f - MathF.Pow(1f - t, 2.5f);
            launchPose = WingPose.Lerp(WingPose.BigFlapRaise(1f), WingPose.BigFlapSlam(), snap);

            if (AttackTimer == launchTickTimer)
            {
                NPC.velocity = new Vector2(0f, -24f);
                BodyRecoilOffset.Y = -12f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item32 with { Pitch = -0.3f, Volume = 1f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }

            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.20f);
        }
        else
        {
            launchPose = WingPose.BigFlapSlam();
            NPC.velocity.X *= 0.90f;
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, -36f, 0.08f);
            NPC.rotation = MathHelper.Lerp(NPC.rotation, 0f, 0.20f);
        }

        leftWingOverride = launchPose;
        rightWingOverride = launchPose;

        if (AttackTimer >= despawnEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
        {
            BroadcastDespawnMessage();
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    private float RenderScale => NPC.scale * MathHelper.Lerp(1f, 0.90f, screenshotDepthBlend);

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

    private Vector2 GetNeckWorldPosition(in WingPose leftPose, in WingPose rightPose)
    {
        Texture2D body = bodyTex.Value;
        float scale = RenderScale;
        float bodyBobY = (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale;
        Vector2 bodyWorld = NPC.Center + BodyRecoilOffset + new Vector2(0f, bodyBobY);
        return bodyWorld + new Vector2(0f, -body.Height * 0.33f * scale).RotatedBy(NPC.rotation);
    }

    private Vector2 GetWingJointWorldPosition(in WingPose leftPose, in WingPose rightPose)
    {
        Texture2D body = bodyTex.Value;
        Texture2D innerWing = innerWingTex.Value;
        float scale = RenderScale;
        float bodyBobY = (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale;
        Vector2 bodyWorld = NPC.Center + BodyRecoilOffset + new Vector2(0f, bodyBobY);

        float pinch = MathF.Max(0f, rightPose.Depth);
        Vector2 shoulderWorld = bodyWorld + (new Vector2(
            body.Width * (0.36f - 0.05f * pinch),
            -body.Height * (0.24f - 0.04f * pinch)
        ) * scale).RotatedBy(NPC.rotation);

        float baseScale = scale * 1.15f * (1f + 0.12f * rightPose.Depth);
        float chordY = 1f - 0.22f * rightPose.UpFold;
        float innerRot = NPC.rotation - rightPose.InnerElev;
        Vector2 innerScale = new Vector2(MathF.Max(0.28f, MathF.Abs(MathF.Cos(rightPose.InnerSweep))), chordY) * baseScale;
        float foldT = Utils.GetLerpValue(MathHelper.ToRadians(60f), MathHelper.ToRadians(90f), rightPose.OuterSweep, true);

        return shoulderWorld + new Vector2(
            innerWing.Width * MathHelper.Lerp(0.78f, 0.86f, foldT) * innerScale.X,
            -innerWing.Height * 0.02f * innerScale.Y
        ).RotatedBy(innerRot);
    }

    private void SpawnRadioactiveSmoke()
    {
        if (Main.dedServ || !IsSmoking)
            return;

        GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose);

        if (Main.rand.NextBool(3))
        {
            Vector2 neckPos = GetNeckWorldPosition(leftPose, rightPose);
            Color gasColor = Color.Lerp(new Color(55, 255, 70), new Color(130, 255, 100), Main.rand.NextFloat());
            ParticleSystem.SpawnParticle(
                ParticleID.Gas,
                neckPos + Main.rand.NextVector2Circular(12f, 10f),
                -Vector2.UnitY.RotatedByRandom(1.1f) * Main.rand.NextFloat(0.8f, 2.2f),
                gasColor,
                0.9f,
                Main.rand.NextFloat(0.55f, 0.85f),
                data0: 0.03f
            );
        }

        if (Main.rand.NextBool(4))
        {
            Vector2 jointPos = GetWingJointWorldPosition(leftPose, rightPose);
            Color gasColor = Color.Lerp(new Color(45, 240, 65), new Color(115, 255, 95), Main.rand.NextFloat());
            ParticleSystem.SpawnParticle(
                ParticleID.Gas,
                jointPos + Main.rand.NextVector2Circular(10f, 10f),
                -Vector2.UnitY.RotatedByRandom(1.3f) * Main.rand.NextFloat(0.8f, 2.2f),
                gasColor,
                0.9f,
                Main.rand.NextFloat(0.5f, 0.8f),
                data0: 0.03f
            );
        }
    }

    private static long GetCoinValue(int itemType) => itemType switch
    {
        ItemID.CopperCoin => 1L,
        ItemID.SilverCoin => 100L,
        ItemID.GoldCoin => 10_000L,
        ItemID.PlatinumCoin => 1_000_000L,
        _ => 0L
    };

    private void BroadcastDespawnMessage()
    {
        string moneyText = Main.ValueToCoins(collectedCopper);
        string message = collectedCopper > 0
            ? $"Thank you for your valuable donation of {moneyText}!\nThanks to you, sand people of the third world may now receive the next barrage of missiles!"
            : "brokeass...";

        Color textColor = new(165, 255, 145);
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(message, textColor);
        else if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), textColor);
    }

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

    private void GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose)
    {
        WingPose basePose = WingPose.FromFlapPhase(rawPhase);

        if (landingSpreadBlend > 0.001f)
            basePose = landingSpreadBlend >= 0.999f ? WingPose.WideLanding(HoverTimer) : WingPose.Lerp(basePose, WingPose.WideLanding(HoverTimer), landingSpreadBlend);

        leftPose = leftWingOverrideBlend > 0.001f
            ? (leftWingOverrideBlend >= 0.999f ? leftWingOverride : WingPose.Lerp(basePose, leftWingOverride, leftWingOverrideBlend))
            : basePose;

        rightPose = rightWingOverrideBlend > 0.001f
            ? (rightWingOverrideBlend >= 0.999f ? rightWingOverride : WingPose.Lerp(basePose, rightWingOverride, rightWingOverrideBlend))
            : basePose;
    }

    private void UpdateAnimations()
    {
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

        BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.16f);

        float targetEyeGlow = AIState == ActionState.Screenshot
            ? (AttackStep == 0f ? 1f : 0.5f)
            : 0f;
        eyeGlowBlend = MathHelper.Lerp(eyeGlowBlend, targetEyeGlow, 0.14f);
        if (eyeGlowBlend < 0.005f)
            eyeGlowBlend = 0f;

        float targetDepth = AIState == ActionState.Screenshot && (AttackStep >= 1f || AttackTimer >= 25f) ? 1f : 0f;
        screenshotDepthBlend = MathHelper.Lerp(screenshotDepthBlend, targetDepth, 0.10f);
        if (screenshotDepthBlend < 0.005f)
            screenshotDepthBlend = 0f;

        if (burstGlowAlpha > 0f)
            burstGlowAlpha = MathF.Max(0f, burstGlowAlpha - 0.06f);

        if (Main.dedServ)
            return;

        if (targetTrailAlpha > 0f)
            trailAlpha = MathHelper.Lerp(trailAlpha, targetTrailAlpha, AIState == ActionState.Intro ? 0.18f : 0.25f);
        else
            trailAlpha = MathHelper.Max(0f, trailAlpha - 0.06f);

        if (trailAlpha > 0.01f)
        {
            GetCurrentWingPoses(out WingPose leftPose, out WingPose rightPose);

            for (int i = trail.Length - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot(NPC.Center + BodyRecoilOffset, NPC.rotation, leftPose, rightPose, headLookRot, facingRight);
            trailCount = Math.Min(trailCount + 1, trail.Length);
        }
        else
        {
            trailCount = 0;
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
        Color bodyColor = Color.Lerp(drawColor, drawColor.MultiplyRGBA(new Color(100, 125, 114)), screenshotDepthBlend * 0.72f);
        float slowPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f);
        Vector2 bodyScreen = NPC.Center + BodyRecoilOffset - screenPos + new Vector2(0f, (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale);

        float auraIntensity = ((IsSmoking ? 0.36f : 0.18f) + burstGlowAlpha * 0.45f) * MathHelper.Lerp(1f, 0.65f, screenshotDepthBlend);
        float auraScale = (MathHelper.Lerp(1.1f, 1.32f, slowPulse) + burstGlowAlpha * 0.65f) * scale;
        spriteBatch.Draw(glowBall, bodyScreen, null, new Color(55, 255, 75, 0) * auraIntensity, 0f, glowOrigin, auraScale, SpriteEffects.None, 0f);

        if (trailCount > 0 && trailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 0; i--)
            {
                float progress = 1f - (i + 1f) / (trailCount + 1f);
                TrailSnapshot snap = trail[i];
                DrawBird(spriteBatch, screenPos, snap.WorldPos, snap.Rotation, snap.LeftPose, snap.RightPose, snap.HeadRot, snap.FacingRight, scale, bodyColor * (progress * progress * 0.55f * trailAlpha));
            }
        }

        DrawBird(spriteBatch, screenPos, NPC.Center + BodyRecoilOffset, NPC.rotation, leftPose, rightPose, headLookRot, facingRight, scale, bodyColor);

        if (IsSmoking)
        {
            float leakPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 8f);
            Vector2 neckScreen = GetNeckWorldPosition(leftPose, rightPose) - screenPos;
            Vector2 jointScreen = GetWingJointWorldPosition(leftPose, rightPose) - screenPos;
            Color leakOuter = new Color(55, 255, 70, 0) * MathHelper.Lerp(0.32f, 0.62f, leakPulse);
            Color leakCore = new Color(210, 255, 200, 0) * MathHelper.Lerp(0.18f, 0.42f, leakPulse);

            spriteBatch.Draw(glowBall, neckScreen, null, leakOuter, 0f, glowOrigin, MathHelper.Lerp(0.28f, 0.40f, leakPulse) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, neckScreen, null, leakCore, 0f, glowOrigin, 0.16f * scale, SpriteEffects.None, 0f);

            spriteBatch.Draw(glowBall, jointScreen, null, leakOuter, 0f, glowOrigin, MathHelper.Lerp(0.24f, 0.34f, leakPulse) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, jointScreen, null, leakCore, 0f, glowOrigin, 0.13f * scale, SpriteEffects.None, 0f);
        }

        if (eyeGlowBlend > 0.01f)
        {
            Vector2 eyeScreen = GetEyeWorldPosition() - screenPos;
            float eyePulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 16f);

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

        return false;
    }

    private static void DrawBird(
        SpriteBatch spriteBatch,
        Vector2 screenPos,
        Vector2 worldPos,
        float bodyRot,
        in WingPose leftPose,
        in WingPose rightPose,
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

        float bodyBobY = (leftPose.BodyBob + rightPose.BodyBob) * 0.5f * scale;
        float tailFlop = (leftPose.TailFlop + rightPose.TailFlop) * 0.5f;
        float tailSway = (leftPose.TailSway + rightPose.TailSway) * 0.5f;
        float downVel = (leftPose.DownVel + rightPose.DownVel) * 0.5f;

        Vector2 bodyPos = worldPos - screenPos + new Vector2(0f, bodyBobY);

        Vector2 tailOffset = new Vector2(0f, (body.Height * 0.34f + tailFlop * 4.5f) * scale).RotatedBy(bodyRot);
        Vector2 tailScale = new Vector2(1f + MathF.Max(0f, downVel) * 0.08f, 1f - tailFlop * 0.13f) * scale;
        spriteBatch.Draw(tail, bodyPos + tailOffset, null, drawColor, bodyRot + tailSway, new Vector2(tail.Width * 0.5f, tail.Height * 0.12f), tailScale, SpriteEffects.None, 0f);

        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, leftPose, scale, drawColor, frontPass: false);
        DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, rightPose, scale, drawColor, frontPass: false);

        spriteBatch.Draw(body, bodyPos, null, drawColor, bodyRot, body.Size() * 0.5f, scale, SpriteEffects.None, 0f);

        if (leftPose.IsOuterInFront)
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, -1, leftPose, scale, drawColor, frontPass: true);

        if (rightPose.IsOuterInFront)
            DrawWing(spriteBatch, innerWing, outerWing, body, bodyPos, bodyRot, 1, rightPose, scale, drawColor, frontPass: true);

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