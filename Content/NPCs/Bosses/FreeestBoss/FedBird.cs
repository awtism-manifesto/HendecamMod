using HendecamMod.Common.Systems;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.Projectiles.Enemies.FreeestBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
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

namespace HendecamMod.Content.NPCs.Bosses.FreeestBoss;

[AutoloadBossHead]
public class FedBird : ModNPC
{
    private static readonly Asset<Texture2D> bodyTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Body");
    private static readonly Asset<Texture2D> bodyGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Body_Glow");
    private static readonly Asset<Texture2D> joint1Tex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Joint1");
    private static readonly Asset<Texture2D> joint1GlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Joint1_Glow");
    private static readonly Asset<Texture2D> joint2Tex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Joint2");
    private static readonly Asset<Texture2D> flamethrowerTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Flamethrower");
    private static readonly Asset<Texture2D> flamethrowerGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Flamethrower_Glow");
    private static readonly Asset<Texture2D> gunTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Gun");
    private static readonly Asset<Texture2D> gunGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Gun_Glow");
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");
    private static Asset<Texture2D> joint2GlowTex;

    public static MiscShaderData Shader;
    public VertexStrip TrailStrip = new();

    private const int PartCount = 7;
    private const byte AllPartsMask = (1 << PartCount) - 1;
    private const int DashLinesPerSet = 3;

    public static bool ExpertMode => Main.expertMode;
    public static bool MasterMode => Main.masterMode;
    public static bool LegendaryMode => (Main.getGoodWorld || Main.zenithWorld) && Main.masterMode;

    public override string Texture => "HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Body";
    public override string BossHeadTexture => "HendecamMod/Content/NPCs/Bosses/FreeestBoss/FreeestBird_Head_Boss2";

    public enum ActionState
    {
        Intro,
        Chase,
        Hologram,
        ThrusterDash,
        ChemTrail,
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

    private int screenshotFrameIdx = -1;
    private int dashCount;
    private bool hasReachedPlayer;
    private bool isWelding;
    private bool headLeanRight;
    private bool aimLeftWeapon;
    private bool aimRightWeapon;
    private bool isDashing;
    private bool foldLimbs;

    private byte fixedPartsMask;
    private byte prevFixedPartsMask;
    private byte currentWeldPart;
    private readonly float[] partFixBlend = new float[PartCount];

    private float eyeGlowBlend;
    private float eyeOverdriveBlend;
    private float armFoldBlend;
    private float burstGlowAlpha;
    private float darkDepthBlend;
    private float leftWeldBlend;
    private float rightWeldBlend;
    private float weldFlash;
    private float weldRetract;
    private float thrusterBoost;

    private float leftUpperAngle;
    private float leftForeAngle;
    private float leftWeaponAngle;
    private float rightUpperAngle;
    private float rightForeAngle;
    private float rightWeaponAngle;

    private Vector2 screenshotBoxCenter;
    private Vector2 hoverOffset;
    private Vector2 weldTargetWorld;
    private Vector2 aimTargetPos;
    private Vector2 prevWorldCenter;

    private readonly Vector2[] dashStarts = new Vector2[DashLinesPerSet];
    private readonly Vector2[] dashDirs = new Vector2[DashLinesPerSet];
    private readonly float[] dashLengths = new float[DashLinesPerSet];

    private readonly Vector2[] dashOldPositions = new Vector2[24];
    private readonly float[] dashOldRotations = new float[24];
    private int dashTrailCount;

    private float targetTrailAlpha;
    private float trailAlpha;
    private int trailCount;
    private readonly TrailSnapshot[] trail = new TrailSnapshot[8];

    private struct TrailSnapshot
    {
        public Vector2 WorldPos;
        public float Rotation;
        public float LU, LF, LW, RU, RF, RW;
        public float HeadBroken;
        public float FoldBlend;
    }

    public override void Load()
    {
        ModContent.RequestIfExists("HendecamMod/Content/NPCs/Bosses/FreeestBoss/MechBird_Joint2_Glow", out joint2GlowTex);
        if (!Main.dedServ)
        {
            Shader = new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile")
                .UseProjectionMatrix(true)
                .UseImage0("Images/Extra_192")
                .UseImage1("Images/Extra_194")
                .UseImage2("Images/Extra_190")
                .UseSaturation(-4f)
                .UseOpacity(2f)
                .UseColor(Color.Black);
        }
    }

    public override void Unload()
    {
        joint2GlowTex = null;
        Shader = null;
    }

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;

        int[] immunities = [BuffID.Poisoned, BuffID.Confused, BuffID.BoneJavelin, BuffID.TentacleSpike, BuffID.BloodButcherer, BuffID.Shimmer];
        foreach (int buff in immunities)
            NPCID.Sets.SpecificDebuffImmunity[Type][buff] = true;
    }

    public override void SetDefaults()
    {
        NPC.damage = 38;
        NPC.defense = 14;
        NPC.lifeMax = 8000;
        NPC.width = 110;
        NPC.height = 170;
        NPC.value = Item.buyPrice(gold: 8);
        NPC.knockBackResist = 0f;
        NPC.HitSound = SoundID.NPCHit4;
        NPC.DeathSound = SoundID.NPCDeath14;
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
        if (AIState is ActionState.Intro or ActionState.Hologram or ActionState.Despawn)
            return false;
        return true;
    }

    public override void ModifyHitPlayer(Player target, ref Player.HurtModifiers modifiers)
    {
        if (AIState == ActionState.ThrusterDash && isDashing)
            modifiers.FinalDamage *= 1.25f;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(new BitsByte(hasReachedPlayer, isWelding, headLeanRight, isDashing, foldLimbs));
        writer.Write(fixedPartsMask);
        writer.Write(currentWeldPart);
        writer.Write((byte)dashCount);
        writer.Write((short)screenshotFrameIdx);
        writer.Write(HoverTimer);
        writer.WriteVector2(screenshotBoxCenter);
        writer.WriteVector2(hoverOffset);
        for (int i = 0; i < DashLinesPerSet; i++)
        {
            writer.WriteVector2(dashStarts[i]);
            writer.WriteVector2(dashDirs[i]);
            writer.Write(dashLengths[i]);
        }
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        hasReachedPlayer = flags[0];
        isWelding = flags[1];
        headLeanRight = flags[2];
        isDashing = flags[3];
        foldLimbs = flags[4];
        fixedPartsMask = reader.ReadByte();
        currentWeldPart = reader.ReadByte();
        dashCount = reader.ReadByte();
        screenshotFrameIdx = reader.ReadInt16();
        HoverTimer = reader.ReadSingle();
        screenshotBoxCenter = reader.ReadVector2();
        hoverOffset = reader.ReadVector2();
        for (int i = 0; i < DashLinesPerSet; i++)
        {
            dashStarts[i] = reader.ReadVector2();
            dashDirs[i] = reader.ReadVector2();
            dashLengths[i] = reader.ReadSingle();
        }

        if (HoverTimer <= 2f)
        {
            prevFixedPartsMask = fixedPartsMask;
            for (int i = 0; i < PartCount; i++)
                partFixBlend[i] = IsPartFixed(i) ? 1f : 0f;
        }
    }

    public override void OnSpawn(IEntitySource source)
    {
        AIState = ActionState.Intro;
        aiTimer = AttackTimer = AttackStep = HoverTimer = 0f;
        screenshotFrameIdx = -1;
        dashCount = 0;
        hasReachedPlayer = isWelding = aimLeftWeapon = aimRightWeapon = isDashing = foldLimbs = false;
        headLeanRight = Main.rand.NextBool();
        fixedPartsMask = Main.rand.NextBool() ? (byte)(1 << 6) : (byte)0;
        prevFixedPartsMask = fixedPartsMask;
        currentWeldPart = PickRandomUnfixedPart();

        for (int i = 0; i < PartCount; i++)
            partFixBlend[i] = IsPartFixed(i) ? 1f : 0f;

        for (int i = 0; i < DashLinesPerSet; i++)
        {
            dashStarts[i] = NPC.Center;
            dashDirs[i] = Vector2.UnitX;
            dashLengths[i] = 1000f;
        }

        ResetTrails();
        trailAlpha = thrusterBoost = 1f;
        eyeGlowBlend = 0.5f;
        eyeOverdriveBlend = armFoldBlend = burstGlowAlpha = darkDepthBlend = leftWeldBlend = rightWeldBlend = weldFlash = weldRetract = 0f;
        hoverOffset = new Vector2(0f, -380f);

        leftUpperAngle = MathHelper.Pi + 0.45f;
        leftForeAngle = MathHelper.Pi - 0.15f;
        leftWeaponAngle = MathHelper.PiOver2 + 0.14f;
        rightUpperAngle = -0.45f;
        rightForeAngle = 0.15f;
        rightWeaponAngle = MathHelper.PiOver2 - 0.14f;

        NPC.life = 1;
        NPC.TargetClosest(true);
        if (NPC.HasValidTarget)
            screenshotBoxCenter = aimTargetPos = Main.player[NPC.target].Center;

        weldTargetWorld = prevWorldCenter = NPC.Center;
        NPC.velocity = new Vector2(0f, 30f);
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
        isWelding = aimLeftWeapon = aimRightWeapon = isDashing = foldLimbs = false;
        weldRetract = 0f;
        targetTrailAlpha = 0f;
        thrusterBoost = MathHelper.Lerp(thrusterBoost, MathHelper.Clamp(NPC.velocity.Length() / 14f, 0f, 1.4f), 0.18f);

        if (AIState == ActionState.Despawn)
        {
            Despawn();
        }
        else if (EnsureValidTarget(out Player player))
        {
            aimTargetPos = player.Center;
            switch (AIState)
            {
                case ActionState.Intro: Intro(player); break;
                case ActionState.Chase: Chase(player); break;
                case ActionState.Hologram: Hologram(player); break;
                case ActionState.ThrusterDash: ThrusterDash(player); break;
                case ActionState.ChemTrail: ChemTrail(player); break;
            }
        }

        NPC.dontTakeDamage = AIState is ActionState.Intro or ActionState.Hologram or ActionState.Despawn;

        if (Vector2.DistanceSquared(NPC.Center, prevWorldCenter) > 420f * 420f)
            ResetTrails();
        prevWorldCenter = NPC.Center;

        UpdatePartRepairs();
        UpdateAnimations();
        SpawnThrusterFlames();
        SpawnBrokenJointSmoke();
    }

    private bool EnsureValidTarget(out Player player)
    {
        player = NPC.target >= 0 && NPC.target < Main.maxPlayers ? Main.player[NPC.target] : null;
        NPC.timeLeft = Math.Max(NPC.timeLeft, 600);

        if (Main.netMode == NetmodeID.MultiplayerClient)
            return player != null && player.active && !player.dead;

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

    private void SwitchState(ActionState next)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        if (AIState == ActionState.Hologram && next != ActionState.Hologram)
            ReleaseScreenshotFrame();

        AIState = next;
        aiTimer = 0f;
        AttackTimer = 0f;
        AttackStep = 0f;
        if (next == ActionState.ThrusterDash)
            dashCount = 0;
        NPC.netUpdate = true;
    }

    #region States
    private void Intro(Player target)
    {
        aiTimer++;
        targetTrailAlpha = MathHelper.Clamp(NPC.velocity.Length() / 12f, 0f, 1f);
        MoveMechanical(target.Center + new Vector2(0f, -350f), 28f, 1.15f);

        if (aiTimer == 55f)
        {
            burstGlowAlpha = 1f;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.25f, Volume = 0.9f }, NPC.Center);
        }

        if (aiTimer >= 85f && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.Hologram);
    }

    private void Chase(Player target)
    {
        aiTimer++;

        if (Main.netMode != NetmodeID.MultiplayerClient && aiTimer % 95f == 1f)
        {
            hoverOffset = new Vector2(Main.rand.Next(-1, 2) * 180f, -370f + Main.rand.NextFloat(-30f, 30f));
            NPC.netUpdate = true;
        }

        MoveMechanical(target.Center + hoverOffset, 22f, 0.95f, stopRadius: 10f);

        if (aiTimer >= 120f && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.ThrusterDash);
    }

    private void ThrusterDash(Player target)
    {
        int totalSets = MasterMode ? 3 : 2;
        float dashSpeed = MasterMode ? 84f : (ExpertMode ? 80f : 76f);
        float telegraphInterval = 14f;
        float telegraphLead = 24f;
        float lanePauseTicks = 5f;
        float orbSpacing = 105f;
        float poolLifetime = 420f;

        aiTimer++;
        AttackTimer++;

        if (AttackStep == 0f)
        {
            foldLimbs = true;
            thrusterBoost = MathHelper.Lerp(thrusterBoost, 2.0f, 0.16f);

            if (AttackTimer == 1f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                dashDirs[0] = PickFirstDashDir();
                NPC.netUpdate = true;
            }

            Vector2 flankGoal = target.Center - dashDirs[0] * 680f;
            MoveMechanical(flankGoal, 36f, 2.0f, stopRadius: 16f);
            NPC.rotation = StepAngle(NPC.rotation, (target.Center - NPC.Center).ToRotation() + MathHelper.PiOver2, 0.14f);

            bool ready = Vector2.DistanceSquared(NPC.Center, flankGoal) <= 85f * 85f;
            if (Main.netMode != NetmodeID.MultiplayerClient && ((AttackTimer >= 12f && ready) || AttackTimer >= 36f))
            {
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (AttackStep == 1f)
        {
            float firstTeleTick = 6f;
            float secondTeleTick = firstTeleTick + telegraphInterval;
            float thirdTeleTick = secondTeleTick + telegraphInterval;
            float launchTick = thirdTeleTick + telegraphLead;

            foldLimbs = true;
            thrusterBoost = MathHelper.Lerp(thrusterBoost, 2.6f, 0.18f);
            BrakeMechanical(1.8f);

            float aimRot = AttackTimer < firstTeleTick
                ? (target.Center - NPC.Center).ToRotation() + MathHelper.PiOver2
                : dashDirs[0].ToRotation() + MathHelper.PiOver2;
            NPC.rotation = StepAngle(NPC.rotation, aimRot, 0.16f);

            if (!Main.dedServ)
            {
                if (AttackTimer == 1f)
                    SoundEngine.PlaySound(SoundID.Item23 with { Pitch = -0.1f, Volume = 0.85f }, NPC.Center);

                if (Main.rand.NextBool(2))
                {
                    Vector2 eyePos = GetEyeWorldPosition();
                    Vector2 offset = Main.rand.NextVector2CircularEdge(48f, 48f);
                    ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(
                        ParticleID.Glowy,
                        eyePos + offset,
                        -offset * 0.12f,
                        Color.Lerp(new Color(55, 255, 75), new Color(220, 255, 200), Main.rand.NextFloat()),
                        0.95f,
                        Main.rand.NextFloat(0.26f, 0.46f),
                        data0: 14f,
                        data1: 2f,
                        data2: 6f,
                        data3: 0.94f
                    );
                }
            }

            if (AttackTimer == firstTeleTick)
            {
                burstGlowAlpha = 0.85f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.2f, Volume = 0.9f }, GetEyeWorldPosition());

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    BuildDashLane(0, target.Center);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), dashStarts[0], dashDirs[0], ModContent.ProjectileType<FedTelegraph>(), 0, 0f, -1, 0f, dashLengths[0], launchTick - firstTeleTick + 6f);
                    NPC.netUpdate = true;
                }
            }

            if (AttackTimer == secondTeleTick)
            {
                burstGlowAlpha = 0.9f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.35f, Volume = 0.92f }, GetEyeWorldPosition());

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    BuildDashLane(1, target.Center);
                    float dash0Ticks = MathF.Ceiling(dashLengths[0] / dashSpeed) + lanePauseTicks;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), dashStarts[1], dashDirs[1], ModContent.ProjectileType<FedTelegraph>(), 0, 0f, -1, 0f, dashLengths[1], (launchTick - secondTeleTick) + dash0Ticks + 6f);
                    NPC.netUpdate = true;
                }
            }

            if (AttackTimer == thirdTeleTick)
            {
                burstGlowAlpha = 1f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.5f, Volume = 0.95f }, GetEyeWorldPosition());

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    BuildDashLane(2, target.Center);
                    float dash0Ticks = MathF.Ceiling(dashLengths[0] / dashSpeed) + lanePauseTicks;
                    float dash1Ticks = MathF.Ceiling(dashLengths[1] / dashSpeed) + lanePauseTicks;
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), dashStarts[2], dashDirs[2], ModContent.ProjectileType<FedTelegraph>(), 0, 0f, -1, 0f, dashLengths[2], (launchTick - thirdTeleTick) + dash0Ticks + dash1Ticks + 6f);
                    NPC.netUpdate = true;
                }
            }

            if (AttackTimer >= launchTick && Main.netMode != NetmodeID.MultiplayerClient)
            {
                AttackStep = 2f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (AttackStep == 2f)
        {
            int lane = dashCount % DashLinesPerSet;
            Vector2 dir = dashDirs[lane];
            Vector2 laneEnd = dashStarts[lane] + dir * dashLengths[lane];
            float laneDuration = MathF.Ceiling(dashLengths[lane] / dashSpeed);

            foldLimbs = true;
            thrusterBoost = 3.2f;

            if (AttackTimer <= laneDuration)
            {
                isDashing = true;
                targetTrailAlpha = 0.9f;
                NPC.rotation = dir.ToRotation() + MathHelper.PiOver2;

                if (AttackTimer == 1f)
                {
                    dashTrailCount = 0;
                    NPC.Center = dashStarts[lane];
                    BodyRecoilOffset = -dir * 12f;
                    burstGlowAlpha = 1f;

                    if (!Main.dedServ)
                    {
                        SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.25f + lane * 0.08f, Volume = 1f }, NPC.Center);
                        SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.25f + lane * 0.08f, Volume = 0.85f }, NPC.Center);
                        SpawnDashRing(NPC.Center, NPC.rotation);
                    }

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else if (AttackTimer == 8f && !Main.dedServ)
                {
                    SpawnDashRing(NPC.Center, NPC.rotation);
                }

                Vector2 toEnd = laneEnd - NPC.Center;
                float remaining = toEnd.Length();
                NPC.velocity = remaining <= dashSpeed ? toEnd : dir * dashSpeed;

                if (!Main.dedServ)
                {
                    if (Main.rand.NextBool(2))
                    {
                        Vector2 pos = NPC.Center + new Vector2(Main.rand.NextFloat(-26f, 26f), 65f).RotatedBy(NPC.rotation);
                        Vector2 vel = new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), Main.rand.NextFloat(10f, 18f)).RotatedBy(NPC.rotation);
                        ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, Color.Lerp(new Color(60, 255, 85), new Color(225, 255, 210), Main.rand.NextFloat()), 0.9f, Main.rand.NextFloat(0.45f, 0.72f), data0: 9f);
                    }

                    if (Main.rand.NextBool(2))
                    {
                        Vector2 gasPos = NPC.Center + new Vector2(Main.rand.NextFloat(-22f, 22f), 78f).RotatedBy(NPC.rotation);
                        Vector2 gasVel = new Vector2(Main.rand.NextFloat(-2f, 2f), Main.rand.NextFloat(2f, 5f)).RotatedBy(NPC.rotation);
                        ParticleSystem.SpawnParticle(ParticleID.Gas, gasPos, gasVel, Color.Lerp(new Color(50, 255, 70), new Color(165, 255, 130), Main.rand.NextFloat()), 0.8f, Main.rand.NextFloat(0.65f, 1.05f), data0: 0.03f);
                    }
                }

                int prevOrb = (int)(((AttackTimer - 1f) * dashSpeed) / orbSpacing);
                int currOrb = (int)((AttackTimer * dashSpeed) / orbSpacing);
                if (Main.netMode != NetmodeID.MultiplayerClient && (AttackTimer == 1f || currOrb > prevOrb))
                {
                    Vector2 bottomPos = NPC.Center + new Vector2(0f, NPC.height * 0.5f * NPC.scale).RotatedBy(NPC.rotation);
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), bottomPos, Vector2.Zero, ModContent.ProjectileType<FedRadioactiveOrb>(), ProjectileDamage(34), 0f, -1, poolLifetime, dir.ToRotation(), 0f);
                }
            }
            else
            {
                NPC.velocity = Vector2.Zero;
                float nextRot = lane + 1 < DashLinesPerSet
                    ? dashDirs[lane + 1].ToRotation() + MathHelper.PiOver2
                    : (target.Center - NPC.Center).ToRotation() + MathHelper.PiOver2;
                NPC.rotation = StepAngle(NPC.rotation, nextRot, 0.35f);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient && AttackTimer >= laneDuration + lanePauseTicks)
            {
                dashCount++;

                if (dashCount % DashLinesPerSet != 0)
                {
                    AttackTimer = 0f;
                }
                else if (dashCount < totalSets * DashLinesPerSet)
                {
                    float distSq = Vector2.DistanceSquared(NPC.Center, target.Center);
                    AttackStep = distSq >= 460f * 460f && distSq <= 920f * 920f ? 1f : 0f;
                    AttackTimer = 0f;
                }
                else
                {
                    AttackStep = 3f;
                    AttackTimer = 0f;
                }

                NPC.netUpdate = true;
            }

            return;
        }

        targetTrailAlpha = MathHelper.Clamp(NPC.velocity.Length() / 16f, 0f, 0.7f);
        MoveMechanical(target.Center + new Vector2(0f, -380f), 26f, 1.2f);

        if (AttackTimer >= 42f && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.Chase);
    }
    private static Vector2 PickFirstDashDir() =>
    Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();

    private void BuildDashLane(int laneIndex, Vector2 targetPos)
    {
        bool directOpener = (dashCount / DashLinesPerSet) % 2 == 0;

        if (laneIndex == 0)
        {
            Vector2 p0 = NPC.Center;
            Vector2 toTarget = targetPos - p0;
            float dist0 = toTarget.Length();
            Vector2 u = dist0 > 1f ? toTarget / dist0 : dashDirs[0];
            Vector2 dir0;
            float len0;

            if (directOpener)
            {
                dir0 = u;
                len0 = MathHelper.Clamp(dist0, 480f, 920f) + Main.rand.NextFloat(860f, 1020f);
            }
            else
            {
                Vector2 perpU = new(-u.Y, u.X);
                float side = Main.rand.NextBool() ? 1f : -1f;
                Vector2 passPoint = targetPos - perpU * (side * Main.rand.NextFloat(220f, 300f));
                dir0 = (passPoint - p0).SafeNormalize(u);
                len0 = Vector2.Distance(p0, passPoint) + Main.rand.NextFloat(860f, 1040f);
            }

            dashStarts[0] = p0;
            dashDirs[0] = dir0;
            dashLengths[0] = len0;
            return;
        }

        if (laneIndex == 1)
        {
            Vector2 p0 = dashStarts[0];
            Vector2 dir0 = dashDirs[0];
            Vector2 p1 = p0 + dir0 * dashLengths[0];
            Vector2 perp0 = new(-dir0.Y, dir0.X);

            float playerSide = Vector2.Dot(targetPos - p0, perp0);
            float side = MathF.Abs(playerSide) > 20f ? MathF.Sign(playerSide) : (Main.rand.NextBool() ? 1f : -1f);
            Vector2 p2;

            if (directOpener)
            {
                Vector2 mid0 = p0 + dir0 * (dashLengths[0] * Main.rand.NextFloat(0.28f, 0.48f));
                p2 = mid0 + perp0 * (side * Main.rand.NextFloat(940f, 1180f));
            }
            else
            {
                float alongTarget = MathHelper.Clamp(Vector2.Dot(targetPos - p0, dir0), 260f, dashLengths[0] - 420f);
                Vector2 foot = p0 + dir0 * (alongTarget - Main.rand.NextFloat(180f, 360f));
                p2 = foot + perp0 * (side * Main.rand.NextFloat(880f, 1080f));
            }

            Vector2 v1 = p2 - p1;
            float len1 = v1.Length();
            dashStarts[1] = p1;
            dashDirs[1] = len1 > 1f ? v1 / len1 : -dir0;
            dashLengths[1] = len1;
            return;
        }

        Vector2 start0 = dashStarts[0];
        Vector2 d0 = dashDirs[0];
        Vector2 p0Perp = new(-d0.Y, d0.X);
        Vector2 p2Pos = dashStarts[1] + dashDirs[1] * dashLengths[1];
        float p2Side = MathF.Sign(Vector2.Dot(p2Pos - start0, p0Perp));
        if (p2Side == 0f)
            p2Side = 1f;

        if (directOpener)
        {
            Vector2 crossPoint = start0 + d0 * Main.rand.NextFloat(40f, 240f);
            Vector2 v2 = crossPoint - p2Pos;
            float dist2 = v2.Length();
            dashStarts[2] = p2Pos;
            dashDirs[2] = dist2 > 1f ? v2 / dist2 : -d0;
            dashLengths[2] = dist2 + Main.rand.NextFloat(340f, 500f);
        }
        else
        {
            Vector2 toTarget2 = targetPos - p2Pos;
            float dist2 = toTarget2.Length();
            Vector2 dir2 = dist2 > 1f ? toTarget2 / dist2 : -d0;

            if (Vector2.Dot(dir2, p0Perp * p2Side) >= -0.25f)
            {
                Vector2 fallbackCross = start0 + d0 * (dashLengths[0] * 0.28f);
                toTarget2 = fallbackCross - p2Pos;
                dist2 = toTarget2.Length();
                dir2 = dist2 > 1f ? toTarget2 / dist2 : -d0;
            }

            dashStarts[2] = p2Pos;
            dashDirs[2] = dir2;
            dashLengths[2] = MathHelper.Clamp(dist2, 520f, 1050f) + Main.rand.NextFloat(820f, 980f);
        }
    }
    private void ChemTrail(Player target)
    {
    }

    private void Hologram(Player target)
    {
        float partWeldTimer = 300f;

        aiTimer++;
        AttackTimer++;

        if (AttackStep == 0f)
        {
            float spawnFrameTimer = 25f;
            float snapTimer = 140f;

            BrakeMechanical(1.1f);

            if (AttackTimer == 5f && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.4f, Volume = 0.75f }, GetEyeWorldPosition());

            if (AttackTimer == spawnFrameTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), target.Center, Vector2.Zero, ModContent.ProjectileType<ScreenshotFrame>(), 0, 0f, -1, NPC.whoAmI, NPC.target, 0f);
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

                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (AttackStep == 1f)
        {
            float spawnHoloTimer = 155f;
            float scanEndTimer = 180f;

            MoveMechanical(screenshotBoxCenter + new Vector2(0f, -ScreenshotFrame.BoxHeight * 0.30f), 20f, 1.0f);

            if (AttackTimer < spawnHoloTimer && !Main.dedServ && AttackTimer % 30f == 5f)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.35f + MathF.Sin(AttackTimer * 0.085f) * 0.25f, Volume = 0.7f }, screenshotBoxCenter);

            if (AttackTimer == spawnHoloTimer)
            {
                burstGlowAlpha = 0.9f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Camera with { Pitch = -0.1f, Volume = 0.95f }, screenshotBoxCenter);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    SpawnHologramsForAllPlayers(target);
                    currentWeldPart = PickRandomUnfixedPart();
                    hoverOffset = GetWeldHoverOffset(currentWeldPart);
                    NPC.netUpdate = true;
                }
            }

            if (AttackTimer >= scanEndTimer && Main.netMode != NetmodeID.MultiplayerClient)
            {
                AttackStep = 2f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        if (AttackStep == 2f)
        {
            isWelding = fixedPartsMask != AllPartsMask;
            MoveMechanical(screenshotBoxCenter + hoverOffset, 16f, 0.95f, stopRadius: 6f);

            if (Main.netMode != NetmodeID.MultiplayerClient && AttackTimer >= partWeldTimer)
            {
                int remaining = CountUnfixedParts();
                if (remaining > 0)
                {
                    byte toFix = !IsPartFixed(currentWeldPart) ? currentWeldPart : PickRandomUnfixedPart();
                    fixedPartsMask |= (byte)(1 << toFix);

                    int missing = NPC.lifeMax - NPC.life;
                    int heal = remaining <= 1 ? missing : (int)MathF.Ceiling(missing / (float)remaining);
                    if (heal > 0)
                    {
                        NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
                        NPC.HealEffect(heal, true);
                    }
                }

                if (fixedPartsMask == AllPartsMask)
                {
                    NPC.life = NPC.lifeMax;
                    ReleaseScreenshotFrame();
                    AttackStep = 3f;
                    AttackTimer = 0f;
                }
                else
                {
                    currentWeldPart = PickRandomUnfixedPart();
                    hoverOffset = GetWeldHoverOffset(currentWeldPart);
                    AttackTimer = 0f;
                }

                NPC.netUpdate = true;
            }

            float tackCycle = 42f;
            float tackTimer = AttackTimer % tackCycle;
            int tackIndex = (int)(AttackTimer / tackCycle) % 4;
            Vector2 tackLocal = tackIndex switch
            {
                0 => new Vector2(-10f, -8f),
                1 => new Vector2(10f, -4f),
                2 => new Vector2(-6f, 10f),
                _ => new Vector2(8f, 8f)
            };

            bool arcActive = isWelding && tackTimer >= 14f && tackTimer <= 34f;
            weldRetract = isWelding && tackTimer > 34f ? 1f : 0f;

            Vector2 desiredWeldPos = GetPartWorldPosition(currentWeldPart) + (tackLocal * RenderScale).RotatedBy(NPC.rotation);
            weldTargetWorld = StepVector(weldTargetWorld, desiredWeldPos, 18f);

            if (arcActive)
                weldTargetWorld += Main.rand.NextVector2Circular(1.2f, 1.2f);

            if (!Main.dedServ)
            {
                if (arcActive)
                {
                    weldFlash = Main.rand.NextFloat(0.7f, 1f);
                    if (tackTimer == 14f)
                        SoundEngine.PlaySound(SoundID.Item34 with { Pitch = 0.4f, Volume = 0.5f }, weldTargetWorld);
                    if (Main.rand.NextBool(2))
                        SpawnWeldStreaks(weldTargetWorld, Main.rand.Next(3, 6));
                }
                else
                {
                    weldFlash = MathF.Max(0f, weldFlash - 0.25f);
                }
            }

            return;
        }

        MoveMechanical(target.Center + new Vector2(0f, -380f), 20f, 1.0f);

        if (AttackTimer == 5f)
        {
            burstGlowAlpha = 1f;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Roar with { Pitch = 0.2f, Volume = 0.95f }, NPC.Center);
        }

        if (AttackTimer >= 40f && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.Chase);
    }

    private void Despawn()
    {
        aiTimer++;
        targetTrailAlpha = 0.7f;
        thrusterBoost = 2.2f;
        NPC.velocity.X *= 0.9f;
        NPC.velocity.Y = MathF.Max(NPC.velocity.Y - 1.2f, -38f);
        NPC.rotation = StepAngle(NPC.rotation, 0f, 0.05f);

        if (aiTimer >= 60f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    private float RenderScale => NPC.scale * MathHelper.Lerp(1f, 0.90f, darkDepthBlend);
    private float HeadLeanDir => headLeanRight ? 1f : -1f;
    private float GetHoverBob(float scale) => isWelding || foldLimbs ? 0f : MathF.Sin(HoverTimer * 0.16f) * 2f * scale;
    private Vector2 GetBodyWorld(float scale) => NPC.Center + BodyRecoilOffset + new Vector2(0f, GetHoverBob(scale));
    private bool IsPartFixed(int part) => (fixedPartsMask & (1 << part)) != 0;

    private Vector2 PickFirstDashDir(Player target)
    {
        float xDir = MathF.Abs(target.Center.X - NPC.Center.X) > 40f
            ? MathF.Sign(target.Center.X - NPC.Center.X)
            : (Main.rand.NextBool() ? 1f : -1f);

        if (Main.rand.NextBool(3))
            return new Vector2(xDir, 0f);

        float tilt = MathHelper.ToRadians(Main.rand.NextFloat(26f, 40f));
        float ySign = Main.rand.NextBool() ? 1f : -1f;
        return new Vector2(xDir * MathF.Cos(tilt), ySign * MathF.Sin(tilt)).SafeNormalize(Vector2.UnitX);
    }

    private void BuildConnectedDashSet(Vector2 anchor, float overshoot)
    {
        Vector2 p0 = NPC.Center;
        Vector2 toAnchor = anchor - p0;
        float dist0 = toAnchor.Length();
        Vector2 dir0 = dist0 > 1f ? toAnchor / dist0 : dashDirs[0];
        float len0 = MathHelper.Clamp(dist0, 260f, 820f) + overshoot;
        Vector2 p1 = p0 + dir0 * len0;

        dashStarts[0] = p0;
        dashDirs[0] = dir0;
        dashLengths[0] = len0;

        Vector2 p2;
        if (MathF.Abs(dir0.Y) < 0.25f)
        {
            float xSign = -MathF.Sign(dir0.X == 0f ? 1f : dir0.X);
            float ySign = Main.rand.NextBool() ? 1f : -1f;
            p2 = new Vector2(anchor.X + xSign * 440f, anchor.Y + ySign * 340f);
        }
        else
        {
            float dx = p1.X - anchor.X;
            float xSign = MathF.Abs(dx) > 40f ? -MathF.Sign(dx) : (Main.rand.NextBool() ? 1f : -1f);
            p2 = new Vector2(anchor.X + xSign * MathF.Max(MathF.Abs(dx), 420f), p1.Y);
        }

        Vector2 dir1 = (p2 - p1).SafeNormalize(Vector2.UnitX);
        float len1 = Vector2.Distance(p1, p2);

        dashStarts[1] = p1;
        dashDirs[1] = dir1;
        dashLengths[1] = len1;

        Vector2 toAnchor2 = anchor - p2;
        float dist2 = toAnchor2.Length();
        Vector2 dir2 = dist2 > 1f ? toAnchor2 / dist2 : -dir0;
        float len2 = dist2 + overshoot;

        dashStarts[2] = p2;
        dashDirs[2] = dir2;
        dashLengths[2] = len2;
    }

    private void ResetTrails()
    {
        trailCount = 0;
        dashTrailCount = 0;
        Array.Fill(dashOldPositions, Vector2.Zero);
    }

    private void SpawnDashRing(Vector2 center, float bodyRot)
    {
        int ringCount = 24;
        for (int i = 0; i < ringCount; i++)
        {
            float ang = MathHelper.TwoPi * (i / (float)ringCount);
            Vector2 localDir = new(MathF.Cos(ang) * 12f, MathF.Sin(ang) * 4f + 4f);
            Vector2 dir = localDir.RotatedBy(bodyRot);
            Color col = i % 3 == 0 ? new Color(220, 255, 200) : new Color(55, 255, 75);
            ParticleSystem.SpawnParticle(ParticleID.Streak, center + new Vector2(localDir.X * 1.4f, 22f).RotatedBy(bodyRot), dir, col, 1f, Main.rand.NextFloat(0.45f, 0.72f), data0: 10f);
            if (i % 2 == 0)
                ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, center + new Vector2(localDir.X, 22f).RotatedBy(bodyRot), dir * 0.5f, col, 0.9f, Main.rand.NextFloat(0.32f, 0.5f), data0: 18f, data1: 2f, data2: 9f, data3: 0.92f);
        }
    }

    private float GetHeadLeanAngle(float headBroken)
    {
        if (headBroken <= 0.005f)
            return 0f;
        float twitch = MathF.Sin(Main.GlobalTimeWrappedHourly * 17f) * 0.03f;
        return (HeadLeanDir * 0.34f + twitch) * headBroken;
    }

    private Vector2 GetHeadBrokenOffset(float headBroken, float scale) =>
        new Vector2(HeadLeanDir * 3.5f, 2.5f) * (headBroken * scale);

    private static Vector2 GetWeldHoverOffset(byte part)
    {
        float x = part switch
        {
            0 or 2 or 4 => -90f,
            1 or 3 or 5 => 90f,
            _ => 0f
        };
        return new Vector2(x, -ScreenshotFrame.BoxHeight * 0.28f);
    }

    private int CountUnfixedParts()
    {
        int count = 0;
        for (int i = 0; i < PartCount; i++)
            if (!IsPartFixed(i))
                count++;
        return count;
    }

    private byte PickRandomUnfixedPart()
    {
        byte[] remaining = new byte[PartCount];
        int count = 0;
        for (byte i = 0; i < PartCount; i++)
            if (!IsPartFixed(i))
                remaining[count++] = i;
        return count > 0 ? remaining[Main.rand.Next(count)] : (byte)0;
    }

    private void MoveMechanical(Vector2 goal, float maxSpeed, float accel, float stopRadius = 8f)
    {
        Vector2 toGoal = goal - NPC.Center;
        float dist = toGoal.Length();
        Vector2 desiredVel = dist > stopRadius ? (toGoal / dist) * MathF.Min(maxSpeed, MathF.Sqrt(2f * accel * dist)) : Vector2.Zero;

        Vector2 delta = desiredVel - NPC.velocity;
        float deltaLen = delta.Length();
        NPC.velocity = deltaLen <= accel ? desiredVel : NPC.velocity + (delta / deltaLen) * accel;
        NPC.rotation = StepAngle(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.011f, -0.14f, 0.14f), 0.024f);
    }

    private void BrakeMechanical(float decel)
    {
        float speed = NPC.velocity.Length();
        NPC.velocity = speed <= decel ? Vector2.Zero : NPC.velocity * ((speed - decel) / speed);
        NPC.rotation = StepAngle(NPC.rotation, 0f, 0.03f);
    }

    private static float StepAngle(float current, float target, float maxStep)
    {
        float diff = MathHelper.WrapAngle(target - current);
        return MathF.Abs(diff) <= maxStep ? target : current + MathF.Sign(diff) * maxStep;
    }

    private static Vector2 StepVector(Vector2 current, Vector2 target, float maxStep)
    {
        Vector2 diff = target - current;
        float len = diff.Length();
        return len <= maxStep ? target : current + (diff / len) * maxStep;
    }

    private void SpawnHologramsForAllPlayers(Player fallbackTarget)
    {
        int holoType = ModContent.NPCType<PlayerHologram>();
        float halfW = ScreenshotFrame.BoxWidth * 0.5f - 90f;
        float halfH = ScreenshotFrame.BoxHeight * 0.5f - 90f;
        int spawned = 0;

        foreach (Player p in Main.ActivePlayers)
        {
            if (p.dead || Vector2.DistanceSquared(p.Center, screenshotBoxCenter) > 4000f * 4000f)
                continue;

            SpawnSingleHologram(p, holoType, halfW, halfH);
            spawned++;
        }

        if (spawned == 0 && fallbackTarget != null && fallbackTarget.active)
            SpawnSingleHologram(fallbackTarget, holoType, halfW, halfH);
    }

    private void SpawnSingleHologram(Player target, int holoType, float halfW, float halfH)
    {
        int side = target.Center.X >= screenshotBoxCenter.X ? -1 : 1;
        Vector2 spawnPos = new(
            MathHelper.Clamp(target.Center.X + side * 260f + Main.rand.NextFloat(-40f, 40f), screenshotBoxCenter.X - halfW, screenshotBoxCenter.X + halfW),
            MathHelper.Clamp(target.Center.Y - 40f + Main.rand.NextFloat(-30f, 30f), screenshotBoxCenter.Y - halfH, screenshotBoxCenter.Y + halfH)
        );

        int classType = PlayerHologram.DetectDamageClass(target);
        int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y, holoType, ai0: NPC.whoAmI, ai1: target.whoAmI, ai2: classType);
        if (idx < Main.maxNPCs)
        {
            NPC npc = Main.npc[idx];
            if (npc.ModNPC is PlayerHologram holo)
            {
                holo.BossIndex = NPC.whoAmI;
                holo.TargetIndex = target.whoAmI;
                holo.ClassType = classType;
            }
            npc.netUpdate = true;
        }
    }

    private void UpdatePartRepairs()
    {
        byte newlyFixed = (byte)(fixedPartsMask & ~prevFixedPartsMask);
        prevFixedPartsMask = fixedPartsMask;

        for (int i = 0; i < PartCount; i++)
        {
            partFixBlend[i] = MathHelper.Lerp(partFixBlend[i], IsPartFixed(i) ? 1f : 0f, 0.24f);

            if ((newlyFixed & (1 << i)) != 0 && !Main.dedServ)
            {
                Vector2 pos = GetPartWorldPosition(i);
                SoundEngine.PlaySound(SoundID.Item37 with { Pitch = 0.25f, Volume = 0.85f }, pos);
                SpawnWeldStreaks(pos, 12);
                burstGlowAlpha = MathF.Max(burstGlowAlpha, 0.7f);

                if (i is 4 or 5)
                {
                    int side = i == 4 ? -1 : 1;
                    Vector2 sideDir = new Vector2(side * 0.74f, 0.67f).RotatedBy(NPC.rotation);
                    Vector2 burstOrigin = pos + sideDir * (14f * RenderScale);
                    for (int f = 0; f < 6; f++)
                        EmitFlame(burstOrigin + Main.rand.NextVector2Circular(4f, 4f), sideDir, Main.rand.NextFloat(5f, 8f), Main.rand.NextFloat(0.75f, 1.05f) * RenderScale, 8f, 1.3f, brightCore: f % 2 == 0);
                }
            }
        }
    }

    public Vector2 GetEyeWorldPosition()
    {
        Texture2D body = bodyTex.Value;
        float scale = RenderScale;
        float splitY = (int)(body.Height * 0.30f);
        float headBroken = 1f - partFixBlend[6];
        float headRot = NPC.rotation + GetHeadLeanAngle(headBroken);
        Vector2 neckWorld = GetBodyWorld(scale) + (new Vector2(0f, splitY - body.Height * 0.5f) * scale + GetHeadBrokenOffset(headBroken, scale)).RotatedBy(NPC.rotation);
        float eyeOffsetFromNeck = body.Height * 0.13f - splitY;
        return neckWorld + new Vector2(0f, eyeOffsetFromNeck * scale).RotatedBy(headRot);
    }

    private Vector2 GetPartWorldPosition(int part)
    {
        Texture2D body = bodyTex.Value;
        float scale = RenderScale;
        Vector2 bodyWorld = GetBodyWorld(scale);

        if (part is 4 or 5)
        {
            int thrusterSide = part == 4 ? -1 : 1;
            return bodyWorld + (new Vector2(thrusterSide * body.Width * 0.37f, body.Height * 0.205f) * scale).RotatedBy(NPC.rotation);
        }

        if (part == 6)
        {
            float splitY = (int)(body.Height * 0.30f);
            float headBroken = 1f - partFixBlend[6];
            return bodyWorld + (new Vector2(0f, splitY - body.Height * 0.5f) * scale + GetHeadBrokenOffset(headBroken, scale) * 0.5f).RotatedBy(NPC.rotation);
        }

        float armScale = scale * 1.05f;
        int side = part is 0 or 2 ? -1 : 1;
        float shoulderBroken = 1f - partFixBlend[side == -1 ? 0 : 1];
        float elbowBroken = 1f - partFixBlend[side == -1 ? 2 : 3];

        Vector2 shoulderPos = bodyWorld + (new Vector2(
            side * body.Width * MathHelper.Lerp(0.46f, 0.34f, armFoldBlend) + side * 14f * shoulderBroken,
            -body.Height * 0.16f + 16f * shoulderBroken
        ) * scale).RotatedBy(NPC.rotation);

        if (part is 0 or 1)
            return shoulderPos;

        float upperAng = side == -1 ? leftUpperAngle : rightUpperAngle;
        float foreAng = side == -1 ? leftForeAngle : rightForeAngle;
        Vector2 elbowPos = shoulderPos + upperAng.ToRotationVector2() * (joint1Tex.Value.Width * 0.70f * armScale) + new Vector2(side * 12f, 18f) * (elbowBroken * scale);
        return elbowPos + foreAng.ToRotationVector2() * (joint2Tex.Value.Width * 0.31f * armScale);
    }

    private void SpawnThrusterFlames()
    {
        if (Main.dedServ)
            return;

        Texture2D body = bodyTex.Value;
        float scale = RenderScale;
        Vector2 bodyWorld = GetBodyWorld(scale);
        bool overdrive = AIState == ActionState.ThrusterDash && AttackStep <= 2f;
        float power = 1f + MathF.Min(thrusterBoost, 2.6f) * 0.35f;
        float opacity = MathHelper.Lerp(1.55f, 0.95f, darkDepthBlend);
        float flameLife = isDashing ? 4f : (overdrive ? 5.5f : 7f);

        for (int side = -1; side <= 1; side += 2)
        {
            float sideBlend = partFixBlend[side == -1 ? 4 : 5];
            if (sideBlend <= 0.05f)
                continue;

            Vector2 sideDir = overdrive
                ? new Vector2(side * 0.12f, 0.99f).RotatedBy(NPC.rotation)
                : new Vector2(side * 0.74f, 0.67f).RotatedBy(NPC.rotation);
            Vector2 upperPos = bodyWorld + (new Vector2(side * body.Width * 0.41f, body.Height * 0.15f) * scale).RotatedBy(NPC.rotation) + sideDir * (10f * scale);
            Vector2 lowerPos = bodyWorld + (new Vector2(side * body.Width * 0.33f, body.Height * 0.26f) * scale).RotatedBy(NPC.rotation) + sideDir * (10f * scale);
            float sidePower = power * MathHelper.Lerp(0.45f, 1f, sideBlend);
            float sideOpacity = opacity * sideBlend;

            EmitFlame(upperPos, sideDir, 4.6f * sidePower, 0.68f * scale * sideBlend, flameLife, sideOpacity);
            EmitFlame(upperPos, sideDir, 3.2f * sidePower, 0.40f * scale * sideBlend, flameLife * 0.8f, sideOpacity * 1.1f, brightCore: true);

            EmitFlame(lowerPos, sideDir, 4.4f * sidePower, 0.64f * scale * sideBlend, flameLife, sideOpacity);
            EmitFlame(lowerPos, sideDir, 3.0f * sidePower, 0.38f * scale * sideBlend, flameLife * 0.8f, sideOpacity * 1.1f, brightCore: true);
        }

        Vector2 downDir = Vector2.UnitY.RotatedBy(NPC.rotation);
        Vector2 bottomNozzle = bodyWorld + (new Vector2(0f, body.Height * 0.47f) * scale).RotatedBy(NPC.rotation);

        EmitFlame(bottomNozzle + downDir * (20f * scale) + Main.rand.NextVector2Circular(5f, 1.5f), downDir, 8.8f * power, 1.85f * scale, flameLife + 1f, opacity);
        EmitFlame(bottomNozzle + downDir * (14f * scale) + Main.rand.NextVector2Circular(3.5f, 1.5f), downDir, 7.2f * power, 1.40f * scale, flameLife, opacity * 1.05f);
        EmitFlame(bottomNozzle + downDir * (10f * scale) + Main.rand.NextVector2Circular(2f, 1f), downDir, 5.4f * power, 0.95f * scale, flameLife * 0.85f, opacity * 1.15f, brightCore: true);
    }

    private void EmitFlame(Vector2 pos, Vector2 dir, float speed, float scale, float life, float opacity, bool brightCore = false)
    {
        Color color = brightCore
            ? new Color(225, 255, 225)
            : Color.Lerp(new Color(40, 255, 75), new Color(135, 255, 115), Main.rand.NextFloat());

        float spread = isDashing ? 0.03f : 0.08f;
        float inherit = isDashing ? 0.72f : 0.38f;
        Vector2 vel = dir.RotatedByRandom(spread) * (speed * Main.rand.NextFloat(0.92f, 1.08f)) + NPC.velocity * inherit;
        ParticleSystem.SpawnParticle(ParticleID.Flame, pos, vel, color, opacity, scale, data0: MathF.Max(3f, life * Main.rand.NextFloat(0.9f, 1.08f)));
    }

    private void SpawnBrokenJointSmoke()
    {
        if (Main.dedServ || fixedPartsMask == AllPartsMask)
            return;

        for (int i = 0; i < PartCount; i++)
        {
            if (IsPartFixed(i) || !Main.rand.NextBool(6))
                continue;

            Color gasColor = Color.Lerp(new Color(55, 255, 70), new Color(135, 255, 105), Main.rand.NextFloat());
            ParticleSystem.SpawnParticle(ParticleID.Gas, GetPartWorldPosition(i) + Main.rand.NextVector2Circular(10f, 10f), -Vector2.UnitY.RotatedByRandom(1.2f) * Main.rand.NextFloat(0.8f, 2.2f), gasColor, 0.9f, Main.rand.NextFloat(0.5f, 0.8f), data0: 0.03f);
        }
    }

    private void SpawnWeldStreaks(Vector2 worldPos, int count)
    {
        float scale = RenderScale;
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = worldPos + Main.rand.NextVector2Circular(5f, 5f);
            Vector2 vel = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2() * Main.rand.NextFloat(6f, 14f) + new Vector2(0f, -2f);
            Color color = Main.rand.NextBool(3) ? new Color(95, 255, 115) : new Color(255, 225, 110);
            ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, color, 1f, Main.rand.NextFloat(0.28f, 0.48f) * scale, data0: Main.rand.NextFloat(6f, 11f), data2: 0.28f);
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

    private void UpdateAnimations()
    {
        BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.22f);

        bool dashOverdrive = AIState == ActionState.ThrusterDash && AttackStep <= 2f;
        eyeGlowBlend = MathHelper.Lerp(eyeGlowBlend, (AIState == ActionState.Hologram && AttackStep <= 2f) || dashOverdrive ? 1f : 0.45f, 0.16f);
        eyeOverdriveBlend = MathHelper.Lerp(eyeOverdriveBlend, dashOverdrive ? 1f : 0f, 0.16f);
        if (eyeOverdriveBlend < 0.005f)
            eyeOverdriveBlend = 0f;

        armFoldBlend = MathHelper.Lerp(armFoldBlend, foldLimbs ? 1f : 0f, 0.20f);
        if (armFoldBlend < 0.005f)
            armFoldBlend = 0f;

        bool darkened = AIState == ActionState.Hologram && (AttackStep is 1f or 2f || (AttackStep == 0f && AttackTimer >= 25f));
        darkDepthBlend = MathHelper.Lerp(darkDepthBlend, darkened ? 1f : 0f, 0.12f);
        if (darkDepthBlend < 0.005f)
            darkDepthBlend = 0f;

        bool weldWithLeft = isWelding && (currentWeldPart is 1 or 3 or 5 || (currentWeldPart == 6 && !headLeanRight));
        bool weldWithRight = isWelding && (currentWeldPart is 0 or 2 or 4 || (currentWeldPart == 6 && headLeanRight));

        leftWeldBlend = MathHelper.Lerp(leftWeldBlend, weldWithLeft ? 1f : 0f, 0.22f);
        rightWeldBlend = MathHelper.Lerp(rightWeldBlend, weldWithRight ? 1f : 0f, 0.22f);
        if (leftWeldBlend < 0.005f) leftWeldBlend = 0f;
        if (rightWeldBlend < 0.005f) rightWeldBlend = 0f;

        if (!isWelding && weldFlash > 0f)
            weldFlash = MathF.Max(0f, weldFlash - 0.18f);
        if (burstGlowAlpha > 0f)
            burstGlowAlpha = MathF.Max(0f, burstGlowAlpha - 0.06f);

        UpdateMechArms();

        if (Main.dedServ)
            return;

        if (isDashing)
        {
            for (int i = dashOldPositions.Length - 1; i > 0; i--)
            {
                dashOldPositions[i] = dashOldPositions[i - 1];
                dashOldRotations[i] = dashOldRotations[i - 1];
            }
            dashOldPositions[0] = GetBodyWorld(RenderScale) + new Vector2(0f, bodyTex.Value.Height * 0.42f * RenderScale).RotatedBy(NPC.rotation);
            dashOldRotations[0] = NPC.rotation + MathHelper.PiOver2;
            dashTrailCount = Math.Min(dashTrailCount + 1, dashOldPositions.Length);
        }
        else if (dashTrailCount > 0)
        {
            dashTrailCount = Math.Max(0, dashTrailCount - 2);
        }

        trailAlpha = targetTrailAlpha > 0f ? MathHelper.Lerp(trailAlpha, targetTrailAlpha, 0.28f) : MathHelper.Max(0f, trailAlpha - 0.08f);
        if (trailAlpha > 0.01f)
        {
            for (int i = trail.Length - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot
            {
                WorldPos = NPC.Center + BodyRecoilOffset,
                Rotation = NPC.rotation,
                LU = leftUpperAngle,
                LF = leftForeAngle,
                LW = leftWeaponAngle,
                RU = rightUpperAngle,
                RF = rightForeAngle,
                RW = rightWeaponAngle,
                HeadBroken = 1f - partFixBlend[6],
                FoldBlend = armFoldBlend
            };
            trailCount = Math.Min(trailCount + 1, trail.Length);
        }
        else
        {
            trailCount = 0;
        }
    }

    private void UpdateMechArms()
    {
        float scale = RenderScale;
        float armScale = scale * 1.05f;
        Vector2 bodyWorld = GetBodyWorld(scale);
        float time = Main.GlobalTimeWrappedHourly;

        float lSh = 1f - partFixBlend[0];
        float rSh = 1f - partFixBlend[1];
        float lEl = 1f - partFixBlend[2];
        float rEl = 1f - partFixBlend[3];
        float velLagY = MathHelper.Clamp(-NPC.velocity.Y * 0.015f, -0.22f, 0.22f);
        float velLagX = MathHelper.Clamp(-NPC.velocity.X * 0.012f, -0.18f, 0.18f);

        float dLU = NPC.rotation + MathHelper.Pi + 0.16f + velLagY - 0.55f * lSh + (lSh > 0.05f ? MathF.Sin(time * 22f) * 0.10f * lSh : 0f);
        float dLF = NPC.rotation + MathHelper.Pi - 0.24f - 0.55f * lEl;
        float dRU = NPC.rotation - 0.16f - velLagY + 0.55f * rSh + (rSh > 0.05f ? MathF.Cos(time * 19f) * 0.10f * rSh : 0f);
        float dRF = NPC.rotation + 0.24f + 0.55f * rEl;

        Texture2D body = bodyTex.Value;
        float len1 = joint1Tex.Value.Width * 0.70f * armScale;
        float len2 = joint2Tex.Value.Width * 0.56f * armScale;

        Vector2 leftShoulder = bodyWorld + (new Vector2(-body.Width * 0.46f, -body.Height * 0.16f) * scale).RotatedBy(NPC.rotation);
        Vector2 rightShoulder = bodyWorld + (new Vector2(body.Width * 0.46f, -body.Height * 0.16f) * scale).RotatedBy(NPC.rotation);
        Vector2 leftPivot = leftShoulder + leftUpperAngle.ToRotationVector2() * len1 + leftForeAngle.ToRotationVector2() * len2;
        Vector2 rightPivot = rightShoulder + rightUpperAngle.ToRotationVector2() * len1 + rightForeAngle.ToRotationVector2() * len2;

        float dLW = aimLeftWeapon
            ? (aimTargetPos - leftPivot).ToRotation()
            : NPC.rotation + MathHelper.PiOver2 + 0.14f + velLagX + 0.35f * lEl;

        float dRW = aimRightWeapon
            ? (aimTargetPos - rightPivot).ToRotation()
            : NPC.rotation + MathHelper.PiOver2 - 0.14f + velLagX - 0.35f * rEl;

        if (armFoldBlend > 0.01f)
        {
            dLU = Utils.AngleLerp(dLU, NPC.rotation + MathHelper.PiOver2 + 0.42f, armFoldBlend);
            dLF = Utils.AngleLerp(dLF, NPC.rotation + MathHelper.PiOver2 - 0.18f, armFoldBlend);
            dLW = Utils.AngleLerp(dLW, NPC.rotation + MathHelper.PiOver2 + 0.04f, armFoldBlend);

            dRU = Utils.AngleLerp(dRU, NPC.rotation + MathHelper.PiOver2 - 0.42f, armFoldBlend);
            dRF = Utils.AngleLerp(dRF, NPC.rotation + MathHelper.PiOver2 + 0.18f, armFoldBlend);
            dRW = Utils.AngleLerp(dRW, NPC.rotation + MathHelper.PiOver2 - 0.04f, armFoldBlend);
        }

        if (leftWeldBlend > 0.01f)
            SolveWeldArm(leftShoulder, weldTargetWorld, len1, len2, (flamethrowerTex.Value.Height * 0.76f + 16f * weldRetract) * armScale, -1, leftWeldBlend, ref dLU, ref dLF, ref dLW);
        if (rightWeldBlend > 0.01f)
            SolveWeldArm(rightShoulder, weldTargetWorld, len1, len2, (gunTex.Value.Height * 0.76f + 16f * weldRetract) * armScale, 1, rightWeldBlend, ref dRU, ref dRF, ref dRW);

        float leftStep = (leftWeldBlend > 0.05f || armFoldBlend > 0.05f) ? 0.22f : 0.09f;
        float rightStep = (rightWeldBlend > 0.05f || armFoldBlend > 0.05f) ? 0.22f : 0.09f;

        leftUpperAngle = StepAngle(leftUpperAngle, dLU, leftStep);
        leftForeAngle = StepAngle(leftForeAngle, dLF, leftStep);
        leftWeaponAngle = StepAngle(leftWeaponAngle, dLW, leftStep + 0.03f);
        rightUpperAngle = StepAngle(rightUpperAngle, dRU, rightStep);
        rightForeAngle = StepAngle(rightForeAngle, dRF, rightStep);
        rightWeaponAngle = StepAngle(rightWeaponAngle, dRW, rightStep + 0.03f);
    }

    private static void SolveWeldArm(Vector2 shoulder, Vector2 targetWorld, float len1, float len2, float barrelLen, int side, float blend, ref float upperAng, ref float foreAng, ref float weaponAng)
    {
        float weldAim = (targetWorld - shoulder).ToRotation();
        Vector2 pivotGoal = targetWorld - weldAim.ToRotationVector2() * barrelLen;
        float dist = MathHelper.Clamp(Vector2.Distance(shoulder, pivotGoal), MathF.Abs(len1 - len2) + 4f, len1 + len2 - 4f);
        float cosA = MathHelper.Clamp((len1 * len1 + dist * dist - len2 * len2) / (2f * len1 * dist), -1f, 1f);
        float ikUpper = (pivotGoal - shoulder).ToRotation() + (side == -1 ? 1f : -1f) * MathF.Acos(cosA);
        float ikFore = (pivotGoal - (shoulder + ikUpper.ToRotationVector2() * len1)).ToRotation();

        upperAng = Utils.AngleLerp(upperAng, ikUpper, blend);
        foreAng = Utils.AngleLerp(foreAng, ikFore, blend);
        weaponAng = Utils.AngleLerp(weaponAng, weldAim, blend);
    }
    #endregion

    #region Drawing
    private Color StripColors(float progressOnStrip)
    {
        Color result = Color.Lerp(new Color(185, 255, 175), new Color(35, 255, 65), Utils.GetLerpValue(0f, 0.55f, progressOnStrip, true));
        result *= 1f - Utils.GetLerpValue(0f, 0.98f, progressOnStrip, true);
        result.A /= 2;
        return result * NPC.Opacity;
    }

    private float StripWidth(float progressOnStrip)
    {
        return MathHelper.Lerp(300f, 10f, progressOnStrip) * RenderScale;
    }

    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D glowBall = glowBallTexture.Value;
        float scale = RenderScale;
        Color bodyColor = Color.Lerp(drawColor, drawColor.MultiplyRGBA(new Color(95, 118, 108)), darkDepthBlend * 0.75f);
        Color glowColor = Color.Lerp(Color.White, new Color(175, 225, 195), darkDepthBlend * 0.5f);

        if (dashTrailCount > 2 && Shader != null)
        {
            spriteBatch.End();
            Shader.Apply();
            TrailStrip.PrepareStrip(dashOldPositions, dashOldRotations, StripColors, StripWidth, -screenPos, dashTrailCount, true);
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        float slowPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * (isDashing ? 20f : 4f));
        float auraIntensity = (0.32f + burstGlowAlpha * 0.45f + eyeOverdriveBlend * 0.3f) * MathHelper.Lerp(1f, 0.6f, darkDepthBlend);
        spriteBatch.Draw(glowBall, GetBodyWorld(scale) - screenPos, null, new Color(55, 255, 75, 0) * auraIntensity, 0f, glowBall.Size() * 0.5f, (MathHelper.Lerp(1.05f, 1.3f, slowPulse) + burstGlowAlpha * 0.6f + eyeOverdriveBlend * 0.35f) * scale, SpriteEffects.None, 0f);

        if (trailCount > 0 && trailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 0; i--)
            {
                float progress = 1f - (i + 1f) / (trailCount + 1f);
                TrailSnapshot s = trail[i];
                Color snapTint = isDashing
                    ? Color.Lerp(bodyColor, new Color(95, 255, 115, 0), 0.5f) * (progress * progress * 0.48f * trailAlpha)
                    : bodyColor * (progress * progress * 0.5f * trailAlpha);

                DrawMech(spriteBatch, s.WorldPos - screenPos, s.Rotation, scale, snapTint, null, s.LU, s.LF, s.LW, s.RU, s.RF, s.RW, s.HeadBroken, 0f, 0f, 0f, s.FoldBlend);
            }
        }

        DrawMech(spriteBatch, NPC.Center + BodyRecoilOffset - screenPos, NPC.rotation, scale, bodyColor, glowColor, leftUpperAngle, leftForeAngle, leftWeaponAngle, rightUpperAngle, rightForeAngle, rightWeaponAngle, 1f - partFixBlend[6], leftWeldBlend, rightWeldBlend, weldFlash, armFoldBlend);

        DrawBrokenJointGlows(spriteBatch, screenPos, glowBall, scale);

        if (AIState == ActionState.Hologram && AttackStep >= 1f)
            DrawHologramProjections(spriteBatch, screenPos, glowBall);

        DrawEyeGlow(spriteBatch, screenPos, glowBall, scale);
        return false;
    }

    private void DrawMech(SpriteBatch spriteBatch, Vector2 baseScreenPos, float bodyRot, float scale, Color drawColor, Color? glowColor, float lUpper, float lFore, float lWeapon, float rUpper, float rFore, float rWeapon, float headBroken, float lWeld, float rWeld, float currentWeldFlash, float currentFold)
    {
        Texture2D body = bodyTex.Value;
        Texture2D glowBall = glowBallTexture.Value;
        Vector2 bodyPos = baseScreenPos + new Vector2(0f, GetHoverBob(scale));

        if (glowColor.HasValue)
        {
            Vector2 glowOrigin = glowBall.Size() * 0.5f;
            float pulse = 0.85f + 0.18f * MathF.Sin(Main.GlobalTimeWrappedHourly * 24f);
            float nozzleAlpha = MathHelper.Lerp(0.85f, 0.50f, darkDepthBlend);
            float boostScale = 1f + MathF.Min(thrusterBoost, 3f) * 0.2f;

            for (int side = -1; side <= 1; side += 2)
            {
                float sideBlend = partFixBlend[side == -1 ? 4 : 5];
                if (sideBlend <= 0.02f)
                    continue;

                Vector2 sideDir = new Vector2(side * 0.74f, 0.67f).RotatedBy(bodyRot);
                Vector2 uNozzle = bodyPos + (new Vector2(side * body.Width * 0.41f, body.Height * 0.15f) * scale).RotatedBy(bodyRot) + sideDir * (4f * scale);
                Vector2 lNozzle = bodyPos + (new Vector2(side * body.Width * 0.33f, body.Height * 0.26f) * scale).RotatedBy(bodyRot) + sideDir * (4f * scale);
                spriteBatch.Draw(glowBall, uNozzle, null, new Color(65, 255, 90, 0) * (0.65f * nozzleAlpha * sideBlend), 0f, glowOrigin, 0.28f * pulse * scale * sideBlend * boostScale, SpriteEffects.None, 0f);
                spriteBatch.Draw(glowBall, lNozzle, null, new Color(65, 255, 90, 0) * (0.65f * nozzleAlpha * sideBlend), 0f, glowOrigin, 0.26f * pulse * scale * sideBlend * boostScale, SpriteEffects.None, 0f);
            }

            Vector2 bottomPos = bodyPos + new Vector2(0f, body.Height * 0.50f * scale).RotatedBy(bodyRot);
            float bottomScale = (0.72f + MathF.Min(thrusterBoost, 3f) * 0.25f) * pulse * scale;
            spriteBatch.Draw(glowBall, bottomPos, null, new Color(55, 255, 85, 0) * (0.90f * nozzleAlpha), 0f, glowOrigin, bottomScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, bottomPos, null, new Color(225, 255, 225, 0) * (0.80f * nozzleAlpha), 0f, glowOrigin, bottomScale * 0.44f, SpriteEffects.None, 0f);
        }

        bool leftFront = lWeld > 0.15f;
        bool rightFront = rWeld > 0.15f;

        if (!leftFront)
            DrawArm(spriteBatch, body, flamethrowerTex.Value, flamethrowerGlowTex.Value, bodyPos, bodyRot, -1, scale, drawColor, glowColor, lUpper, lFore, lWeapon, 1f - partFixBlend[0], 1f - partFixBlend[2], currentFold);
        if (!rightFront)
            DrawArm(spriteBatch, body, gunTex.Value, gunGlowTex.Value, bodyPos, bodyRot, 1, scale, drawColor, glowColor, rUpper, rFore, rWeapon, 1f - partFixBlend[1], 1f - partFixBlend[3], currentFold);

        DrawBodyWithHead(spriteBatch, body, bodyPos, bodyRot, scale, drawColor, glowColor, headBroken);

        if (leftFront)
            DrawArm(spriteBatch, body, flamethrowerTex.Value, flamethrowerGlowTex.Value, bodyPos, bodyRot, -1, scale, drawColor, glowColor, lUpper, lFore, lWeapon, 1f - partFixBlend[0], 1f - partFixBlend[2], currentFold);
        if (rightFront)
            DrawArm(spriteBatch, body, gunTex.Value, gunGlowTex.Value, bodyPos, bodyRot, 1, scale, drawColor, glowColor, rUpper, rFore, rWeapon, 1f - partFixBlend[1], 1f - partFixBlend[3], currentFold);

        float activeWeld = MathF.Max(lWeld, rWeld);
        if (activeWeld > 0.15f && currentWeldFlash > 0.05f)
        {
            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 weldScreen = weldTargetWorld - Main.screenPosition;
            float flashAlpha = currentWeldFlash * activeWeld;
            float time = Main.GlobalTimeWrappedHourly;

            spriteBatch.Draw(glowBall, weldScreen, null, new Color(85, 255, 105, 0) * (0.95f * flashAlpha), 0f, glowBall.Size() * 0.5f, 0.58f * scale * (0.8f + 0.35f * currentWeldFlash), SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, weldScreen, null, new Color(255, 255, 230, 0) * flashAlpha, 0f, glowBall.Size() * 0.5f, 0.28f * scale * (0.8f + 0.35f * currentWeldFlash), SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, weldScreen, null, new Color(255, 250, 195, 0) * flashAlpha, time * 18f, tear.Size() * 0.5f, new Vector2(0.18f, 1.05f) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, weldScreen, null, new Color(120, 255, 130, 0) * flashAlpha, time * 18f + MathHelper.PiOver2, tear.Size() * 0.5f, new Vector2(0.18f, 1.05f) * scale, SpriteEffects.None, 0f);
        }
    }

    private void DrawBodyWithHead(SpriteBatch spriteBatch, Texture2D body, Vector2 bodyPos, float bodyRot, float scale, Color drawColor, Color? glowColor, float headBroken)
    {
        Vector2 bodyOrigin = body.Size() * 0.5f;
        if (headBroken <= 0.005f)
        {
            spriteBatch.Draw(body, bodyPos, null, drawColor, bodyRot, bodyOrigin, scale, SpriteEffects.None, 0f);
            if (glowColor.HasValue)
                spriteBatch.Draw(bodyGlowTex.Value, bodyPos, null, glowColor.Value, bodyRot, bodyOrigin, scale, SpriteEffects.None, 0f);
            return;
        }

        int splitY = (int)(body.Height * 0.30f);
        int headLeft = (int)(body.Width * 0.16f);
        int headWidth = body.Width - headLeft * 2;

        Rectangle lowerRect = new(0, splitY, body.Width, body.Height - splitY);
        Rectangle leftMountRect = new(0, 0, headLeft, splitY);
        Rectangle rightMountRect = new(headLeft + headWidth, 0, body.Width - (headLeft + headWidth), splitY);
        Rectangle headRect = new(headLeft, 0, headWidth, Math.Min(splitY + 2, body.Height));

        Vector2 lowerOrigin = new(bodyOrigin.X, bodyOrigin.Y - splitY);
        Vector2 rightMountOrigin = new(bodyOrigin.X - (headLeft + headWidth), bodyOrigin.Y);

        Vector2 neckPos = bodyPos + (new Vector2(0f, splitY - bodyOrigin.Y) * scale + GetHeadBrokenOffset(headBroken, scale)).RotatedBy(bodyRot);
        Vector2 headOrigin = new(bodyOrigin.X - headLeft, splitY);
        float headRot = bodyRot + GetHeadLeanAngle(headBroken);

        void DrawParts(Texture2D tex, Color color)
        {
            spriteBatch.Draw(tex, bodyPos, lowerRect, color, bodyRot, lowerOrigin, scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tex, bodyPos, leftMountRect, color, bodyRot, bodyOrigin, scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tex, bodyPos, rightMountRect, color, bodyRot, rightMountOrigin, scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tex, neckPos, headRect, color, headRot, headOrigin, scale, SpriteEffects.None, 0f);
        }

        DrawParts(body, drawColor);
        if (glowColor.HasValue)
            DrawParts(bodyGlowTex.Value, glowColor.Value);
    }

    private static void DrawArm(SpriteBatch spriteBatch, Texture2D body, Texture2D weapon, Texture2D weaponGlow, Vector2 bodyPos, float bodyRot, int side, float scale, Color drawColor, Color? glowColor, float upperAngle, float foreAngle, float weaponAngle, float shoulderBroken, float elbowBroken, float foldBlend)
    {
        Texture2D joint1 = joint1Tex.Value;
        Texture2D joint2 = joint2Tex.Value;
        float armScale = scale * 1.05f;

        Vector2 shoulderPos = bodyPos + (new Vector2(
            side * body.Width * MathHelper.Lerp(0.46f, 0.34f, foldBlend) + side * 14f * shoulderBroken,
            -body.Height * 0.16f + 16f * shoulderBroken
        ) * scale).RotatedBy(bodyRot);

        Vector2 elbowPos = shoulderPos + upperAngle.ToRotationVector2() * (joint1.Width * 0.70f * armScale) + new Vector2(side * 12f, 18f) * (elbowBroken * scale);
        Vector2 weaponPivot = elbowPos + foreAngle.ToRotationVector2() * (joint2.Width * 0.56f * armScale) + new Vector2(side * 6f, 14f) * (elbowBroken * scale);

        bool flip = side == 1;
        SpriteEffects segFx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        Vector2 j1Origin = new(flip ? joint1.Width * 0.15f : joint1.Width * 0.85f, joint1.Height * 0.5f);
        float j1Rot = flip ? upperAngle : upperAngle - MathHelper.Pi;
        spriteBatch.Draw(joint1, shoulderPos, null, drawColor, j1Rot, j1Origin, armScale, segFx, 0f);
        if (glowColor.HasValue)
            spriteBatch.Draw(joint1GlowTex.Value, shoulderPos, null, glowColor.Value, j1Rot, j1Origin, armScale, segFx, 0f);

        Vector2 j2Origin = new(flip ? joint2.Width * 0.14f : joint2.Width * 0.86f, joint2.Height * 0.5f);
        float j2Rot = flip ? foreAngle : foreAngle - MathHelper.Pi;
        spriteBatch.Draw(joint2, elbowPos, null, drawColor, j2Rot, j2Origin, armScale, segFx, 0f);
        if (glowColor.HasValue && joint2GlowTex != null)
            spriteBatch.Draw(joint2GlowTex.Value, elbowPos, null, glowColor.Value, j2Rot, j2Origin, armScale, segFx, 0f);

        Vector2 wOrigin = new(weapon.Width * 0.5f, weapon.Height * 0.15f);
        float wRot = weaponAngle - MathHelper.PiOver2;
        spriteBatch.Draw(weapon, weaponPivot, null, drawColor, wRot, wOrigin, armScale, SpriteEffects.None, 0f);
        if (glowColor.HasValue)
            spriteBatch.Draw(weaponGlow, weaponPivot, null, glowColor.Value, wRot, wOrigin, armScale, SpriteEffects.None, 0f);
    }

    private void DrawEyeGlow(SpriteBatch spriteBatch, Vector2 screenPos, Texture2D glowBall, float scale)
    {
        if (eyeGlowBlend <= 0.01f)
            return;

        Vector2 eyeScreen = GetEyeWorldPosition() - screenPos;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        float time = Main.GlobalTimeWrappedHourly;
        float eyePulse = 0.5f + 0.5f * MathF.Sin(time * (14f + eyeOverdriveBlend * 14f));

        float outerSize = MathHelper.Lerp(MathHelper.Lerp(0.30f, 0.46f, eyePulse), MathHelper.Lerp(0.85f, 1.35f, eyePulse), eyeOverdriveBlend) * scale;
        float coreSize = MathHelper.Lerp(0.15f, MathHelper.Lerp(0.28f, 0.44f, eyePulse), eyeOverdriveBlend) * scale;

        if (eyeOverdriveBlend > 0.02f)
        {
            float radPulse = 0.5f + 0.5f * MathF.Sin(time * 26f);
            spriteBatch.Draw(glowBall, eyeScreen, null, new Color(40, 255, 65, 0) * (0.75f * eyeOverdriveBlend), 0f, glowOrigin, MathHelper.Lerp(1.1f, 1.65f, radPulse) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, eyeScreen, null, new Color(165, 255, 95, 0) * (0.9f * eyeOverdriveBlend), 0f, glowOrigin, MathHelper.Lerp(0.55f, 0.85f, radPulse) * scale, SpriteEffects.None, 0f);
        }

        spriteBatch.Draw(glowBall, eyeScreen, null, new Color(60, 255, 80, 0) * (0.85f * eyeGlowBlend), 0f, glowOrigin, outerSize, SpriteEffects.None, 0f);
        spriteBatch.Draw(glowBall, eyeScreen, null, new Color(230, 255, 230, 0) * (0.95f * eyeGlowBlend), 0f, glowOrigin, coreSize, SpriteEffects.None, 0f);
    }

    private void DrawBrokenJointGlows(SpriteBatch spriteBatch, Vector2 screenPos, Texture2D glowBall, float scale)
    {
        if (fixedPartsMask == AllPartsMask)
            return;

        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        float pulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 10f);

        for (int i = 0; i < PartCount; i++)
        {
            float broken = 1f - partFixBlend[i];
            if (broken <= 0.05f)
                continue;

            Vector2 pos = GetPartWorldPosition(i) - screenPos;
            spriteBatch.Draw(glowBall, pos, null, new Color(55, 255, 70, 0) * (MathHelper.Lerp(0.28f, 0.58f, pulse) * broken), 0f, glowOrigin, MathHelper.Lerp(0.22f, 0.34f, pulse) * scale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, pos, null, new Color(215, 255, 205, 0) * (0.35f * broken), 0f, glowOrigin, 0.12f * scale, SpriteEffects.None, 0f);
        }
    }

    private void DrawHologramProjections(SpriteBatch spriteBatch, Vector2 screenPos, Texture2D glowBall)
    {
        int holoType = ModContent.NPCType<PlayerHologram>();
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Rectangle unit = new(0, 0, 1, 1);
        Vector2 eyeScreen = GetEyeWorldPosition() - screenPos;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        float time = Main.GlobalTimeWrappedHourly;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.type != holoType || npc.ModNPC is not PlayerHologram holo || holo.BossIndex != NPC.whoAmI || holo.ProjectionAlpha <= 0.02f)
                continue;

            float alpha = holo.ProjectionAlpha;
            Vector2 holoScreen = npc.Center - screenPos;
            Vector2 diff = holoScreen - eyeScreen;
            float len = diff.Length();
            if (len < 4f)
                continue;

            holo.GetFrameSize(out float frameW, out float frameH);
            float halfW = frameW * 0.5f;
            float halfH = frameH * 0.5f;

            Color holoColor = holo.GetHoloColor();
            Color whiteCore = new(235, 255, 235, 0);

            spriteBatch.Draw(
                glowBall,
                Vector2.Lerp(eyeScreen, holoScreen, 0.55f),
                null,
                holoColor * (0.08f * alpha),
                diff.ToRotation(),
                glowOrigin,
                new Vector2(len * 1.12f / glowBall.Width, frameH * 1.2f / glowBall.Height),
                SpriteEffects.None,
                0f
            );

            int ringCount = 4;
            float farZ = 5.5f;
            for (int r = 0; r < ringCount; r++)
            {
                float u = (r / (float)ringCount + time * 0.7f) % 1f;
                float z = MathHelper.Lerp(farZ, 1f, u);
                float t = (1f / z - 1f / farZ) / (1f - 1f / farZ);
                Vector2 ringCenter = Vector2.Lerp(eyeScreen, holoScreen, t);
                float ringFade = MathF.Sin(u * MathHelper.Pi) * alpha;
                Color ringCol = Color.Lerp(whiteCore, holoColor, t);

                DrawProjectionBox(spriteBatch, pixel, unit, ringCenter, frameW * t, frameH * t, ringCol * (0.26f * ringFade), MathHelper.Lerp(1f, 2.2f, t));
            }

            Color rayOuter = holoColor * (0.26f * alpha);
            Color rayMid = Color.Lerp(holoColor, whiteCore, 0.35f) * (0.48f * alpha);
            Color rayCore = whiteCore * (0.78f * alpha);

            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    Vector2 corner = holoScreen + new Vector2(sx * halfW, sy * halfH);
                    DrawProjectionRay(spriteBatch, pixel, unit, eyeScreen, corner, rayOuter, rayMid, rayCore);
                    spriteBatch.Draw(glowBall, corner, null, holoColor * (0.35f * alpha), 0f, glowOrigin, 0.2f, SpriteEffects.None, 0f);
                }
            }

            spriteBatch.Draw(pixel, holoScreen - new Vector2(halfW, halfH), unit, new Color(8, 28, 15) * (0.22f * alpha), 0f, Vector2.Zero, new Vector2(frameW, frameH), SpriteEffects.None, 0f);
        }
    }

    private static void DrawProjectionRay(SpriteBatch spriteBatch, Texture2D pixel, Rectangle unit, Vector2 start, Vector2 end, Color outer, Color mid, Color core)
    {
        Vector2 diff = end - start;
        float len = diff.Length();
        if (len < 1f)
            return;

        float rot = diff.ToRotation();
        spriteBatch.Draw(pixel, start, unit, outer, rot, new Vector2(0f, 0.5f), new Vector2(len, 6f), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, start, unit, mid, rot, new Vector2(0f, 0.5f), new Vector2(len, 2.4f), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, start, unit, core, rot, new Vector2(0f, 0.5f), new Vector2(len, 1.1f), SpriteEffects.None, 0f);
    }

    private static void DrawProjectionBox(SpriteBatch spriteBatch, Texture2D pixel, Rectangle unit, Vector2 center, float width, float height, Color color, float thickness)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW, center.Y - halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW, center.Y + halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X + halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0f);
    }
    #endregion
}