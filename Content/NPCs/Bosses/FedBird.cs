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
public class FedBird : ModNPC
{
    private static readonly Asset<Texture2D> bodyTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Body");
    private static readonly Asset<Texture2D> bodyGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Body_Glow");
    private static readonly Asset<Texture2D> joint1Tex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Joint1");
    private static readonly Asset<Texture2D> joint1GlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Joint1_Glow");
    private static readonly Asset<Texture2D> joint2Tex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Joint2");
    private static readonly Asset<Texture2D> flamethrowerTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Flamethrower");
    private static readonly Asset<Texture2D> flamethrowerGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Flamethrower_Glow");
    private static readonly Asset<Texture2D> gunTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Gun");
    private static readonly Asset<Texture2D> gunGlowTex = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/MechBird_Gun_Glow");
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");
    private static Asset<Texture2D> joint2GlowTex;

    private const int PartCount = 7;
    private const byte AllPartsMask = (1 << PartCount) - 1;

    public override string Texture => "HendecamMod/Content/NPCs/Bosses/MechBird_Body";
    public override string BossHeadTexture => "HendecamMod/Content/NPCs/Bosses/FreeestBird_Head_Boss2";

    public enum ActionState
    {
        Intro,
        Chase,
        Hologram,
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
    private long collectedCopper;
    private bool hasReachedPlayer;
    private bool isWelding;
    private bool headLeanRight;
    private bool aimLeftWeapon;
    private bool aimRightWeapon;

    private byte fixedPartsMask;
    private byte prevFixedPartsMask;
    private byte currentWeldPart;
    private readonly float[] partFixBlend = new float[PartCount];

    private float eyeGlowBlend;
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

    private float targetTrailAlpha;
    private float trailAlpha;
    private int trailCount;
    private readonly TrailSnapshot[] trail = new TrailSnapshot[8];

    private readonly record struct TrailSnapshot(Vector2 WorldPos, float Rotation, float LU, float LF, float LW, float RU, float RF, float RW, float HeadBroken);

    public override void Load()
    {
        ModContent.RequestIfExists("HendecamMod/Content/NPCs/Bosses/MechBird_Joint2_Glow", out joint2GlowTex);
    }

    public override void Unload() => joint2GlowTex = null;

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
        return AIState is not (ActionState.Intro or ActionState.Hologram or ActionState.Despawn);
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(new BitsByte(hasReachedPlayer, isWelding, headLeanRight));
        writer.Write(fixedPartsMask);
        writer.Write(currentWeldPart);
        writer.Write((short)screenshotFrameIdx);
        writer.Write(HoverTimer);
        writer.WriteVector2(screenshotBoxCenter);
        writer.WriteVector2(hoverOffset);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BitsByte flags = reader.ReadByte();
        hasReachedPlayer = flags[0];
        isWelding = flags[1];
        headLeanRight = flags[2];
        fixedPartsMask = reader.ReadByte();
        currentWeldPart = reader.ReadByte();
        screenshotFrameIdx = reader.ReadInt16();
        HoverTimer = reader.ReadSingle();
        screenshotBoxCenter = reader.ReadVector2();
        hoverOffset = reader.ReadVector2();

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
        collectedCopper = 0;
        hasReachedPlayer = isWelding = aimLeftWeapon = aimRightWeapon = false;
        headLeanRight = Main.rand.NextBool();
        fixedPartsMask = Main.rand.NextBool() ? (byte)(1 << 6) : (byte)0;
        prevFixedPartsMask = fixedPartsMask;
        currentWeldPart = PickRandomUnfixedPart();

        for (int i = 0; i < PartCount; i++)
            partFixBlend[i] = IsPartFixed(i) ? 1f : 0f;

        trailCount = 0;
        trailAlpha = thrusterBoost = 1f;
        eyeGlowBlend = 0.5f;
        burstGlowAlpha = darkDepthBlend = leftWeldBlend = rightWeldBlend = weldFlash = weldRetract = 0f;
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

        weldTargetWorld = NPC.Center;
        NPC.velocity = new Vector2(0f, 30f);
        NPC.rotation = 0f;
        NPC.netUpdate = true;
    }

    public int ProjectileDamage(int damage) =>
        Main.masterMode ? (int)(damage / 3.5f) : (Main.expertMode ? (int)(damage / 2.5f) : damage);

    public override void AI()
    {
        HoverTimer++;
        isWelding = aimLeftWeapon = aimRightWeapon = false;
        weldRetract = 0f;
        targetTrailAlpha = 0f;
        thrusterBoost = MathHelper.Lerp(thrusterBoost, MathHelper.Clamp(NPC.velocity.Length() / 14f, 0f, 1.4f), 0.18f);
        NPC.dontTakeDamage = AIState is ActionState.Intro or ActionState.Hologram or ActionState.Despawn;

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
            }
        }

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

        if (AIState == ActionState.Hologram && next != ActionState.Hologram)
            ReleaseScreenshotFrame();

        AIState = next;
        aiTimer = AttackTimer = 0f;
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
    }

    private void Hologram(Player target)
    {
        float partWeldTimer = 210f;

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
        NPC.timeLeft = Math.Max(NPC.timeLeft, 600);
        aiTimer++;

        if (AttackStep == 0f)
        {
            int nearestCoinIdx = -1;
            float nearestDistSq = 1600f * 1600f;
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
                if (distSq <= 75f * 75f || NPC.Hitbox.Intersects(item.Hitbox))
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
                aimTargetPos = Main.item[nearestCoinIdx].Center;
                MoveMechanical(aimTargetPos, 26f, 1.35f, stopRadius: 0f);
            }
            else
            {
                BrakeMechanical(1.1f);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient && ((nearestCoinIdx == -1 && aiTimer >= 25f) || aiTimer >= 300f))
            {
                AttackStep = 1f;
                AttackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        AttackTimer++;
        if (AttackTimer < 25f)
        {
            BrakeMechanical(1.2f);
            thrusterBoost = MathHelper.Lerp(thrusterBoost, 1.8f, 0.16f);
        }
        else
        {
            targetTrailAlpha = 0.75f;
            thrusterBoost = 2.2f;

            if (AttackTimer == 25f)
            {
                NPC.velocity = new Vector2(0f, -26f);
                BodyRecoilOffset.Y = -10f;
                burstGlowAlpha = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.2f, Volume = 0.95f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
            else
            {
                NPC.velocity.X *= 0.88f;
                NPC.velocity.Y = MathF.Max(NPC.velocity.Y - 1.4f, -42f);
            }

            NPC.rotation = StepAngle(NPC.rotation, 0f, 0.04f);
        }

        if (AttackTimer >= 70f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            BroadcastDespawnMessage();
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    private float RenderScale => NPC.scale * MathHelper.Lerp(1f, 0.90f, darkDepthBlend);
    private float HeadLeanDir => headLeanRight ? 1f : -1f;
    private float GetHoverBob(float scale) => isWelding ? 0f : MathF.Sin(HoverTimer * 0.16f) * 2f * scale;
    private Vector2 GetBodyWorld(float scale) => NPC.Center + BodyRecoilOffset + new Vector2(0f, GetHoverBob(scale));
    private bool IsPartFixed(int part) => (fixedPartsMask & (1 << part)) != 0;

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
        Span<byte> remaining = stackalloc byte[PartCount];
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

        int idx = NPC.NewNPC(NPC.GetSource_FromAI(), (int)spawnPos.X, (int)spawnPos.Y, holoType, ai0: NPC.whoAmI, ai1: target.whoAmI, ai2: PlayerHologram.DetectDamageClass(target));
        if (idx < Main.maxNPCs)
            Main.npc[idx].netUpdate = true;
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
                        EmitFlame(burstOrigin + Main.rand.NextVector2Circular(5f, 5f), sideDir, Main.rand.NextFloat(6f, 10f), Main.rand.NextFloat(0.75f, 1.1f) * RenderScale, 16f, 1.3f, brightCore: f % 2 == 0);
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
            side * body.Width * 0.46f + side * 14f * shoulderBroken,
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
        float power = 1f + thrusterBoost * 0.45f;
        float opacity = MathHelper.Lerp(1.65f, 0.95f, darkDepthBlend);

        for (int side = -1; side <= 1; side += 2)
        {
            float sideBlend = partFixBlend[side == -1 ? 4 : 5];
            if (sideBlend <= 0.05f)
                continue;

            Vector2 sideDir = new Vector2(side * 0.74f, 0.67f).RotatedBy(NPC.rotation);
            Vector2 upperPos = bodyWorld + (new Vector2(side * body.Width * 0.41f, body.Height * 0.15f) * scale).RotatedBy(NPC.rotation) + sideDir * (14f * scale);
            Vector2 lowerPos = bodyWorld + (new Vector2(side * body.Width * 0.33f, body.Height * 0.26f) * scale).RotatedBy(NPC.rotation) + sideDir * (14f * scale);
            float sidePower = power * MathHelper.Lerp(0.45f, 1f, sideBlend);
            float sideOpacity = opacity * sideBlend;

            EmitFlame(upperPos, sideDir, 5.6f * sidePower, 0.76f * scale * sideBlend, 14f, sideOpacity);
            EmitFlame(upperPos, sideDir, 3.8f * sidePower, 0.45f * scale * sideBlend, 9f, sideOpacity * 1.1f, brightCore: true);

            EmitFlame(lowerPos, sideDir, 5.4f * sidePower, 0.72f * scale * sideBlend, 14f, sideOpacity);
            EmitFlame(lowerPos, sideDir, 3.6f * sidePower, 0.42f * scale * sideBlend, 9f, sideOpacity * 1.1f, brightCore: true);
        }

        Vector2 downDir = Vector2.UnitY.RotatedBy(NPC.rotation);
        Vector2 bottomNozzle = bodyWorld + (new Vector2(0f, body.Height * 0.47f) * scale).RotatedBy(NPC.rotation);

        EmitFlame(bottomNozzle + downDir * (26f * scale) + Main.rand.NextVector2Circular(7f, 2f), downDir, 10.5f * power, 2.15f * scale, 12f, opacity);
        EmitFlame(bottomNozzle + downDir * (20f * scale) + Main.rand.NextVector2Circular(5f, 2f), downDir, 8.6f * power, 1.65f * scale, 12f, opacity * 1.05f);
        EmitFlame(bottomNozzle + downDir * (14f * scale) + Main.rand.NextVector2Circular(3f, 1.5f), downDir, 6.4f * power, 1.10f * scale, 12f, opacity * 1.15f, brightCore: true);
    }

    private void EmitFlame(Vector2 pos, Vector2 dir, float speed, float scale, float life, float opacity, bool brightCore = false)
    {
        Color color = brightCore
            ? new Color(225, 255, 225)
            : Color.Lerp(new Color(40, 255, 75), new Color(135, 255, 115), Main.rand.NextFloat());

        Vector2 vel = dir.RotatedByRandom(0.09f) * (speed * Main.rand.NextFloat(0.90f, 1.12f)) + NPC.velocity * 0.2f;
        ParticleSystem.SpawnParticle(ParticleID.Flame, pos, vel, color, opacity, scale, data0: life * Main.rand.NextFloat(0.9f, 1.15f));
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
        string message = collectedCopper > 0
            ? $"Thank you for your valuable donation of {Main.ValueToCoins(collectedCopper)}!\nThanks to you, sand people of the third world may now receive the next barrage of missiles!"
            : "brokeass...";

        Color textColor = new(165, 255, 145);
        if (Main.netMode == NetmodeID.SinglePlayer)
            Main.NewText(message, textColor);
        else if (Main.netMode == NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(message), textColor);
    }

    private void UpdateAnimations()
    {
        BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.22f);
        eyeGlowBlend = MathHelper.Lerp(eyeGlowBlend, AIState == ActionState.Hologram && AttackStep <= 2f ? 1f : 0.45f, 0.16f);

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

        trailAlpha = targetTrailAlpha > 0f ? MathHelper.Lerp(trailAlpha, targetTrailAlpha, 0.24f) : MathHelper.Max(0f, trailAlpha - 0.08f);
        if (trailAlpha > 0.01f)
        {
            for (int i = trail.Length - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot(NPC.Center + BodyRecoilOffset, NPC.rotation, leftUpperAngle, leftForeAngle, leftWeaponAngle, rightUpperAngle, rightForeAngle, rightWeaponAngle, 1f - partFixBlend[6]);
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

        if (leftWeldBlend > 0.01f)
            SolveWeldArm(leftShoulder, weldTargetWorld, len1, len2, (flamethrowerTex.Value.Height * 0.76f + 16f * weldRetract) * armScale, -1, leftWeldBlend, ref dLU, ref dLF, ref dLW);
        if (rightWeldBlend > 0.01f)
            SolveWeldArm(rightShoulder, weldTargetWorld, len1, len2, (gunTex.Value.Height * 0.76f + 16f * weldRetract) * armScale, 1, rightWeldBlend, ref dRU, ref dRF, ref dRW);

        float leftStep = leftWeldBlend > 0.05f ? 0.22f : 0.09f;
        float rightStep = rightWeldBlend > 0.05f ? 0.22f : 0.09f;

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
    public override bool PreDraw(SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor)
    {
        Texture2D glowBall = glowBallTexture.Value;
        float scale = RenderScale;
        Color bodyColor = Color.Lerp(drawColor, drawColor.MultiplyRGBA(new Color(95, 118, 108)), darkDepthBlend * 0.75f);
        Color glowColor = Color.Lerp(Color.White, new Color(175, 225, 195), darkDepthBlend * 0.5f);

        float slowPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f);
        float auraIntensity = (0.32f + burstGlowAlpha * 0.45f) * MathHelper.Lerp(1f, 0.6f, darkDepthBlend);
        spriteBatch.Draw(glowBall, GetBodyWorld(scale) - screenPos, null, new Color(55, 255, 75, 0) * auraIntensity, 0f, glowBall.Size() * 0.5f, (MathHelper.Lerp(1.05f, 1.28f, slowPulse) + burstGlowAlpha * 0.6f) * scale, SpriteEffects.None, 0f);

        if (trailCount > 0 && trailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 0; i--)
            {
                float progress = 1f - (i + 1f) / (trailCount + 1f);
                TrailSnapshot s = trail[i];
                DrawMech(spriteBatch, s.WorldPos - screenPos, s.Rotation, scale, bodyColor * (progress * progress * 0.5f * trailAlpha), null, s.LU, s.LF, s.LW, s.RU, s.RF, s.RW, s.HeadBroken, 0f, 0f, 0f);
            }
        }

        DrawMech(spriteBatch, NPC.Center + BodyRecoilOffset - screenPos, NPC.rotation, scale, bodyColor, glowColor, leftUpperAngle, leftForeAngle, leftWeaponAngle, rightUpperAngle, rightForeAngle, rightWeaponAngle, 1f - partFixBlend[6], leftWeldBlend, rightWeldBlend, weldFlash);

        DrawBrokenJointGlows(spriteBatch, screenPos, glowBall, scale);

        if (AIState == ActionState.Hologram && AttackStep >= 1f)
            DrawHologramProjections(spriteBatch, screenPos, glowBall);

        DrawEyeGlow(spriteBatch, screenPos, glowBall, scale);
        return false;
    }

    private void DrawMech(SpriteBatch spriteBatch, Vector2 baseScreenPos, float bodyRot, float scale, Color drawColor, Color? glowColor, float lUpper, float lFore, float lWeapon, float rUpper, float rFore, float rWeapon, float headBroken, float lWeld, float rWeld, float currentWeldFlash)
    {
        Texture2D body = bodyTex.Value;
        Texture2D glowBall = glowBallTexture.Value;
        Vector2 bodyPos = baseScreenPos + new Vector2(0f, GetHoverBob(scale));

        if (glowColor.HasValue)
        {
            Vector2 glowOrigin = glowBall.Size() * 0.5f;
            float pulse = 0.85f + 0.18f * MathF.Sin(Main.GlobalTimeWrappedHourly * 24f);
            float nozzleAlpha = MathHelper.Lerp(0.85f, 0.50f, darkDepthBlend);

            for (int side = -1; side <= 1; side += 2)
            {
                float sideBlend = partFixBlend[side == -1 ? 4 : 5];
                if (sideBlend <= 0.02f)
                    continue;

                Vector2 sideDir = new Vector2(side * 0.74f, 0.67f).RotatedBy(bodyRot);
                Vector2 uNozzle = bodyPos + (new Vector2(side * body.Width * 0.41f, body.Height * 0.15f) * scale).RotatedBy(bodyRot) + sideDir * (4f * scale);
                Vector2 lNozzle = bodyPos + (new Vector2(side * body.Width * 0.33f, body.Height * 0.26f) * scale).RotatedBy(bodyRot) + sideDir * (4f * scale);
                spriteBatch.Draw(glowBall, uNozzle, null, new Color(65, 255, 90, 0) * (0.65f * nozzleAlpha * sideBlend), 0f, glowOrigin, 0.28f * pulse * scale * sideBlend, SpriteEffects.None, 0f);
                spriteBatch.Draw(glowBall, lNozzle, null, new Color(65, 255, 90, 0) * (0.65f * nozzleAlpha * sideBlend), 0f, glowOrigin, 0.26f * pulse * scale * sideBlend, SpriteEffects.None, 0f);
            }

            Vector2 bottomPos = bodyPos + new Vector2(0f, body.Height * 0.50f * scale).RotatedBy(bodyRot);
            float bottomScale = (0.72f + thrusterBoost * 0.30f) * pulse * scale;
            spriteBatch.Draw(glowBall, bottomPos, null, new Color(55, 255, 85, 0) * (0.85f * nozzleAlpha), 0f, glowOrigin, bottomScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, bottomPos, null, new Color(225, 255, 225, 0) * (0.70f * nozzleAlpha), 0f, glowOrigin, bottomScale * 0.42f, SpriteEffects.None, 0f);
        }

        bool leftFront = lWeld > 0.15f;
        bool rightFront = rWeld > 0.15f;

        if (!leftFront)
            DrawArm(spriteBatch, body, flamethrowerTex.Value, flamethrowerGlowTex.Value, bodyPos, bodyRot, -1, scale, drawColor, glowColor, lUpper, lFore, lWeapon, 1f - partFixBlend[0], 1f - partFixBlend[2]);
        if (!rightFront)
            DrawArm(spriteBatch, body, gunTex.Value, gunGlowTex.Value, bodyPos, bodyRot, 1, scale, drawColor, glowColor, rUpper, rFore, rWeapon, 1f - partFixBlend[1], 1f - partFixBlend[3]);

        DrawBodyWithHead(spriteBatch, body, bodyPos, bodyRot, scale, drawColor, glowColor, headBroken);

        if (leftFront)
            DrawArm(spriteBatch, body, flamethrowerTex.Value, flamethrowerGlowTex.Value, bodyPos, bodyRot, -1, scale, drawColor, glowColor, lUpper, lFore, lWeapon, 1f - partFixBlend[0], 1f - partFixBlend[2]);
        if (rightFront)
            DrawArm(spriteBatch, body, gunTex.Value, gunGlowTex.Value, bodyPos, bodyRot, 1, scale, drawColor, glowColor, rUpper, rFore, rWeapon, 1f - partFixBlend[1], 1f - partFixBlend[3]);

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

    private static void DrawArm(SpriteBatch spriteBatch, Texture2D body, Texture2D weapon, Texture2D weaponGlow, Vector2 bodyPos, float bodyRot, int side, float scale, Color drawColor, Color? glowColor, float upperAngle, float foreAngle, float weaponAngle, float shoulderBroken, float elbowBroken)
    {
        Texture2D joint1 = joint1Tex.Value;
        Texture2D joint2 = joint2Tex.Value;
        float armScale = scale * 1.05f;

        Vector2 shoulderPos = bodyPos + (new Vector2(
            side * body.Width * 0.46f + side * 14f * shoulderBroken,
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
        float eyePulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 16f);
        float headRot = NPC.rotation + GetHeadLeanAngle(1f - partFixBlend[6]);

        spriteBatch.Draw(glowBall, eyeScreen, null, new Color(60, 255, 80, 0) * (0.85f * eyeGlowBlend), 0f, glowOrigin, MathHelper.Lerp(0.30f, 0.46f, eyePulse) * scale, SpriteEffects.None, 0f);
        spriteBatch.Draw(glowBall, eyeScreen, null, new Color(230, 255, 230, 0) * (0.95f * eyeGlowBlend), 0f, glowOrigin, 0.15f * scale, SpriteEffects.None, 0f);

        if (eyeGlowBlend > 0.55f)
        {
            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tear.Size() * 0.5f;
            float glintStrength = Utils.GetLerpValue(0.55f, 1f, eyeGlowBlend, true);
            float glintScale = MathHelper.Lerp(0.55f, 1.15f, glintStrength) * scale;
            float rotA = headRot + MathHelper.PiOver4;
            float rotB = headRot - MathHelper.PiOver4;

            spriteBatch.Draw(tear, eyeScreen, null, new Color(75, 255, 90, 0) * glintStrength, rotA, tearOrigin, new Vector2(0.16f, 0.56f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(75, 255, 90, 0) * glintStrength, rotB, tearOrigin, new Vector2(0.16f, 0.56f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(235, 255, 230, 0) * glintStrength, rotA, tearOrigin, new Vector2(0.08f, 0.34f) * glintScale, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, eyeScreen, null, new Color(235, 255, 230, 0) * glintStrength, rotB, tearOrigin, new Vector2(0.08f, 0.34f) * glintScale, SpriteEffects.None, 0f);
        }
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

    private static void DrawProjectionRay(SpriteBatch spriteBatch, Texture2D pixel, Rectangle unit, Vector2 start, Vector2 end, Color outer, Color core)
    {
        Vector2 diff = end - start;
        float len = diff.Length();
        if (len < 1f)
            return;

        float rot = diff.ToRotation();
        spriteBatch.Draw(pixel, start, unit, outer, rot, new Vector2(0f, 0.5f), new Vector2(len, 6f), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, start, unit, core, rot, new Vector2(0f, 0.5f), new Vector2(len, 1.8f), SpriteEffects.None, 0f);
    }
    #endregion
}