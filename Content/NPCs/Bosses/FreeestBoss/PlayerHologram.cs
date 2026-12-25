using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.DamageClasses;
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
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.NPCs.Bosses.FreeestBoss;

public class PlayerHologram : ModNPC
{
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");
    public static readonly Asset<Texture2D> meleeWeaponTexture = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/HoloWeapon_Melee");
    public static readonly Asset<Texture2D> rangedWeaponTexture = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/HoloWeapon_Ranged");
    public static readonly Asset<Texture2D> rangedBowTexture = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/HoloWeapon_RangedBow");
    public static readonly Asset<Texture2D> magicWeaponTexture = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/HoloWeapon_Magic");
    public static readonly Asset<Texture2D> stupidWeaponTexture = ModContent.Request<Texture2D>("HendecamMod/Content/NPCs/Bosses/FreeestBoss/HoloWeapon_Stupid");

    public const float FrameWidth = 68f;
    public const float FrameHeight = 84f;

    public override string Texture => HendecamTextures.BlankTexturePath;

    public enum ActionState
    {
        Materialize,
        MeleeFarDash,
        MeleeCombo,
        RangedBounce,
        RangedBow,
        Magic,
        Summon,
        Stupid,
        Dissolve
    }

    private enum MeleePose : byte
    {
        Idle,
        ChargeBehind,
        SwingFollow,
        SpinBlade,
        Somersault,
        OverheadRaise,
        SlamDown
    }

    public ActionState AIState
    {
        get => (ActionState)NPC.ai[0];
        set => NPC.ai[0] = (float)value;
    }

    public ref float aiTimer => ref NPC.ai[1];
    public ref float attackTimer => ref NPC.ai[2];
    public ref float attackCount => ref NPC.ai[3];

    public int BossIndex = -1;
    public int TargetIndex = -1;
    public int ClassType;
    public float ProjectionAlpha => materializeBlend;

    private int attackCycle;
    private bool canContactDamage;
    private bool onGround;
    private bool slammedGround;
    private bool playedSpawnEffect;
    private bool hasScannedLook;
    private float materializeBlend;
    private float attackDelay;
    private float attackGlow;
    private float swordChargeGlow;
    private float aimAngle;
    private float walkCycle;
    private float weaponSwingOffset;
    private float somersaultSpin;
    private float targetTrailAlpha;
    private float trailAlpha;
    private MeleePose meleePose;
    private Vector2 dashVelocity;
    private Vector2 slamTargetPos;
    private BodyArmorLook scannedLook;

    private TrailSnapshot[] trail;
    private int trailCount;

    private struct TrailSnapshot
    {
        public Vector2 WorldPos;
        public float Rotation;
    }

    private struct BodyArmorLook
    {
        public int Head, Body, Legs, Hair, SkinVariant;
        public bool Male;
        public Color Skin, HairCol, Eye, Shirt, UnderShirt, Pants, ShoeCol;

        public static BodyArmorLook Capture(Player p) => new()
        {
            Head = p.head,
            Body = p.body,
            Legs = p.legs,
            Hair = p.hair,
            SkinVariant = p.skinVariant,
            Male = p.Male,
            Skin = p.skinColor,
            HairCol = p.hairColor,
            Eye = p.eyeColor,
            Shirt = p.shirtColor,
            UnderShirt = p.underShirtColor,
            Pants = p.pantsColor,
            ShoeCol = p.shoeColor
        };

        private static Color HoloFilter(Color c)
        {
            float lum = (c.R * 0.299f + c.G * 0.587f + c.B * 0.114f) / 255f;
            return new Color((int)(lum * 85f), (int)(lum * 228f), (int)(lum * 255f), c.A);
        }

        public void ApplyHolo(Player p, int holoDye)
        {
            p.head = Head;
            p.body = Body;
            p.legs = Legs;
            p.hair = Hair;
            p.skinVariant = SkinVariant;
            p.Male = Male;
            p.skinColor = HoloFilter(Skin);
            p.hairColor = HoloFilter(HairCol);
            p.eyeColor = new Color(210, 252, 255);
            p.shirtColor = HoloFilter(Shirt);
            p.underShirtColor = HoloFilter(UnderShirt);
            p.pantsColor = HoloFilter(Pants);
            p.shoeColor = HoloFilter(ShoeCol);
            p.hairDye = 0;
            p.cHead = p.cBody = p.cLegs = holoDye;
            p.wings = 0;
            p.back = p.front = p.shoe = p.waist = p.neck = p.face = p.balloon = p.balloonFront = p.shield = p.handon = p.handoff = -1;
        }
    }

    private struct SavedHostState
    {
        public BodyArmorLook Look;
        public int Dir, HairDye, WingFrame, ImmuneAlpha, ItemAnim, HeldProj, GrapCount, CHead, CBody, CLegs;
        public int Wings, Back, Front, Shoe, Waist, Neck, Face, Balloon, BalloonFront, Shield, HandOn, HandOff;
        public float GravDir, FullRot, HeadRot, BodyRot, LegRot, Stealth;
        public bool Invis, Dead, Ghost, Shimmer, Pulley;
        public Rectangle BodyFrame, LegFrame;
        public Player.CompositeArmData FrontArm, BackArm;

        public static SavedHostState Save(Player p) => new()
        {
            Look = BodyArmorLook.Capture(p),
            Dir = p.direction,
            HairDye = p.hairDye,
            WingFrame = p.wingFrame,
            ImmuneAlpha = p.immuneAlpha,
            ItemAnim = p.itemAnimation,
            HeldProj = p.heldProj,
            GrapCount = p.grapCount,
            CHead = p.cHead,
            CBody = p.cBody,
            CLegs = p.cLegs,
            Wings = p.wings,
            Back = p.back,
            Front = p.front,
            Shoe = p.shoe,
            Waist = p.waist,
            Neck = p.neck,
            Face = p.face,
            Balloon = p.balloon,
            BalloonFront = p.balloonFront,
            Shield = p.shield,
            HandOn = p.handon,
            HandOff = p.handoff,
            GravDir = p.gravDir,
            FullRot = p.fullRotation,
            HeadRot = p.headRotation,
            BodyRot = p.bodyRotation,
            LegRot = p.legRotation,
            Stealth = p.stealth,
            Invis = p.invis,
            Dead = p.dead,
            Ghost = p.ghost,
            Shimmer = p.shimmering,
            Pulley = p.pulley,
            BodyFrame = p.bodyFrame,
            LegFrame = p.legFrame,
            FrontArm = p.compositeFrontArm,
            BackArm = p.compositeBackArm
        };

        public void Restore(Player p)
        {
            p.head = Look.Head;
            p.body = Look.Body;
            p.legs = Look.Legs;
            p.hair = Look.Hair;
            p.skinVariant = Look.SkinVariant;
            p.Male = Look.Male;
            p.skinColor = Look.Skin;
            p.hairColor = Look.HairCol;
            p.eyeColor = Look.Eye;
            p.shirtColor = Look.Shirt;
            p.underShirtColor = Look.UnderShirt;
            p.pantsColor = Look.Pants;
            p.shoeColor = Look.ShoeCol;
            p.direction = Dir;
            p.hairDye = HairDye;
            p.wingFrame = WingFrame;
            p.immuneAlpha = ImmuneAlpha;
            p.itemAnimation = ItemAnim;
            p.heldProj = HeldProj;
            p.grapCount = GrapCount;
            p.cHead = CHead;
            p.cBody = CBody;
            p.cLegs = CLegs;
            p.wings = Wings;
            p.back = Back;
            p.front = Front;
            p.shoe = Shoe;
            p.waist = Waist;
            p.neck = Neck;
            p.face = Face;
            p.balloon = Balloon;
            p.balloonFront = BalloonFront;
            p.shield = Shield;
            p.handon = HandOn;
            p.handoff = HandOff;
            p.gravDir = GravDir;
            p.fullRotation = FullRot;
            p.headRotation = HeadRot;
            p.bodyRotation = BodyRot;
            p.legRotation = LegRot;
            p.stealth = Stealth;
            p.invis = Invis;
            p.dead = Dead;
            p.ghost = Ghost;
            p.shimmering = Shimmer;
            p.pulley = Pulley;
            p.bodyFrame = BodyFrame;
            p.legFrame = LegFrame;
            p.compositeFrontArm = FrontArm;
            p.compositeBackArm = BackArm;
        }
    }

    public static int DetectDamageClass(Player player)
    {
        if (player == null || !player.active)
            return 0;

        int held = ClassFromItem(player.HeldItem);
        if (held >= 0)
            return held;

        int bestDamage = -1;
        int bestClass = -1;
        for (int i = 0; i < 10; i++)
        {
            Item item = player.inventory[i];
            int cls = ClassFromItem(item);
            if (cls >= 0 && item.damage > bestDamage)
            {
                bestDamage = item.damage;
                bestClass = cls;
            }
        }

        if (bestClass >= 0)
            return bestClass;

        DamageClass[] classes = [DamageClass.Melee, DamageClass.Ranged, DamageClass.Magic, DamageClass.Summon, ModContent.GetInstance<StupidDamage>()];
        float bestMult = -1f;
        bestClass = 0;
        for (int i = 0; i < classes.Length; i++)
        {
            StatModifier stat = player.GetTotalDamage(classes[i]);
            float mult = stat.Additive * stat.Multiplicative;
            if (mult > bestMult)
            {
                bestMult = mult;
                bestClass = i;
            }
        }

        return bestClass;
    }

    private static int ClassFromItem(Item item)
    {
        if (item == null || item.IsAir || item.damage <= 0)
            return -1;
        if (item.CountsAsClass(ModContent.GetInstance<StupidDamage>()))
            return 4;
        if (item.CountsAsClass(DamageClass.Summon))
            return 3;
        if (item.CountsAsClass(DamageClass.Magic))
            return 2;
        if (item.CountsAsClass(DamageClass.Ranged) || item.CountsAsClass(DamageClass.Throwing))
            return 1;
        return item.CountsAsClass(DamageClass.Melee) ? 0 : -1;
    }

    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 1;
        NPCID.Sets.MPAllowedEnemies[Type] = true;
        NPCID.Sets.CantTakeLunchMoney[Type] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Confused] = true;
        NPCID.Sets.SpecificDebuffImmunity[Type][BuffID.Shimmer] = true;
    }

    public override void SetDefaults()
    {
        NPC.width = 28;
        NPC.height = 46;
        NPC.damage = 34;
        NPC.defense = 9999;
        NPC.lifeMax = 1000;
        NPC.knockBackResist = 0f;
        NPC.noGravity = true;
        NPC.noTileCollide = true;
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;
        NPC.ShowNameOnHover = false;
        NPC.aiStyle = -1;
        NPC.netAlways = true;

        trail = new TrailSnapshot[10];
        AIState = ActionState.Materialize;
    }

    public override bool CheckActive() => false;

    public override bool? DrawHealthBar(byte hbPosition, ref float scale, ref Vector2 position) => false;

    public override void ApplyDifficultyAndPlayerScaling(int numPlayers, float balance, float bossAdjustment)
    {
        NPC.damage = (int)(NPC.damage * 0.75f);
    }

    public override bool CanHitPlayer(Player target, ref int cooldownSlot)
    {
        cooldownSlot = ImmunityCooldownID.Bosses;
        return AIState is not (ActionState.Materialize or ActionState.Dissolve) && canContactDamage;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write((short)BossIndex);
        writer.Write((sbyte)TargetIndex);
        writer.Write((byte)ClassType);
        writer.Write((byte)attackCycle);
        writer.Write((byte)meleePose);
        writer.Write(new BitsByte(canContactDamage, onGround, slammedGround));
        writer.Write(attackDelay);
        writer.Write(aimAngle);
        writer.WriteVector2(dashVelocity);
        writer.WriteVector2(slamTargetPos);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        BossIndex = reader.ReadInt16();
        TargetIndex = reader.ReadSByte();
        ClassType = reader.ReadByte();
        attackCycle = reader.ReadByte();
        meleePose = (MeleePose)reader.ReadByte();
        BitsByte flags = reader.ReadByte();
        canContactDamage = flags[0];
        onGround = flags[1];
        slammedGround = flags[2];
        attackDelay = reader.ReadSingle();
        aimAngle = reader.ReadSingle();
        dashVelocity = reader.ReadVector2();
        slamTargetPos = reader.ReadVector2();
    }

    public override void OnSpawn(IEntitySource source)
    {
        int aiBoss = (int)NPC.ai[0];
        if (BossIndex < 0 && aiBoss >= 0 && aiBoss < Main.maxNPCs && Main.npc[aiBoss].active && Main.npc[aiBoss].type == ModContent.NPCType<FedBird>())
        {
            BossIndex = aiBoss;
            TargetIndex = (int)NPC.ai[1];
            ClassType = (int)NPC.ai[2];
        }

        AIState = ActionState.Materialize;
        aiTimer = attackTimer = attackCount = 0f;
        attackCycle = 0;
        meleePose = MeleePose.Idle;
        canContactDamage = onGround = slammedGround = playedSpawnEffect = hasScannedLook = false;
        materializeBlend = attackDelay = attackGlow = swordChargeGlow = weaponSwingOffset = somersaultSpin = targetTrailAlpha = trailAlpha = 0f;
        trailCount = 0;
        NPC.netUpdate = true;
    }

    public int ProjectileDamage(int damage) =>
        Main.masterMode ? (int)(damage / 3.5f) : (Main.expertMode ? (int)(damage / 2.5f) : damage);

    public void GetFrameSize(out float width, out float height)
    {
        float t = MathHelper.SmoothStep(0f, 1f, materializeBlend);
        width = MathHelper.Lerp(16f, FrameWidth, t);
        height = MathHelper.Lerp(22f, FrameHeight, t);
    }

    public Color GetHoloColor() => new(55, 225, 255, 0);

    public Color GetHoloSolidColor() => new(75, 228, 255);

    public override void AI()
    {
        NPC.timeLeft = Math.Max(NPC.timeLeft, 600);
        NPC.dontTakeDamage = true;
        NPC.chaseable = false;

        if (!Main.dedServ)
            Lighting.AddLight(NPC.Center, 0.35f * materializeBlend, 1.05f * materializeBlend, 1.25f * materializeBlend);

        if (!hasScannedLook)
        {
            Player scanSource = TargetIndex >= 0 && TargetIndex < Main.maxPlayers && Main.player[TargetIndex].active ? Main.player[TargetIndex] : Main.LocalPlayer;
            if (scanSource != null && scanSource.active)
            {
                scannedLook = BodyArmorLook.Capture(scanSource);
                hasScannedLook = true;
            }
        }

        if (!playedSpawnEffect)
        {
            playedSpawnEffect = true;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.3f, Volume = 0.85f }, NPC.Center);
                for (int i = 0; i < 8; i++)
                    EmitGlowy(NPC.Center + Main.rand.NextVector2Circular(16f, 24f), Main.rand.NextVector2Circular(3.5f, 3.5f) + new Vector2(0f, -1.5f), Main.rand.NextFloat(0.28f, 0.5f), 22f);
            }
        }

        if (BossIndex < 0)
            TryBindActiveBoss();

        if (BossIndex >= 0)
        {
            bool bossHealing = BossIndex < Main.maxNPCs
                && Main.npc[BossIndex].active
                && Main.npc[BossIndex].type == ModContent.NPCType<FedBird>()
                && Main.npc[BossIndex].ai[0] == (float)FedBird.ActionState.Hologram
                && Main.npc[BossIndex].ai[3] < 3f;

            if (!bossHealing && AIState != ActionState.Dissolve)
                SwitchState(ActionState.Dissolve, delay: 0f);
        }

        if (attackGlow > 0f)
            attackGlow = MathF.Max(0f, attackGlow - 0.055f);

        weaponSwingOffset = MathHelper.Lerp(weaponSwingOffset, 0f, 0.16f);
        swordChargeGlow = MathF.Max(0f, swordChargeGlow - 0.1f);
        canContactDamage = false;
        meleePose = MeleePose.Idle;
        targetTrailAlpha = 0f;

        if (AIState == ActionState.Dissolve)
        {
            Dissolve();
            UpdateTrail();
            return;
        }

        Player target = ResolveTarget();
        if (target == null)
        {
            NPC.velocity *= 0.9f;
            UpdateTrail();
            return;
        }

        bool lockFacing = (AIState == ActionState.MeleeFarDash && attackTimer >= 8f && attackTimer <= 50f)
            || (AIState == ActionState.MeleeCombo && attackCount >= 1f && attackTimer >= 8f)
            || (AIState == ActionState.RangedBounce && attackTimer >= 16f && attackTimer <= 48f)
            || (AIState == ActionState.RangedBow && attackCount < 5f && attackTimer >= 22f && attackTimer <= 56f);

        if (!lockFacing && MathF.Abs(target.Center.X - NPC.Center.X) > 10f)
            NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;

        bool spinning = false;

        if (AIState == ActionState.Materialize)
        {
            Materialize();
        }
        else if (attackDelay > 0f)
        {
            materializeBlend = 1f;
            attackDelay--;
            aimAngle = (target.Center - NPC.Center).ToRotation();
            MoveGrounded(target, 145f, 4.4f);
        }
        else
        {
            materializeBlend = 1f;
            switch (AIState)
            {
                case ActionState.MeleeFarDash: MeleeFarDash(target); break;
                case ActionState.MeleeCombo: MeleeCombo(target, ref spinning); break;
                case ActionState.RangedBounce: RangedBounce(target); break;
                case ActionState.RangedBow: RangedBow(target); break;
                case ActionState.Magic: Magic(target); break;
                case ActionState.Summon: Summon(target); break;
                case ActionState.Stupid: Stupid(target); break;
            }
        }

        if (spinning)
        {
            NPC.rotation = somersaultSpin;
        }
        else if (onGround)
        {
            NPC.rotation = MathHelper.Lerp(MathHelper.WrapAngle(NPC.rotation), 0f, 0.25f);
            walkCycle = MathF.Abs(NPC.velocity.X) > 0.35f ? walkCycle + MathF.Abs(NPC.velocity.X) * 0.09f : 0f;
        }
        else
        {
            NPC.rotation = MathHelper.Lerp(MathHelper.WrapAngle(NPC.rotation), MathHelper.Clamp(NPC.velocity.X * 0.022f, -0.22f, 0.22f), 0.14f);
        }

        if (NPC.velocity.LengthSquared() > 100f)
            targetTrailAlpha = MathF.Max(targetTrailAlpha, 0.65f);

        ClampToScreenshotBox();
        UpdateTrail();
    }

    #region Attacks
    public void Materialize()
    {
        aiTimer++;
        materializeBlend = MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(0f, 45f, aiTimer, true));
        NPC.velocity.X *= 0.85f;
        ApplyGravityAndGround(allowPlatforms: true);

        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            Vector2 pos = NPC.position + new Vector2(Main.rand.NextFloat(NPC.width), Main.rand.NextFloat(NPC.height));
            EmitGlowy(pos, new Vector2(Main.rand.NextFloat(-1.2f, 1.2f), Main.rand.NextFloat(-2.6f, -0.6f)), Main.rand.NextFloat(0.22f, 0.42f), 18f);
        }

        if (aiTimer >= 45f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            ActionState next = ClassType switch
            {
                0 => ActionState.MeleeFarDash,
                1 => ActionState.RangedBounce,
                2 => ActionState.Magic,
                3 => ActionState.Summon,
                _ => ActionState.Stupid
            };
            SwitchState(next, delay: 40f);
        }
    }

    public void MeleeFarDash(Player target)
    {
        int dashCount = 3;
        float telegraphTick = 8f;
        float dashTick = 32f;
        float swingTick = 35f;
        float dashEndTick = 50f;
        float stepEndTick = 72f;

        aiTimer++;
        attackTimer++;

        if (attackTimer < dashTick)
        {
            meleePose = MeleePose.ChargeBehind;
            swordChargeGlow = Utils.GetLerpValue(0f, dashTick, attackTimer, true);
            NPC.velocity *= 0.82f;
            if (onGround)
                onGround = TrySnapToFloor(allowPlatforms: true);

            if (attackTimer < telegraphTick)
                aimAngle = (target.Center - NPC.Center).ToRotation();

            if (attackTimer == telegraphTick)
            {
                Vector2 toTarget = target.Center - NPC.Center;
                float dist = toTarget.Length();
                Vector2 dir = dist > 1f ? toTarget / dist : Vector2.UnitX * (NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection);
                aimAngle = dir.ToRotation();
                dashVelocity = dir * MathHelper.Clamp((dist + 240f) / 15f, 24f, 35f);
                NPC.spriteDirection = dir.X >= 0f ? 1 : -1;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.25f + attackCount * 0.12f, Volume = 0.75f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir, ModContent.ProjectileType<HoloSwordTelegraph>(), 0, 0f, -1, 0f, MathHelper.Clamp(dist + 220f, 240f, 520f), dashTick - telegraphTick);
                    NPC.netUpdate = true;
                }
            }

            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
                Vector2 offset = Main.rand.NextVector2CircularEdge(26f, 26f);
                EmitGlowy(NPC.Center + new Vector2(-dir * 24f, -4f) + offset, -offset * 0.11f, Main.rand.NextFloat(0.22f, 0.38f), 14f);
            }
        }
        else if (attackTimer <= dashEndTick)
        {
            onGround = false;
            canContactDamage = true;
            targetTrailAlpha = 1f;
            meleePose = MeleePose.SwingFollow;

            if (attackTimer == dashTick)
            {
                NPC.velocity = dashVelocity;
                attackGlow = swordChargeGlow = 1f;
                weaponSwingOffset = NPC.spriteDirection * 1.45f;

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.1f + attackCount * 0.08f, Volume = 0.95f }, NPC.Center);
                    Vector2 backDir = -dashVelocity.SafeNormalize(Vector2.UnitX);
                    for (int i = 0; i < 8; i++)
                        EmitStreak(NPC.Center + Main.rand.NextVector2Circular(10f, 14f), backDir.RotatedByRandom(0.55f) * Main.rand.NextFloat(6f, 14f), Main.rand.NextFloat(0.42f, 0.68f));
                    for (int i = 0; i < 4; i++)
                        EmitGas(NPC.Center + Main.rand.NextVector2Circular(12f, 14f), backDir.RotatedByRandom(0.7f) * Main.rand.NextFloat(1.5f, 4f), Main.rand.NextFloat(0.55f, 0.85f));
                    for (int i = 0; i < 5; i++)
                        EmitGlowy(NPC.Center + Main.rand.NextVector2Circular(10f, 14f), backDir.RotatedByRandom(0.6f) * Main.rand.NextFloat(2f, 6f), Main.rand.NextFloat(0.32f, 0.55f), 20f);
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
            else
            {
                NPC.velocity *= 0.97f;
                if (!Main.dedServ)
                {
                    Vector2 trailVel = -NPC.velocity * Main.rand.NextFloat(0.12f, 0.28f) + Main.rand.NextVector2Circular(2f, 2f);
                    EmitStreak(NPC.Center + Main.rand.NextVector2Circular(10f, 16f), trailVel, Main.rand.NextFloat(0.35f, 0.58f));
                    if (Main.rand.NextBool(2))
                        EmitGlowy(NPC.Center + Main.rand.NextVector2Circular(10f, 14f), trailVel * 0.4f, Main.rand.NextFloat(0.24f, 0.42f), 16f);
                }
            }

            if (attackTimer == swingTick)
            {
                attackGlow = 1f;
                float swingDir = (int)attackCount % 2 == 0 ? NPC.spriteDirection : -NPC.spriteDirection;
                weaponSwingOffset = swingDir * 1.6f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item1 with { Pitch = 0.15f, Volume = 0.95f }, NPC.Center);

                SpawnMeleeSwing(aimAngle, swingDir, 44f, 0.9f, MathHelper.Pi * 1.25f, ProjectileDamage(36));
            }
        }
        else
        {
            meleePose = MeleePose.SwingFollow;
            NPC.velocity.X *= 0.82f;
            ApplyGravityAndGround(allowPlatforms: true);
        }

        if (attackTimer >= stepEndTick && Main.netMode != NetmodeID.MultiplayerClient)
        {
            attackTimer = 0f;
            attackCount++;
            if (attackCount >= dashCount)
                SwitchState(ActionState.MeleeCombo, delay: 65f);
            else
                NPC.netUpdate = true;
        }
    }

    public void MeleeCombo(Player target, ref bool spinning)
    {
        aiTimer++;
        attackTimer++;

        if (attackCount == 0f)
        {
            MoveGrounded(target, 115f, 5.2f);
            if (Main.netMode != NetmodeID.MultiplayerClient && ((attackTimer >= 12f && Vector2.Distance(NPC.Center, target.Center) <= 200f) || attackTimer >= 55f))
            {
                attackCount = 1f;
                attackTimer = 0f;
                slammedGround = false;
                NPC.netUpdate = true;
            }
            return;
        }

        if (attackCount == 1f)
        {
            float swingTick = 14f;
            if (attackTimer < swingTick)
            {
                meleePose = MeleePose.ChargeBehind;
                swordChargeGlow = Utils.GetLerpValue(0f, swingTick, attackTimer, true) * 0.7f;
                aimAngle = (target.Center - NPC.Center).ToRotation();
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                NPC.velocity.X *= 0.84f;
                ApplyGravityAndGround(allowPlatforms: true);
            }
            else
            {
                meleePose = MeleePose.SwingFollow;
                canContactDamage = attackTimer <= 26f;
                targetTrailAlpha = 0.8f;

                if (attackTimer == swingTick)
                {
                    Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                    aimAngle = dir.ToRotation();
                    NPC.spriteDirection = dir.X >= 0f ? 1 : -1;
                    NPC.velocity = new Vector2(dir.X * 12f, onGround ? 0f : dir.Y * 6f);
                    attackGlow = 1f;
                    weaponSwingOffset = NPC.spriteDirection * 1.6f;

                    if (!Main.dedServ)
                    {
                        SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.05f, Volume = 0.9f }, NPC.Center);
                        for (int i = 0; i < 6; i++)
                            EmitStreak(NPC.Center + Main.rand.NextVector2Circular(10f, 12f), (-dir).RotatedByRandom(0.6f) * Main.rand.NextFloat(5f, 11f), Main.rand.NextFloat(0.35f, 0.55f));
                        for (int i = 0; i < 4; i++)
                            EmitGlowy(NPC.Center + dir * 14f, dir.RotatedByRandom(0.9f) * Main.rand.NextFloat(2f, 5f), Main.rand.NextFloat(0.28f, 0.45f), 18f);
                    }

                    SpawnMeleeSwing(aimAngle, NPC.spriteDirection, 42f, 0.82f, MathHelper.Pi * 1.15f, ProjectileDamage(32));
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity.X *= 0.90f;
                    ApplyGravityAndGround(allowPlatforms: true);
                }
            }

            if (attackTimer >= 35f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackCount = 2f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }
            return;
        }

        if (attackCount == 2f)
        {
            float spinTick = 10f;
            if (attackTimer < spinTick)
            {
                meleePose = MeleePose.ChargeBehind;
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                NPC.velocity.X *= 0.82f;
                ApplyGravityAndGround(allowPlatforms: true);
            }
            else
            {
                int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
                meleePose = MeleePose.SpinBlade;
                canContactDamage = attackTimer <= 28f;
                targetTrailAlpha = 0.85f;

                if (attackTimer == spinTick)
                {
                    Vector2 dirVec = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX * dir);
                    aimAngle = dirVec.ToRotation();
                    NPC.velocity = new Vector2(dirVec.X * 8.5f, onGround ? -3.2f : dirVec.Y * 4.5f);
                    onGround = false;
                    attackGlow = 1f;

                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.22f, Volume = 0.95f }, NPC.Center);

                    SpawnMeleeSwing(aimAngle, -dir, 48f, 0.88f, MathHelper.TwoPi, ProjectileDamage(34));
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity.X *= 0.93f;
                    ApplyGravityAndGround(allowPlatforms: true);
                }

                weaponSwingOffset = -dir * Utils.GetLerpValue(spinTick, 34f, attackTimer, true) * MathHelper.TwoPi * 1.4f;

                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    Vector2 radial = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
                    EmitStreak(NPC.Center + radial * 24f, radial * Main.rand.NextFloat(4f, 9f), Main.rand.NextFloat(0.32f, 0.52f));
                    EmitGlowy(NPC.Center + radial * 22f, radial * Main.rand.NextFloat(1.5f, 4f), Main.rand.NextFloat(0.24f, 0.42f), 16f);
                }
            }

            if (attackTimer >= 34f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackCount = 3f;
                attackTimer = 0f;
                somersaultSpin = 0f;
                NPC.netUpdate = true;
            }
            return;
        }

        if (attackCount == 3f)
        {
            float vaultTick = 10f;
            float spinDuration = 26f;

            if (attackTimer < vaultTick)
            {
                meleePose = MeleePose.ChargeBehind;
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                NPC.velocity.X *= 0.84f;
                ApplyGravityAndGround(allowPlatforms: true);
            }
            else
            {
                onGround = false;
                spinning = true;
                meleePose = MeleePose.Somersault;
                canContactDamage = attackTimer <= vaultTick + spinDuration - 2f;
                targetTrailAlpha = 0.95f;
                int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;

                if (attackTimer == vaultTick)
                {
                    float dx = MathHelper.Clamp((target.Center.X - NPC.Center.X) * 0.042f, -8.5f, 8.5f);
                    if (MathF.Abs(dx) < 4.5f)
                        dx = dir * 5.5f;

                    NPC.velocity = new Vector2(dx, -12.5f);
                    aimAngle = dir == 1 ? 0f : MathHelper.Pi;
                    attackGlow = 1f;

                    if (!Main.dedServ)
                        SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.35f, Volume = 0.95f }, NPC.Center);

                    SpawnMeleeSwing(aimAngle, dir, 54f, 0.9f, MathHelper.TwoPi, ProjectileDamage(34));
                    if (Main.netMode != NetmodeID.MultiplayerClient)
                        NPC.netUpdate = true;
                }
                else
                {
                    NPC.velocity.X *= 0.97f;
                    NPC.velocity.Y += 0.35f;
                }

                somersaultSpin = MathHelper.SmoothStep(0f, MathHelper.TwoPi * dir, Utils.GetLerpValue(vaultTick, vaultTick + spinDuration, attackTimer, true));

                if (!Main.dedServ && Main.rand.NextBool(2))
                {
                    Vector2 tangent = (somersaultSpin + MathHelper.PiOver2 * dir).ToRotationVector2();
                    EmitStreak(NPC.Center + Main.rand.NextVector2Circular(16f, 16f), tangent * Main.rand.NextFloat(4f, 8f), Main.rand.NextFloat(0.32f, 0.5f));
                }
            }

            if (attackTimer >= 40f && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackCount = 4f;
                attackTimer = 0f;
                slammedGround = false;
                NPC.rotation = 0f;
                NPC.netUpdate = true;
            }
            return;
        }

        float lockTick = 10f;
        float slamTick = 30f;

        if (attackTimer < slamTick)
        {
            meleePose = MeleePose.OverheadRaise;
            swordChargeGlow = Utils.GetLerpValue(0f, slamTick, attackTimer, true);
            NPC.velocity *= 0.78f;

            if (attackTimer < lockTick)
            {
                NPC.spriteDirection = target.Center.X >= NPC.Center.X ? 1 : -1;
                aimAngle = (target.Center - NPC.Center).ToRotation();
            }

            if (attackTimer == lockTick)
            {
                slamTargetPos = target.Center;
                Vector2 dir = (slamTargetPos - NPC.Center).SafeNormalize(Vector2.UnitY);
                aimAngle = dir.ToRotation();
                dashVelocity = dir * 26f;
                NPC.spriteDirection = dir.X >= 0f ? 1 : -1;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.45f, Volume = 0.8f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, dir, ModContent.ProjectileType<HoloSwordTelegraph>(), 0, 0f, -1, 0f, 360f, slamTick - lockTick);
                    NPC.netUpdate = true;
                }
            }

            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Vector2 offset = Main.rand.NextVector2CircularEdge(28f, 28f);
                EmitGlowy(NPC.Center + new Vector2(0f, -26f) + offset, -offset * 0.12f, Main.rand.NextFloat(0.25f, 0.45f), 14f);
            }
            return;
        }

        if (!slammedGround)
        {
            meleePose = MeleePose.SlamDown;
            canContactDamage = true;
            onGround = false;
            targetTrailAlpha = 1f;

            if (attackTimer == slamTick)
            {
                int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
                NPC.velocity = dashVelocity;
                attackGlow = swordChargeGlow = 1f;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = -0.25f, Volume = 1f }, NPC.Center);

                SpawnMeleeSwing(aimAngle, dir, 50f, 0.98f, MathHelper.Pi * 1.2f, ProjectileDamage(38));
                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
            else
            {
                NPC.velocity.Y = MathF.Min(NPC.velocity.Y + 0.5f, 28f);
                if (!Main.dedServ)
                {
                    Vector2 back = -NPC.velocity * Main.rand.NextFloat(0.12f, 0.26f) + Main.rand.NextVector2Circular(2.5f, 2.5f);
                    EmitStreak(NPC.Center + Main.rand.NextVector2Circular(12f, 14f), back, Main.rand.NextFloat(0.42f, 0.65f));
                }
            }

            bool pastTarget = NPC.Center.Y >= slamTargetPos.Y - 12f || Vector2.DistanceSquared(NPC.Center, slamTargetPos) <= 42f * 42f;
            bool landed = attackTimer > slamTick + 2f && TrySnapToFloor(allowPlatforms: pastTarget);

            if (landed || attackTimer >= slamTick + 24f)
            {
                slammedGround = true;
                onGround = landed;
                attackTimer = 100f;
                NPC.velocity = Vector2.Zero;
                attackGlow = 1f;

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item14 with { Pitch = 0.1f, Volume = 0.9f }, NPC.Bottom);
                    for (int i = 0; i < 14; i++)
                    {
                        float side = i % 2 == 0 ? 1f : -1f;
                        EmitStreak(NPC.Bottom + new Vector2(Main.rand.NextFloat(-14f, 14f), -4f), new Vector2(side * Main.rand.NextFloat(5f, 13f), Main.rand.NextFloat(-6.5f, -1.5f)), Main.rand.NextFloat(0.4f, 0.7f));
                    }
                    for (int i = 0; i < 12; i++)
                    {
                        float side = i % 2 == 0 ? 1f : -1f;
                        EmitGas(NPC.Bottom + new Vector2(Main.rand.NextFloat(-18f, 18f), -6f), new Vector2(side * Main.rand.NextFloat(1.8f, 6.5f), Main.rand.NextFloat(-2.4f, -0.3f)), Main.rand.NextFloat(0.65f, 1.15f));
                    }
                    for (int i = 0; i < 8; i++)
                    {
                        float side = i % 2 == 0 ? 1f : -1f;
                        EmitGlowy(NPC.Bottom + new Vector2(Main.rand.NextFloat(-12f, 12f), -6f), new Vector2(side * Main.rand.NextFloat(2.5f, 7.5f), Main.rand.NextFloat(-4.5f, -1f)), Main.rand.NextFloat(0.35f, 0.6f), 24f);
                    }
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                    NPC.netUpdate = true;
            }
            return;
        }

        meleePose = MeleePose.SlamDown;
        NPC.velocity.X *= 0.82f;
        ApplyGravityAndGround(allowPlatforms: true);

        if (attackTimer >= 140f && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.MeleeFarDash, delay: 90f);
    }

    public void RangedBounce(Player target)
    {
        int totalShots = 3;
        float telegraphTick = 20f;
        float shootTick = 50f;
        float longDelayEndTick =200f;
        float finalEndTick = 75f;

        aiTimer++;
        attackTimer++;
        MoveGrounded(target, 155f, 4.4f);

        if (attackTimer < telegraphTick || attackTimer > shootTick)
            aimAngle = (target.Center - NPC.Center).ToRotation();

        if (attackTimer == telegraphTick)
        {
            Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
            aimAngle = dir.ToRotation();
            NPC.spriteDirection = dir.X >= 0f ? 1 : -1;

            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.35f, Volume = 0.75f }, NPC.Center);

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 muzzle = NPC.Center + dir * 20f;
                float rayLen = TryGetLockedBoxCenter(out Vector2 boxCenter) ? HoloBullet.GetDistanceToBoxEdge(muzzle, dir, boxCenter) : 1600f;
                Projectile.NewProjectile(NPC.GetSource_FromAI(), muzzle, dir, ModContent.ProjectileType<HoloBouncyTelegraph>(), 0, 0f, -1, 0f, rayLen, shootTick - telegraphTick);
                NPC.netUpdate = true;
            }
        }

        if (attackTimer == shootTick)
        {
            attackGlow = 1f;
            Vector2 dir = aimAngle.ToRotationVector2();
            Vector2 muzzle = NPC.Center + dir * 20f;
            NPC.velocity.X -= dir.X * 4f;

            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item40 with { Pitch = 0.1f, Volume = 0.9f }, muzzle);
                for (int i = 0; i < 6; i++)
                    EmitStreak(muzzle, dir.RotatedByRandom(0.5f) * Main.rand.NextFloat(5f, 10f), Main.rand.NextFloat(0.32f, 0.5f));
                for (int i = 0; i < 5; i++)
                    EmitGlowy(muzzle, dir.RotatedByRandom(0.6f) * Main.rand.NextFloat(2f, 5.5f), Main.rand.NextFloat(0.28f, 0.45f), 18f);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Projectile.NewProjectile(NPC.GetSource_FromAI(), muzzle, dir * 13.5f, ModContent.ProjectileType<HoloBullet>(), ProjectileDamage(34), 0f, -1, BossIndex);
                NPC.netUpdate = true;
            }
        }

        float cycleEnd = attackCount + 1 < totalShots ? longDelayEndTick : finalEndTick;
        if (attackTimer >= cycleEnd && Main.netMode != NetmodeID.MultiplayerClient)
        {
            attackTimer = 0f;
            attackCount++;

            if (attackCount >= totalShots)
                SwitchState(ActionState.RangedBow, delay: 120f);
            else
                NPC.netUpdate = true;
        }
    }

    public void RangedBow(Player target)
    {
        int totalVolleys = 5;
        int arrowCount = 3;
        float spreadRad = MathHelper.ToRadians(45f);
        float telegraphTick = 20f;
        float shootTick = 40f;
        float volleyEndTick = 50f;

        aiTimer++;
        attackTimer++;

        if (attackCount < totalVolleys)
        {
            MoveGrounded(target, 160f, 4.5f);

            if (attackTimer < telegraphTick || attackTimer > shootTick)
                aimAngle = (target.Center - NPC.Center).ToRotation();

            if (attackTimer == telegraphTick)
            {
                Vector2 dir = (target.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                aimAngle = dir.ToRotation();
                NPC.spriteDirection = dir.X >= 0f ? 1 : -1;

                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.35f, Volume = 0.65f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    bool hasBox = TryGetLockedBoxCenter(out Vector2 boxCenter);
                    int teleType = ModContent.ProjectileType<HoloBouncyTelegraph>();

                    for (int i = 0; i < arrowCount; i++)
                    {
                        float frac = arrowCount > 1 ? (i / (float)(arrowCount - 1)) - 0.5f : 0f;
                        float angle = aimAngle + frac * spreadRad;
                        Vector2 arrowDir = angle.ToRotationVector2();
                        Vector2 spawnPos = NPC.Center + arrowDir * 18f;
                        float rayLen = hasBox ? HoloBullet.GetDistanceToBoxEdge(spawnPos, arrowDir, boxCenter) : 1600f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, arrowDir, teleType, 0, 0f, -1, 0f, rayLen, shootTick - telegraphTick);
                    }

                    NPC.netUpdate = true;
                }
            }

            if (attackTimer == shootTick)
            {
                attackGlow = 1f;
                Vector2 centerDir = aimAngle.ToRotationVector2();
                NPC.velocity.X -= centerDir.X * 3f;

                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item5 with { Pitch = 0.1f, Volume = 0.9f }, NPC.Center);
                    for (int i = 0; i < 6; i++)
                        EmitStreak(NPC.Center + centerDir * 18f, centerDir.RotatedByRandom(0.55f) * Main.rand.NextFloat(5f, 10f), Main.rand.NextFloat(0.32f, 0.5f));
                    for (int i = 0; i < 4; i++)
                        EmitGlowy(NPC.Center + centerDir * 18f, centerDir.RotatedByRandom(0.6f) * Main.rand.NextFloat(2f, 5f), Main.rand.NextFloat(0.28f, 0.42f), 16f);
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int arrowType = ModContent.ProjectileType<HoloArrow>();

                    for (int i = 0; i < arrowCount; i++)
                    {
                        float frac = arrowCount > 1 ? (i / (float)(arrowCount - 1)) - 0.5f : 0f;
                        float angle = aimAngle + frac * spreadRad;
                        Vector2 arrowDir = angle.ToRotationVector2();
                        Vector2 spawnPos = NPC.Center + arrowDir * 18f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, arrowDir * 18f, arrowType, ProjectileDamage(30), 0f, -1, NPC.whoAmI, BossIndex, 0f);
                    }

                    NPC.netUpdate = true;
                }
            }

            if (attackTimer >= volleyEndTick && Main.netMode != NetmodeID.MultiplayerClient)
            {
                attackTimer = 0f;
                attackCount++;
                NPC.netUpdate = true;
            }

            return;
        }

        if (attackCount == totalVolleys)
        {
            onGround = false;
            targetTrailAlpha = 0.7f;
            Vector2 centerGoal = TryGetLockedBoxCenter(out Vector2 boxCenter) ? boxCenter : target.Center;
            Vector2 toCenter = centerGoal - NPC.Center;
            float dist = toCenter.Length();

            if (dist > 14f)
            {
                Vector2 desiredVel = (toCenter / dist) * MathHelper.Clamp(dist * 0.08f, 4f, 12f);
                NPC.velocity = Vector2.Lerp(NPC.velocity, desiredVel, 0.16f);
            }
            else
            {
                NPC.velocity *= 0.75f;
            }

            if ((dist <= 26f || attackTimer >= 65f) && Main.netMode != NetmodeID.MultiplayerClient)
            {
                RecallHoloArrows();
                attackCount = totalVolleys + 1f;
                attackTimer = 0f;
                NPC.netUpdate = true;
            }

            return;
        }

        onGround = false;
        NPC.velocity *= 0.82f;
        aimAngle = (target.Center - NPC.Center).ToRotation();

        if (attackTimer == 1f && !Main.dedServ)
        {
            attackGlow = 1f;
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.5f, Volume = 0.85f }, NPC.Center);
            for (int i = 0; i < 8; i++)
                EmitGlowy(NPC.Center, Main.rand.NextVector2Circular(5f, 5f), Main.rand.NextFloat(0.32f, 0.52f), 20f);
        }

        if (attackTimer >= 32f && (!HasActiveHoloArrows() || attackTimer >= 115f) && Main.netMode != NetmodeID.MultiplayerClient)
            SwitchState(ActionState.RangedBounce, delay: 80f);
    }

    public void Magic(Player target)
    {
        aiTimer++;
        attackTimer++;

        if (attackCycle % 2 == 0)
        {
            MoveGrounded(target, 165f, 4.5f);

            if (attackTimer >= 30f && attackTimer <= 78f && (attackTimer - 30f) % 16f == 0f)
            {
                attackGlow = 0.85f;
                aimAngle = (target.Center - NPC.Center).ToRotation();
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item43 with { Pitch = 0.2f, Volume = 0.7f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int count = Main.expertMode ? 2 : 1;
                    int type = ModContent.ProjectileType<HologramProj>();
                    for (int i = 0; i < count; i++)
                    {
                        float offset = count == 1 ? Main.rand.NextFloat(-0.45f, 0.45f) : (i == 0 ? -0.5f : 0.5f);
                        Vector2 dir = (aimAngle + offset).ToRotationVector2();
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + dir * 20f, dir * 8f, type, ProjectileDamage(28), 0f, -1, 4f, target.whoAmI, 0f);
                    }
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(105f, 2, delayOnSwap: 65f);
        }
        else
        {
            MoveGrounded(target, 175f, 4.8f, (int)attackCount % 2 == 0 ? -1 : 1);

            if (attackTimer == 40f)
            {
                attackGlow = 1f;
                aimAngle = (target.Center - NPC.Center).ToRotation();
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item8 with { Pitch = 0.1f, Volume = 0.9f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int lances = Main.expertMode ? 7 : 5;
                    int type = ModContent.ProjectileType<HologramProj>();
                    float baseAngle = Main.rand.NextFloat(MathHelper.TwoPi);
                    for (int i = 0; i < lances; i++)
                    {
                        Vector2 spawnPos = NPC.Center + (baseAngle + MathHelper.TwoPi * (i / (float)lances)).ToRotationVector2() * 75f;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), spawnPos, Vector2.Zero, type, ProjectileDamage(30), 0f, -1, 5f, target.whoAmI, 0f);
                    }
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(115f, 2, delayOnSwap: 65f);
        }
    }

    public void Summon(Player target)
    {
        aiTimer++;
        attackTimer++;

        if (attackCycle % 2 == 0)
        {
            MoveGrounded(target, 155f, 4.8f);

            if (attackTimer == 36f)
            {
                attackGlow = 0.95f;
                aimAngle = (target.Center + target.velocity * 8f - NPC.Center).ToRotation();
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item152 with { Pitch = 0.2f, Volume = 0.85f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center, Vector2.Zero, ModContent.ProjectileType<HologramProj>(), ProjectileDamage(32), 0f, -1, 6f, aimAngle, 0f);
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(76f, 3, delayOnSwap: 65f);
        }
        else
        {
            MoveGrounded(target, 175f, 4.5f);

            if (attackTimer == 36f)
            {
                attackGlow = 1f;
                aimAngle = (target.Center - NPC.Center).ToRotation();
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item44 with { Pitch = 0.15f, Volume = 0.9f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int drones = Main.expertMode ? 5 : 4;
                    int type = ModContent.ProjectileType<HologramProj>();
                    for (int i = 0; i < drones; i++)
                    {
                        Vector2 dir = (MathHelper.TwoPi * (i / (float)drones)).ToRotationVector2();
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + dir * 65f, dir * 5.5f, type, ProjectileDamage(28), 0f, -1, 7f, target.whoAmI, -(i * 10f));
                    }
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(175f, 1, delayOnSwap: 65f);
        }
    }

    public void Stupid(Player target)
    {
        aiTimer++;
        attackTimer++;

        if (attackCycle % 2 == 0)
        {
            MoveGrounded(target, 145f, 4.8f);

            if (attackTimer < 32f)
            {
                aimAngle = (target.Center - NPC.Center).ToRotation();
                weaponSwingOffset = MathHelper.Lerp(weaponSwingOffset, -NPC.spriteDirection * 1.15f, 0.18f);
            }

            if (attackTimer == 32f)
            {
                attackGlow = 1f;
                weaponSwingOffset = NPC.spriteDirection * 1.45f;
                aimAngle = (target.Center - NPC.Center).ToRotation();
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item1 with { Pitch = -0.15f, Volume = 0.95f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int count = Main.expertMode ? 4 : 3;
                    int type = ModContent.ProjectileType<HologramProj>();
                    Vector2 toTarget = target.Center - NPC.Center;
                    float baseVx = MathHelper.Clamp(toTarget.X * 0.032f, -11f, 11f);
                    if (MathF.Abs(baseVx) < 4.5f)
                        baseVx = (toTarget.X >= 0f ? 1f : -1f) * 5.5f;

                    for (int i = 0; i < count; i++)
                    {
                        float frac = count > 1 ? i / (float)(count - 1) - 0.5f : 0f;
                        Vector2 vel = new(baseVx + frac * 5.5f, -7.8f - MathF.Abs(frac) * 2.2f + MathHelper.Clamp(toTarget.Y * 0.014f, -3.5f, 1.5f));
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + new Vector2(NPC.spriteDirection * 18f, -6f), vel, type, ProjectileDamage(30), 0f, -1, 8f, i % 2 == 0 ? 1f : -1f, 0f);
                    }
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(72f, 3, delayOnSwap: 65f);
        }
        else
        {
            MoveGrounded(target, 175f, 4.8f, (int)attackCount % 2 == 0 ? -1 : 1);

            if (attackTimer < 28f)
            {
                aimAngle = (target.Center + target.velocity * 6f - NPC.Center).ToRotation();
                weaponSwingOffset = MathHelper.Lerp(weaponSwingOffset, -NPC.spriteDirection * 0.9f, 0.2f);
            }

            if (attackTimer == 28f)
            {
                attackGlow = 1f;
                weaponSwingOffset = NPC.spriteDirection * 1.25f;
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item71 with { Pitch = 0.25f, Volume = 0.9f }, NPC.Center);

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    int throws = Main.masterMode ? 3 : (Main.expertMode ? 2 : 1);
                    int type = ModContent.ProjectileType<HologramProj>();
                    float spread = throws == 3 ? MathHelper.ToRadians(28f) : MathHelper.ToRadians(18f);

                    for (int i = 0; i < throws; i++)
                    {
                        float frac = throws > 1 ? i / (float)(throws - 1) - 0.5f : 0f;
                        float ang = aimAngle + frac * spread;
                        Projectile.NewProjectile(NPC.GetSource_FromAI(), NPC.Center + ang.ToRotationVector2() * 18f, Vector2.Zero, type, ProjectileDamage(32), 0f, -1, 9f, ang, 0f);
                    }
                    NPC.netUpdate = true;
                }
            }

            AdvanceCycle(108f, 2, delayOnSwap: 65f);
        }
    }

    public void Dissolve()
    {
        NPC.velocity *= 0.86f;
        materializeBlend = MathHelper.Max(0f, materializeBlend - 0.04f);

        if (!Main.dedServ && Main.rand.NextBool(2))
        {
            Vector2 pos = NPC.position + new Vector2(Main.rand.NextFloat(NPC.width), Main.rand.NextFloat(NPC.height));
            EmitGlowy(pos, new Vector2(Main.rand.NextFloat(-1.5f, 1.5f), Main.rand.NextFloat(-2.5f, -0.5f)), Main.rand.NextFloat(0.24f, 0.45f), 18f);
        }

        if (materializeBlend <= 0.01f && Main.netMode != NetmodeID.MultiplayerClient)
        {
            NPC.active = false;
            if (Main.netMode == NetmodeID.Server)
                NetMessage.SendData(MessageID.SyncNPC, -1, -1, null, NPC.whoAmI);
        }
    }
    #endregion

    #region Helpers
    private void EmitGlowy(Vector2 pos, Vector2 vel, float scale, float duration)
    {
        Color col = Color.Lerp(GetHoloSolidColor(), Color.White, Main.rand.NextFloat(0.15f, 0.45f));
        ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, pos, vel, col, 0.9f, scale, data0: duration, data1: 3f, data2: duration * 0.5f, data3: 0.93f);
    }

    private void EmitStreak(Vector2 pos, Vector2 vel, float scale)
    {
        Color col = Color.Lerp(GetHoloSolidColor(), new Color(210, 250, 255), Main.rand.NextFloat(0.2f, 0.55f));
        ParticleSystem.SpawnParticle(ParticleID.Streak, pos, vel, col, 0.95f, scale, data0: Main.rand.NextFloat(8f, 14f), data2: 0.25f);
    }

    private void EmitGas(Vector2 pos, Vector2 vel, float scale)
    {
        Color col = Color.Lerp(GetHoloSolidColor(), new Color(150, 240, 255), Main.rand.NextFloat(0.15f, 0.45f));
        ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, 0.8f, scale, data0: 0.035f);
    }

    private void SpawnMeleeSwing(float angle, float direction, float duration, float scale, float arcSpan, int damage)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        Projectile proj = Projectile.NewProjectileDirect(NPC.GetSource_FromAI(), NPC.Center, angle.ToRotationVector2() * 0.01f, ModContent.ProjectileType<HoloMeleeSwing>(), damage, 0f, -1, direction, duration, scale);
        if (proj.ModProjectile is HoloMeleeSwing swing)
        {
            swing.OwnerNPC = NPC.whoAmI;
            swing.ArcSpan = arcSpan;
        }
        proj.netUpdate = true;
    }

    private void RecallHoloArrows()
    {
        int arrowType = ModContent.ProjectileType<HoloArrow>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == arrowType && proj.ModProjectile is HoloArrow arrow && arrow.OwnerNPC == NPC.whoAmI)
                arrow.StartRecall();
        }
    }

    private bool HasActiveHoloArrows()
    {
        int arrowType = ModContent.ProjectileType<HoloArrow>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == arrowType && proj.ModProjectile is HoloArrow arrow && arrow.OwnerNPC == NPC.whoAmI)
                return true;
        }
        return false;
    }

    private void TryBindActiveBoss()
    {
        int fedType = ModContent.NPCType<FedBird>();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.type == fedType && npc.ai[0] == (float)FedBird.ActionState.Hologram && npc.ai[3] < 3f)
            {
                BossIndex = npc.whoAmI;
                if (TargetIndex < 0)
                    TargetIndex = npc.target;
                break;
            }
        }
    }

    private void SwitchState(ActionState next, float delay = 65f)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
            return;

        AIState = next;
        aiTimer = attackTimer = attackCount = 0f;
        attackDelay = delay;
        canContactDamage = slammedGround = false;
        somersaultSpin = 0f;
        meleePose = MeleePose.Idle;
        NPC.netUpdate = true;
    }

    private void AdvanceCycle(float endTimer, int maxReps, float delayOnSwap)
    {
        if (attackTimer < endTimer || Main.netMode == NetmodeID.MultiplayerClient)
            return;

        attackTimer = 0f;
        attackCount++;

        if (attackCount >= maxReps)
        {
            attackCount = 0f;
            attackCycle++;
            attackDelay = delayOnSwap;
        }

        NPC.netUpdate = true;
    }

    private void MoveGrounded(Player target, float preferredDistX, float maxSpeed, int forcedSide = 0)
    {
        int side = forcedSide != 0 ? forcedSide : (NPC.Center.X < target.Center.X ? -1 : 1);
        float goalX = target.Center.X + side * preferredDistX;

        if (TryGetLockedBoxCenter(out Vector2 boxCenter))
        {
            float halfW = ScreenshotFrame.BoxWidth * 0.5f - 48f;
            float clamped = MathHelper.Clamp(goalX, boxCenter.X - halfW, boxCenter.X + halfW);
            if (MathF.Abs(clamped - target.Center.X) < preferredDistX * 0.45f)
                clamped = MathHelper.Clamp(target.Center.X - side * preferredDistX, boxCenter.X - halfW, boxCenter.X + halfW);
            goalX = clamped;
        }

        float dx = goalX - NPC.Center.X;
        float targetVx = MathF.Abs(dx) > 28f ? MathHelper.Clamp(dx * 0.055f, -maxSpeed, maxSpeed) : 0f;
        NPC.velocity.X = MathHelper.Lerp(NPC.velocity.X, targetVx, onGround ? 0.16f : 0.09f);

        float dy = target.Center.Y - NPC.Center.Y;
        bool playerFarAbove = dy < -150f;
        bool playerAbove = dy < -60f;
        bool playerBelow = target.Bottom.Y > NPC.Bottom.Y + 48f;
        bool wallAhead = MathF.Abs(NPC.velocity.X) > 0.5f
            && Collision.SolidCollision(NPC.position + new Vector2(MathF.Sign(NPC.velocity.X) * 10f, 4f), NPC.width, NPC.height - 12);

        if (onGround)
        {
            if (playerFarAbove)
            {
                NPC.velocity.Y = -8.8f;
                onGround = false;
            }
            else if (wallAhead || (playerAbove && MathF.Abs(target.Center.X - NPC.Center.X) < 240f))
            {
                NPC.velocity.Y = -8.2f;
                onGround = false;
            }
            else if (playerBelow && IsStandingOnPlatformOnly())
            {
                NPC.position.Y += 4f;
                NPC.velocity.Y = 2.5f;
                onGround = false;
            }
            else
            {
                onGround = TrySnapToFloor(allowPlatforms: !playerBelow);
            }
            return;
        }

        if (playerFarAbove || !HasWalkableBelow(360f))
        {
            NPC.velocity.Y = MathHelper.Lerp(NPC.velocity.Y, MathHelper.Clamp(dy * 0.055f, -maxSpeed * 0.85f, maxSpeed * 0.85f), 0.10f);
            onGround = TrySnapToFloor(allowPlatforms: !playerBelow);
        }
        else
        {
            ApplyGravityAndGround(allowPlatforms: !playerBelow);
        }
    }

    private void ApplyGravityAndGround(bool allowPlatforms)
    {
        NPC.velocity.Y = MathF.Min(NPC.velocity.Y + 0.36f, 10f);
        onGround = TrySnapToFloor(allowPlatforms);
    }

    private bool HasWalkableBelow(float maxDist)
    {
        int cx = Math.Clamp((int)(NPC.Center.X / 16f), 1, Main.maxTilesX - 2);
        int startY = Math.Clamp((int)(NPC.Bottom.Y / 16f), 1, Main.maxTilesY - 2);
        int endY = Math.Clamp((int)((NPC.Bottom.Y + maxDist) / 16f), 1, Main.maxTilesY - 2);

        for (int y = startY; y <= endY; y++)
        {
            Tile tile = Framing.GetTileSafely(cx, y);
            if (tile.HasUnactuatedTile && (Main.tileSolid[tile.TileType] || Main.tileSolidTop[tile.TileType]))
                return true;
        }
        return false;
    }

    private bool IsStandingOnPlatformOnly()
    {
        int left = Math.Clamp((int)((NPC.position.X + 2f) / 16f), 1, Main.maxTilesX - 2);
        int right = Math.Clamp((int)((NPC.position.X + NPC.width - 2f) / 16f), 1, Main.maxTilesX - 2);
        int footY = Math.Clamp((int)((NPC.Bottom.Y + 2f) / 16f), 1, Main.maxTilesY - 2);

        bool foundPlatform = false;
        for (int x = left; x <= right; x++)
        {
            Tile tile = Framing.GetTileSafely(x, footY);
            if (!tile.HasUnactuatedTile)
                continue;
            if (Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
                return false;
            if (Main.tileSolidTop[tile.TileType])
                foundPlatform = true;
        }
        return foundPlatform;
    }

    private bool TrySnapToFloor(bool allowPlatforms)
    {
        if (NPC.velocity.Y < 0f || Collision.SolidCollision(NPC.position + new Vector2(2f, 2f), NPC.width - 4, NPC.height - 10))
            return false;

        int left = Math.Clamp((int)((NPC.position.X + 2f) / 16f), 1, Main.maxTilesX - 2);
        int right = Math.Clamp((int)((NPC.position.X + NPC.width - 2f) / 16f), 1, Main.maxTilesX - 2);
        int top = Math.Clamp((int)((NPC.position.Y + 4f) / 16f), 1, Main.maxTilesY - 2);
        int footStart = Math.Clamp((int)((NPC.Bottom.Y - 2f) / 16f), 1, Main.maxTilesY - 2);
        int footEnd = Math.Clamp((int)((NPC.Bottom.Y + NPC.velocity.Y + 6f) / 16f), 1, Main.maxTilesY - 2);

        for (int y = footStart; y <= footEnd; y++)
        {
            if (y <= top)
                continue;

            for (int x = left; x <= right; x++)
            {
                Tile tile = Framing.GetTileSafely(x, y);
                if (!tile.HasUnactuatedTile)
                    continue;

                bool solid = Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType];
                if ((solid || (allowPlatforms && Main.tileSolidTop[tile.TileType])) && NPC.Bottom.Y <= y * 16f + NPC.velocity.Y + 6f)
                {
                    NPC.position.Y = y * 16f - NPC.height;
                    NPC.velocity.Y = 0f;
                    return true;
                }
            }
        }
        return false;
    }

    private bool TryGetLockedBoxCenter(out Vector2 boxCenter)
    {
        int frameType = ModContent.ProjectileType<ScreenshotFrame>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == frameType && proj.ai[2] == 1f && (int)proj.ai[0] == BossIndex)
            {
                boxCenter = proj.Center;
                return true;
            }
        }

        boxCenter = Vector2.Zero;
        return false;
    }

    private void ClampToScreenshotBox()
    {
        if (!TryGetLockedBoxCenter(out Vector2 boxCenter))
            return;

        float halfW = ScreenshotFrame.BoxWidth * 0.5f;
        float halfH = ScreenshotFrame.BoxHeight * 0.5f;
        float minX = boxCenter.X - halfW;
        float maxX = boxCenter.X + halfW - NPC.width;
        float minY = boxCenter.Y - halfH;
        float maxY = boxCenter.Y + halfH - NPC.height;

        if (NPC.position.X < minX) { NPC.position.X = minX; if (NPC.velocity.X < 0f) NPC.velocity.X = 0f; }
        else if (NPC.position.X > maxX) { NPC.position.X = maxX; if (NPC.velocity.X > 0f) NPC.velocity.X = 0f; }

        if (NPC.position.Y < minY) { NPC.position.Y = minY; if (NPC.velocity.Y < 0f) NPC.velocity.Y = 0f; }
        else if (NPC.position.Y > maxY) { NPC.position.Y = maxY; if (NPC.velocity.Y > 0f) NPC.velocity.Y = 0f; }
    }

    private Player ResolveTarget()
    {
        if (TargetIndex >= 0 && TargetIndex < Main.maxPlayers && Main.player[TargetIndex].active && !Main.player[TargetIndex].dead)
            return Main.player[TargetIndex];

        NPC.TargetClosest(false);
        return NPC.target >= 0 && NPC.target < Main.maxPlayers && Main.player[NPC.target].active && !Main.player[NPC.target].dead
            ? Main.player[NPC.target]
            : null;
    }

    private void UpdateTrail()
    {
        if (Main.dedServ)
            return;

        trailAlpha = targetTrailAlpha > 0f
            ? MathHelper.Lerp(trailAlpha, targetTrailAlpha, 0.3f)
            : MathHelper.Max(0f, trailAlpha - 0.08f);

        if (trailAlpha > 0.01f)
        {
            for (int i = trail.Length - 1; i > 0; i--)
                trail[i] = trail[i - 1];

            trail[0] = new TrailSnapshot { WorldPos = NPC.Center, Rotation = NPC.rotation };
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
        if (materializeBlend <= 0.01f)
            return false;

        Texture2D glowBall = glowBallTexture.Value;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;
        Vector2 centerScreen = NPC.Center - screenPos;
        Rectangle unit = new(0, 0, 1, 1);

        float time = Main.GlobalTimeWrappedHourly;
        float pulse = 0.5f + 0.5f * MathF.Sin(time * 6.5f);
        Color holoColor = GetHoloColor();
        Color holoSolid = GetHoloSolidColor();
        Color whiteCore = new(215, 250, 255, 0);

        GetFrameSize(out float frameW, out float frameH);
        float halfW = frameW * 0.5f;
        float halfH = frameH * 0.5f;
        float glitchProgress = 1f - materializeBlend;

        spriteBatch.Draw(pixel, centerScreen - new Vector2(halfW, halfH), unit, new Color(4, 22, 30) * (0.20f * materializeBlend), 0f, Vector2.Zero, new Vector2(frameW, frameH), SpriteEffects.None, 0f);

        if (trailCount > 1 && trailAlpha > 0.01f)
        {
            for (int i = trailCount - 1; i >= 1; i--)
            {
                float p = 1f - i / (float)trailCount;
                spriteBatch.Draw(glowBall, trail[i].WorldPos - screenPos, null, holoColor * (p * p * 0.22f * trailAlpha * materializeBlend), 0f, glowOrigin, 0.34f * p, SpriteEffects.None, 0f);
            }
        }

        float auraAlpha = (0.20f + 0.08f * pulse + 0.24f * attackGlow) * materializeBlend;
        spriteBatch.Draw(glowBall, centerScreen, null, holoColor * auraAlpha, 0f, glowOrigin, 0.44f + 0.16f * attackGlow, SpriteEffects.None, 0f);

        bool swordBehind = ClassType == 0 && meleePose == MeleePose.ChargeBehind;
        if (swordBehind)
            DrawHeldMeleeWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glowBall, glitchProgress);

        Player host = TargetIndex >= 0 && TargetIndex < Main.maxPlayers && Main.player[TargetIndex].active ? Main.player[TargetIndex] : Main.LocalPlayer;
        if (host != null && host.active && hasScannedLook)
            DrawPlayerClone(spriteBatch, host, glitchProgress);

        if (!swordBehind)
            DrawHeldWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glowBall, glitchProgress);

        float scanW = MathF.Max(0f, frameW - 6f);
        int scanCount = 12;
        for (int i = 0; i < scanCount; i++)
        {
            float frac = (i / (float)scanCount + time * 0.28f) % 1f;
            float y = centerScreen.Y - halfH + 4f + frac * (frameH - 8f);
            float lineAlpha = MathF.Sin(frac * MathHelper.Pi) * (0.18f + 0.16f * glitchProgress) * materializeBlend;
            spriteBatch.Draw(pixel, new Vector2(centerScreen.X - scanW * 0.5f, y), unit, Color.Lerp(holoColor, whiteCore, 0.3f) * lineAlpha, 0f, Vector2.Zero, new Vector2(scanW, 1f), SpriteEffects.None, 0f);
        }

        float sweepPhase = (time * 0.65f) % 1f;
        float sweepY = centerScreen.Y - halfH + sweepPhase * frameH;
        float sweepFade = MathF.Sin(sweepPhase * MathHelper.Pi) * materializeBlend;
        spriteBatch.Draw(pixel, new Vector2(centerScreen.X - halfW + 2f, sweepY - 3f), unit, holoColor * (0.22f * sweepFade), 0f, Vector2.Zero, new Vector2(frameW - 4f, 6f), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(centerScreen.X - halfW + 2f, sweepY - 0.5f), unit, whiteCore * (0.5f * sweepFade), 0f, Vector2.Zero, new Vector2(frameW - 4f, 1.2f), SpriteEffects.None, 0f);

        if (glitchProgress > 0.02f)
        {
            float buildY = MathHelper.Lerp(centerScreen.Y + halfH, centerScreen.Y - halfH, materializeBlend);
            float barAlpha = MathF.Sin(materializeBlend * MathHelper.Pi);
            spriteBatch.Draw(pixel, new Vector2(centerScreen.X - halfW, buildY - 2f), unit, holoColor * (0.65f * barAlpha), 0f, Vector2.Zero, new Vector2(frameW, 4f), SpriteEffects.None, 0f);
            spriteBatch.Draw(pixel, new Vector2(centerScreen.X - halfW, buildY - 0.5f), unit, whiteCore * (0.95f * barAlpha), 0f, Vector2.Zero, new Vector2(frameW, 1.5f), SpriteEffects.None, 0f);
        }

        DrawHoloFrameOverlay(spriteBatch, pixel, glowBall, centerScreen, frameW, frameH, holoColor, whiteCore, materializeBlend);
        return false;
    }

    private void DrawPlayerClone(SpriteBatch spriteBatch, Player host, float glitchProgress)
    {
        SavedHostState saved = SavedHostState.Save(host);
        int holoDye = GameShaders.Armor.GetShaderIdFromItemId(ItemID.CyanDye);

        spriteBatch.End();
        try
        {
            scannedLook.ApplyHolo(host, holoDye);
            host.direction = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
            host.gravDir = 1f;
            host.invis = host.dead = host.ghost = host.shimmering = host.pulley = false;
            host.immuneAlpha = host.itemAnimation = host.grapCount = host.wingFrame = 0;
            host.heldProj = -1;
            host.stealth = 1f;
            host.fullRotation = host.headRotation = host.bodyRotation = host.legRotation = 0f;

            int legFrameIdx = !onGround ? 5 : (MathF.Abs(NPC.velocity.X) > 0.35f ? 6 + ((int)walkCycle % 14) : 0);
            host.legFrame = new Rectangle(0, legFrameIdx * 56, 40, 56);
            host.bodyFrame = new Rectangle(0, 0, 40, 56);

            if (ClassType == 0 && meleePose == MeleePose.ChargeBehind)
            {
                float backArm = host.direction == 1 ? MathHelper.PiOver2 + 0.55f : -MathHelper.PiOver2 - 0.55f;
                host.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, backArm);
                host.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, backArm - host.direction * 0.25f);
            }
            else if (ClassType == 0 && meleePose == MeleePose.OverheadRaise)
            {
                host.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, MathHelper.Pi - host.direction * 0.2f);
                host.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, MathHelper.Pi + host.direction * 0.1f);
            }
            else if (attackGlow > 0.1f)
            {
                host.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, aimAngle - MathHelper.PiOver2);
                host.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters, aimAngle - MathHelper.PiOver2 - host.direction * 0.25f);
            }
            else
            {
                host.compositeFrontArm = host.compositeBackArm = default;
            }

            Vector2 halfSize = new(host.width * 0.5f, host.height * 0.5f);
            float shadow = MathHelper.Lerp(1f, 0.28f, materializeBlend);

            if (trailCount > 1 && trailAlpha > 0.01f)
            {
                for (int i = trailCount - 1; i >= 1; i--)
                {
                    float p = 1f - i / (float)trailCount;
                    float ghostShadow = MathHelper.Clamp(1f - p * p * 0.55f * trailAlpha * materializeBlend, 0.40f, 0.96f);
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, host, trail[i].WorldPos - halfSize, trail[i].Rotation, halfSize, ghostShadow);
                }
            }

            Vector2 baseWorldPos = NPC.Center - halfSize;

            if (glitchProgress > 0.02f)
            {
                float jitter = (Main.GameUpdateCount % 2 == 0 ? 1f : -1f) * (16f * glitchProgress * glitchProgress + 3f * glitchProgress);
                float splitShadow = MathHelper.Clamp(shadow + 0.34f, 0f, 0.96f);
                Main.PlayerRenderer.DrawPlayer(Main.Camera, host, baseWorldPos + new Vector2(jitter, 0f), NPC.rotation, halfSize, splitShadow);
                Main.PlayerRenderer.DrawPlayer(Main.Camera, host, baseWorldPos - new Vector2(jitter * 0.65f, 0f), NPC.rotation, halfSize, splitShadow);
            }
            else
            {
                float holoShift = MathF.Sin(Main.GlobalTimeWrappedHourly * 16f) * 1.6f;
                Main.PlayerRenderer.DrawPlayer(Main.Camera, host, baseWorldPos + new Vector2(holoShift, 0f), NPC.rotation, halfSize, 0.78f);

                if (MathF.Sin(Main.GlobalTimeWrappedHourly * 43f) > 0.93f)
                    Main.PlayerRenderer.DrawPlayer(Main.Camera, host, baseWorldPos + new Vector2(Main.rand.NextFloat(-4.5f, 4.5f), 0f), NPC.rotation, halfSize, 0.70f);
            }

            Main.PlayerRenderer.DrawPlayer(Main.Camera, host, baseWorldPos, NPC.rotation, halfSize, shadow);
        }
        finally
        {
            saved.Restore(host);
            spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }
    }

    private void DrawHeldWeapon(SpriteBatch spriteBatch, Vector2 centerScreen, Color holoColor, Color holoSolid, Texture2D glowBall, float glitchProgress)
    {
        switch (ClassType)
        {
            case 0: DrawHeldMeleeWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glowBall, glitchProgress); break;
            case 1: DrawHeldRangedWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glitchProgress); break;
            case 2: DrawHeldMagicWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glitchProgress); break;
            case 4: DrawHeldStupidWeapon(spriteBatch, centerScreen, holoColor, holoSolid, glitchProgress); break;
        }
    }

    private void DrawHeldMeleeWeapon(SpriteBatch spriteBatch, Vector2 centerScreen, Color holoColor, Color holoSolid, Texture2D glowBall, float glitchProgress)
    {
        Texture2D tex = meleeWeaponTexture.Value;
        int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
        bool flip = dir == -1;
        SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        Vector2 origin = new(flip ? tex.Width * 0.86f : tex.Width * 0.14f, tex.Height * 0.86f);

        Vector2 handOffset;
        float bladeAngle;

        switch (meleePose)
        {
            case MeleePose.ChargeBehind: handOffset = new Vector2(-dir * 10f, 3f); bladeAngle = dir == 1 ? MathHelper.Pi - 0.35f : 0.35f; break;
            case MeleePose.SpinBlade: handOffset = new Vector2(dir * 6f, 0f); bladeAngle = aimAngle + weaponSwingOffset; break;
            case MeleePose.Somersault: handOffset = new Vector2(dir * 8f, -2f).RotatedBy(NPC.rotation); bladeAngle = (dir == 1 ? -0.4f : MathHelper.Pi + 0.4f) + NPC.rotation; break;
            case MeleePose.OverheadRaise: handOffset = new Vector2(dir * 2f, -14f); bladeAngle = -MathHelper.PiOver2 - dir * 0.25f; break;
            case MeleePose.SlamDown: handOffset = new Vector2(dir * 9f, 6f); bladeAngle = aimAngle; break;
            case MeleePose.SwingFollow: handOffset = new Vector2(dir * 8f, 2f); bladeAngle = aimAngle + weaponSwingOffset; break;
            default: handOffset = new Vector2(dir * 6f, 4f); bladeAngle = dir == 1 ? -0.55f : MathHelper.Pi + 0.55f; break;
        }

        Vector2 handPos = centerScreen + handOffset;
        float drawRot = flip ? bladeAngle + MathHelper.PiOver4 * 3f : bladeAngle + MathHelper.PiOver4;
        float scale = 1.15f;

        Color weaponTint = Color.Lerp(Color.White, holoSolid, 0.62f) * (0.82f * materializeBlend);
        DrawGlitchTexture(spriteBatch, tex, handPos, weaponTint, drawRot, origin, scale, fx, glitchProgress, NPC.whoAmI + 17);
        DrawGlitchTexture(spriteBatch, tex, handPos, holoColor * ((0.30f + 0.48f * MathF.Max(attackGlow, swordChargeGlow)) * materializeBlend), drawRot, origin, scale * 1.05f, fx, glitchProgress, NPC.whoAmI + 17);

        if (swordChargeGlow > 0.05f)
        {
            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tipPos = handPos + bladeAngle.ToRotationVector2() * (tex.Width * 1.05f * scale);
            float pulse = 0.85f + 0.2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 22f);
            float chargeAlpha = swordChargeGlow * materializeBlend;

            spriteBatch.Draw(glowBall, tipPos, null, holoColor * (0.75f * chargeAlpha), 0f, glowBall.Size() * 0.5f, 0.34f * pulse, SpriteEffects.None, 0f);
            spriteBatch.Draw(glowBall, tipPos, null, new Color(215, 250, 255, 0) * (0.9f * chargeAlpha), 0f, glowBall.Size() * 0.5f, 0.15f * pulse, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, tipPos, null, new Color(215, 250, 255, 0) * chargeAlpha, bladeAngle, tear.Size() * 0.5f, new Vector2(0.16f, 0.72f) * chargeAlpha, SpriteEffects.None, 0f);
            spriteBatch.Draw(tear, tipPos, null, holoColor * chargeAlpha, bladeAngle + MathHelper.PiOver2, tear.Size() * 0.5f, new Vector2(0.16f, 0.72f) * chargeAlpha, SpriteEffects.None, 0f);
        }
    }

    private void DrawHeldRangedWeapon(SpriteBatch spriteBatch, Vector2 centerScreen, Color holoColor, Color holoSolid, float glitchProgress)
    {
        bool useBow = AIState == ActionState.RangedBow;
        Texture2D tex = useBow ? rangedBowTexture.Value : rangedWeaponTexture.Value;
        int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
        bool flip = dir == -1;
        SpriteEffects fx = flip ? SpriteEffects.FlipVertically : SpriteEffects.None;

        Vector2 handPos = centerScreen + new Vector2(dir * (useBow ? 10f : 8f), -1f);
        Vector2 origin = useBow
            ? new Vector2(tex.Width * 0.55f, tex.Height * 0.5f)
            : new Vector2(tex.Width * 0.22f, flip ? tex.Height * 0.28f : tex.Height * 0.72f);

        float drawRot = aimAngle;
        float scale = useBow ? 1.05f : 0.95f;

        Color weaponTint = Color.Lerp(Color.White, holoSolid, 0.62f) * (0.82f * materializeBlend);
        DrawGlitchTexture(spriteBatch, tex, handPos, weaponTint, drawRot, origin, scale, fx, glitchProgress, NPC.whoAmI + 17);
        DrawGlitchTexture(spriteBatch, tex, handPos, holoColor * ((0.30f + 0.42f * attackGlow) * materializeBlend), drawRot, origin, scale * 1.06f, fx, glitchProgress, NPC.whoAmI + 17);
    }

    private void DrawHeldMagicWeapon(SpriteBatch spriteBatch, Vector2 centerScreen, Color holoColor, Color holoSolid, float glitchProgress)
    {
        Texture2D tex = magicWeaponTexture.Value;
        int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
        bool flip = dir == -1;
        SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        Vector2 handPos = centerScreen + new Vector2(dir * 7f, 2f);
        Vector2 origin = new(flip ? tex.Width * 0.82f : tex.Width * 0.18f, tex.Height * 0.82f);
        float targetAngle = attackGlow > 0.05f ? aimAngle : (dir == 1 ? -0.45f : MathHelper.Pi + 0.45f);
        float drawRot = flip ? targetAngle + MathHelper.PiOver4 * 3f : targetAngle + MathHelper.PiOver4;

        Color weaponTint = Color.Lerp(Color.White, holoSolid, 0.62f) * (0.82f * materializeBlend);
        DrawGlitchTexture(spriteBatch, tex, handPos, weaponTint, drawRot, origin, 1.05f, fx, glitchProgress, NPC.whoAmI + 17);
        DrawGlitchTexture(spriteBatch, tex, handPos, holoColor * ((0.30f + 0.42f * attackGlow) * materializeBlend), drawRot, origin, 1.10f, fx, glitchProgress, NPC.whoAmI + 17);
    }

    private void DrawHeldStupidWeapon(SpriteBatch spriteBatch, Vector2 centerScreen, Color holoColor, Color holoSolid, float glitchProgress)
    {
        Texture2D tex = stupidWeaponTexture.Value;
        int dir = NPC.spriteDirection == 0 ? 1 : NPC.spriteDirection;
        bool flip = dir == 1;
        SpriteEffects fx = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

        Vector2 handPos = centerScreen + new Vector2(dir * 7f, 2f);
        Vector2 origin = new(flip ? tex.Width * 0.15f : tex.Width * 0.85f, tex.Height * 0.85f);
        float targetAngle = (attackGlow > 0.1f ? aimAngle : (dir == 1 ? -0.35f : MathHelper.Pi + 0.35f)) + weaponSwingOffset;
        float drawRot = flip ? targetAngle + MathHelper.PiOver4 : targetAngle + MathHelper.PiOver4 * 3f;

        Color weaponTint = Color.Lerp(Color.White, holoSolid, 0.62f) * (0.82f * materializeBlend);
        DrawGlitchTexture(spriteBatch, tex, handPos, weaponTint, drawRot, origin, 1.05f, fx, glitchProgress, NPC.whoAmI + 17);
        DrawGlitchTexture(spriteBatch, tex, handPos, holoColor * ((0.30f + 0.42f * attackGlow) * materializeBlend), drawRot, origin, 1.10f, fx, glitchProgress, NPC.whoAmI + 17);
    }

    private static void DrawGlitchTexture(SpriteBatch spriteBatch, Texture2D tex, Vector2 pos, Color color, float rotation, Vector2 origin, float scale, SpriteEffects effects, float glitchProgress, int seed)
    {
        if (glitchProgress <= 0.005f)
        {
            spriteBatch.Draw(tex, pos, null, color, rotation, origin, scale, effects, 0f);
            return;
        }

        int sliceHeight = 3;
        int timeTick = (int)(Main.GameUpdateCount / 2);
        float fade = MathHelper.Clamp((1f - glitchProgress) * 1.25f, 0f, 1f);
        Vector2 rightDir = rotation.ToRotationVector2();

        for (int y = 0; y < tex.Height; y += sliceHeight)
        {
            int h = Math.Min(sliceHeight, tex.Height - y);
            uint hash = (uint)(seed * 73856093 ^ (y * 19349663) ^ (timeTick * 83492791));
            hash ^= hash >> 13;
            hash *= 1274126177u;
            if ((hash & 0xFFFF) / 65535f < glitchProgress * 0.9f)
                continue;

            float jitter = ((((hash >> 16) & 0xFFFF) / 65535f) * 2f - 1f) * (16f * glitchProgress * glitchProgress + 4f * glitchProgress);
            spriteBatch.Draw(tex, pos + rightDir * jitter, new Rectangle(0, y, tex.Width, h), color * fade, rotation, new Vector2(origin.X, origin.Y - y), scale, effects, 0f);
        }
    }

    private static void DrawHoloFrameOverlay(SpriteBatch spriteBatch, Texture2D pixel, Texture2D glowBall, Vector2 center, float width, float height, Color holoColor, Color whiteCore, float alpha)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        float bracketLen = MathF.Min(11f, width * 0.22f);
        Rectangle unit = new(0, 0, 1, 1);

        DrawBox(spriteBatch, pixel, unit, center, width, height, holoColor * (0.18f * alpha), 3f);
        DrawBox(spriteBatch, pixel, unit, center, width, height, Color.Lerp(holoColor, whiteCore, 0.3f) * (0.58f * alpha), 1f);

        Color bracketCol = Color.Lerp(holoColor, whiteCore, 0.65f) * (0.9f * alpha);
        for (int sx = -1; sx <= 1; sx += 2)
        {
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 corner = center + new Vector2(sx * halfW, sy * halfH);
                DrawLine(spriteBatch, pixel, unit, corner, corner + new Vector2(-sx * bracketLen, 0f), bracketCol, 2f);
                DrawLine(spriteBatch, pixel, unit, corner, corner + new Vector2(0f, -sy * bracketLen), bracketCol, 2f);
                spriteBatch.Draw(glowBall, corner, null, holoColor * (0.4f * alpha), 0f, glowBall.Size() * 0.5f, 0.11f, SpriteEffects.None, 0f);
            }
        }
    }

    private static void DrawBox(SpriteBatch spriteBatch, Texture2D pixel, Rectangle unit, Vector2 center, float width, float height, Color color, float thickness)
    {
        float halfW = width * 0.5f;
        float halfH = height * 0.5f;
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW, center.Y - halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW, center.Y + halfH - thickness * 0.5f), unit, color, 0f, Vector2.Zero, new Vector2(width, thickness), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X - halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0f);
        spriteBatch.Draw(pixel, new Vector2(center.X + halfW - thickness * 0.5f, center.Y - halfH), unit, color, 0f, Vector2.Zero, new Vector2(thickness, height), SpriteEffects.None, 0f);
    }

    private static void DrawLine(SpriteBatch spriteBatch, Texture2D pixel, Rectangle unit, Vector2 start, Vector2 end, Color color, float thickness)
    {
        Vector2 diff = end - start;
        float len = diff.Length();
        if (len < 0.5f)
            return;

        spriteBatch.Draw(pixel, start, unit, color, diff.ToRotation(), new Vector2(0f, 0.5f), new Vector2(len, thickness), SpriteEffects.None, 0f);
    }
    #endregion
}