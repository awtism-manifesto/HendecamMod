using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.DamageClasses;
using HendecamMod.DetoursIL;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles;

public class TheSun : ModProjectile, ISurfaceBGDrawable
{
    private int State
    {
        get => (int)Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    private Vector2 TargetPos => new(Projectile.ai[1], Projectile.ai[2]);

    public SurfaceBGLayer BackgroundLayer => SurfaceBGLayer.BeforeFar;
    public bool HidesSkySun => fromDay && Projectile.active;
    public float Brightness { get; private set; }
    public bool AtImpact => State == 2;

    private static uint pendingUntil;
    private static uint serverLockUntil;

    private bool clientInit;
    private bool fromDay;
    private bool useSkySun;
    private bool enteredDive;
    private bool playedImpactVfx;
    private bool spawnedImpactProj;
    private bool enteredReturn;
    private bool playedReturnEndSound;
    private bool inBG;
    private bool drewBG;

    private int lastSyncedState;
    private float timer;
    private float sunScale = 1f;
    private float diveStartScale = 5.4f;
    private float maxSunScale = 10.5f;
    private float returnStartRot;
    private float spawnGlow = 1f;
    private float glowSpin;
    private float glowPower;
    private float impactFlash;
    private float spinSpeed;
    private float alpha = 1f;

    private Vector2 fallbackOriginOffset;
    private Vector2 exitOffset;
    private Vector2 originPos;
    private Vector2 startPos;
    private Vector2 impactPos;
    private Vector2 exitPos;

    private readonly VertexStrip trailStrip = new();
    private readonly Vector2[] trailPos = new Vector2[18];
    private readonly float[] trailRot = new float[18];
    private int trailCount;

    public static bool AnyActive()
    {
        int type = ProjectileType<TheSun>();
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.type == type)
                return true;
        }
        return false;
    }

    public static bool IsSpawnPending() => pendingUntil > Main.GameUpdateCount && pendingUntil - Main.GameUpdateCount <= 45u;
    public static void MarkSpawnPending(uint ticks = 30u) => pendingUntil = Main.GameUpdateCount + ticks;
    public static void ClearSpawnPending() => pendingUntil = 0u;

    public static bool IsServerLocked() => serverLockUntil > Main.GameUpdateCount && serverLockUntil - Main.GameUpdateCount <= 60u;
    public static void LockServer(uint ticks = 45u) => serverLockUntil = Main.GameUpdateCount + ticks;
    public static void ClearServerLock() => serverLockUntil = 0u;

    public static void ResetNetState()
    {
        pendingUntil = 0u;
        serverLockUntil = 0u;
    }

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 4800;
    }

    public override void SetDefaults()
    {
        Projectile.width = 96;
        Projectile.height = 96;
        Projectile.penetrate = -1;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<StupidDamage>();
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 30;
        Projectile.timeLeft = 240;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(fromDay);
        writer.Write(timer);
        writer.Write(spinSpeed);
        writer.WriteVector2(fallbackOriginOffset);
        writer.WriteVector2(exitOffset);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        bool netFromDay = reader.ReadBoolean();
        float netTimer = reader.ReadSingle();
        float netSpinSpeed = reader.ReadSingle();
        Vector2 netFallbackOrigin = reader.ReadVector2();
        Vector2 netExitOffset = reader.ReadVector2();

        if (Main.netMode == NetmodeID.MultiplayerClient && Projectile.owner == Main.myPlayer)
            return;

        fromDay = netFromDay;
        spinSpeed = netSpinSpeed;
        fallbackOriginOffset = netFallbackOrigin;
        exitOffset = netExitOffset;
        impactPos = TargetPos;
        exitPos = TargetPos + exitOffset;

        if (Main.netMode == NetmodeID.Server)
        {
            ClearServerLock();
            timer = netTimer;
            lastSyncedState = State;
            return;
        }

        bool stateChanged = State != lastSyncedState;
        if (!clientInit || stateChanged || MathF.Abs(timer - netTimer) > 6f)
            timer = netTimer;

        lastSyncedState = State;
    }

    public override void OnSpawn(IEntitySource source)
    {
        fromDay = Main.dayTime;
        spinSpeed = Main.rand.NextBool() ? 0.09f : -0.09f;
        fallbackOriginOffset = new Vector2(Main.rand.NextFloat(-260f, 260f), -980f);
        exitOffset = new Vector2(Main.rand.NextFloat(-240f, 240f), -1250f);
        impactPos = TargetPos;
        exitPos = TargetPos + exitOffset;
        State = 0;
        lastSyncedState = 0;
        timer = 0f;
        spawnGlow = 1f;
        glowSpin = 0f;
        glowPower = 0f;
        trailCount = 0;

        if (!Main.dedServ)
        {
            InitClient();
        }
        else
        {
            ClearServerLock();
            originPos = TargetPos + fallbackOriginOffset;
            startPos = originPos;
            Projectile.Center = startPos;
            Projectile.velocity = Vector2.Zero;
        }

        Projectile.netUpdate = true;
    }

    private bool IsDuplicate()
    {
        foreach (Projectile p in Main.ActiveProjectiles)
        {
            if (p.whoAmI == Projectile.whoAmI || p.type != Type || p.ModProjectile is not TheSun other)
                continue;

            if (other.State > State || (other.State == State && (other.timer > timer || (other.timer == timer && p.whoAmI < Projectile.whoAmI))))
                return true;
        }
        return false;
    }

    private void InitClient()
    {
        clientInit = true;
        ClearSpawnPending();

        impactPos = TargetPos;
        if (exitOffset == Vector2.Zero)
            exitOffset = new Vector2(0f, -1250f);
        if (fallbackOriginOffset == Vector2.Zero)
            fallbackOriginOffset = new Vector2(0f, -980f);
        exitPos = TargetPos + exitOffset;

        if (fromDay && SkySunMoonDetour.IsSkySunOnScreen())
        {
            useSkySun = true;
            originPos = SkySunMoonDetour.GetSunSkyWorldPos();
            Projectile.rotation = SkySunMoonDetour.SkySunRot;
            sunScale = SkyScale();
            inBG = State == 0;
        }
        else
        {
            useSkySun = false;
            originPos = TargetPos + fallbackOriginOffset;
            Projectile.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            sunScale = 3.8f;
            inBG = false;
        }

        startPos = State == 0 ? originPos : PullPos(originPos, 1f);
        diveStartScale = 5.4f;
        Projectile.Center = State >= 2 ? impactPos : startPos;
        Projectile.velocity = Vector2.Zero;

        if (State == 0 && timer <= 10f)
        {
            Player owner = Main.player[Projectile.owner];
            SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -0.45f, Volume = 1f }, owner.active ? owner.Center : TargetPos);
            LemonUtils.QuickScreenShake(startPos, 5f, 10f, 14, 6500f, "TheSunApproach");
        }
        else
        {
            spawnGlow = 0f;
            if (State >= 1)
                enteredDive = true;
            if (State >= 2)
            {
                sunScale = maxSunScale;
                glowPower = 1.75f;
                playedImpactVfx = true;
            }
            if (State >= 3)
            {
                enteredReturn = true;
                returnStartRot = Projectile.rotation;
            }
        }
    }

    private void BeginDive()
    {
        if (enteredDive)
            return;

        enteredDive = true;
        bool skyLive = useSkySun && !Main.dedServ && SkySunMoonDetour.HasLiveSkySun;
        Vector2 liveOrigin = skyLive ? SkySunMoonDetour.GetSunSkyWorldPos() : originPos;
        startPos = PullPos(liveOrigin, 1f);
        diveStartScale = 5.4f;
        inBG = false;
        trailCount = 0;

        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item117 with { Pitch = -0.55f, Volume = 1.2f }, startPos);
    }

    private void BeginImpact(Color accent)
    {
        impactPos = TargetPos;
        sunScale = maxSunScale;

        if (!playedImpactVfx)
        {
            playedImpactVfx = true;
            impactFlash = 1f;

            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.45f, Volume = 1.35f }, impactPos);
                SoundEngine.PlaySound(SoundID.NPCDeath14 with { Pitch = -0.55f, Volume = 1.2f }, impactPos);
                SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with { Pitch = -0.35f, Volume = 1.1f }, impactPos);

                LemonUtils.QuickScreenShake(impactPos, 30f, 13f, 40, 6500f, "TheSunImpact");

                float rim = 30f * maxSunScale;
                for (int i = 0; i < 72; i++)
                {
                    float ang = MathHelper.TwoPi * (i / 72f) + Main.rand.NextFloat(-0.08f, 0.08f);
                    Vector2 dir = ang.ToRotationVector2();
                    Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.2f, 0.8f));

                    ParticleSystem.SpawnParticle(ParticleID.Streak, impactPos + dir * Main.rand.NextFloat(rim * 0.15f, rim * 0.55f), dir * Main.rand.NextFloat(20f, 48f), col, 1f, Main.rand.NextFloat(1f, 1.9f), data0: Main.rand.NextFloat(14f, 24f));

                    if (i % 2 == 0)
                        ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, impactPos + dir * Main.rand.NextFloat(rim * 0.1f, rim * 0.5f), dir * Main.rand.NextFloat(8f, 22f), col, 0.95f, Main.rand.NextFloat(0.75f, 1.35f), data0: 32f, data1: 2f, data2: 18f, data3: 0.91f);
                }

                for (int i = 0; i < 36; i++)
                {
                    Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
                    Color col = Color.Lerp(accent, new Color(255, 100, 35), Main.rand.NextFloat(0.25f, 0.7f));
                    ParticleSystem.SpawnParticle(ParticleID.Gas, impactPos + dir * Main.rand.NextFloat(rim * 0.25f, rim * 0.95f), dir * Main.rand.NextFloat(4.5f, 13.5f), col, 0.85f, Main.rand.NextFloat(1.6f, 2.6f), data0: 0.03f);
                }
            }
        }

        if (!spawnedImpactProj && Projectile.owner == Main.myPlayer)
        {
            spawnedImpactProj = true;
            float baseAngle = -MathHelper.PiOver2 + Main.rand.NextFloat(-0.15f, 0.15f);
            int beamType = ProjectileType<TheSunBeam>();
            float sweepDir = Main.rand.NextBool(2) ? 1 : -1;
            float beamCount = 10;
            for (int i = 0; i < (int)beamCount; i++)
            {
                float angle = baseAngle + MathHelper.TwoPi * (i / beamCount);
                Projectile.NewProjectile(
                    Projectile.GetSource_FromThis(),
                    impactPos,
                    Vector2.Zero,
                    beamType,
                    (int)(Projectile.damage * 0.75f),
                    Projectile.knockBack * 0.35f,
                    Projectile.owner,
                    angle,
                    i % 2 == 0 ? 1f : 0f,
                    sweepDir
                );
            }
        }
    }

    private void BeginReturn()
    {
        if (enteredReturn)
            return;

        enteredReturn = true;
        returnStartRot = Projectile.rotation;
        trailCount = 0;
        exitPos = impactPos + exitOffset;

        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.15f, Volume = 0.85f }, impactPos);
    }

    public override bool? CanDamage() => State == 1 || (State == 2 && timer <= 12f);

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float radius = 30f * sunScale;
        Vector2 closest = new(
            MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom)
        );
        return Vector2.DistanceSquared(Projectile.Center, closest) <= radius * radius;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.OnFire, 1250);
        target.AddBuff(BuffID.OnFire3, 1250);
    }

    public override void AI()
    {
        if (Main.netMode == NetmodeID.Server && IsDuplicate())
        {
            Projectile.Kill();
            return;
        }

        if (!Main.dedServ && !clientInit)
            InitClient();

        Projectile.timeLeft = Math.Max(Projectile.timeLeft, 60);

        if (spawnGlow > 0f)
        {
            spawnGlow = MathF.Max(0f, spawnGlow - 0.045f);
            glowSpin += 0.14f;
        }

        if (impactFlash > 0f)
            impactFlash = MathF.Max(0f, impactFlash - 0.035f);

        timer++;
        Color accent = SkySunMoonDetour.GetSunSolidAccent();
        float rawBrightness = 0f;

        if (State == 0)
        {
            float t = Utils.GetLerpValue(0f, 30f, timer, true);
            float ease = t * t;
            glowPower = MathHelper.Lerp(0f, 0.35f, ease);
            rawBrightness = MathHelper.Lerp(0f, 0.24f, ease);

            bool skyLive = useSkySun && !Main.dedServ && SkySunMoonDetour.HasLiveSkySun;
            Vector2 liveOrigin = skyLive ? SkySunMoonDetour.GetSunSkyWorldPos() : originPos;
            if (skyLive)
                originPos = liveOrigin;

            inBG = skyLive && t < 0.65f;
            Projectile.Center = PullPos(liveOrigin, ease);
            Projectile.velocity = Vector2.Zero;
            sunScale = MathHelper.Lerp(skyLive ? SkyScale() : 3.8f, 5.4f, ease);
            Projectile.rotation += spinSpeed * t * 0.5f;
            trailCount = 0;

            DoShake(0.55f + 0.45f * t);

            if (timer >= 30f)
            {
                State = 1;
                lastSyncedState = 1;
                timer = 0f;
                BeginDive();

                if (Projectile.owner == Main.myPlayer)
                    Projectile.netUpdate = true;
            }
        }
        else if (State == 1)
        {
            BeginDive();
            inBG = false;

            float t = Utils.GetLerpValue(0f, 28f, timer, true);
            float ease = MathHelper.Lerp(t * t, t * t * t, 0.6f);

            Vector2 next = Vector2.Lerp(startPos, TargetPos, ease);
            Projectile.velocity = next - Projectile.Center;
            Projectile.Center = next;
            sunScale = MathHelper.Lerp(diveStartScale, maxSunScale, MathHelper.SmoothStep(0f, 1f, t));
            glowPower = MathHelper.Lerp(0.35f, 1.6f, MathHelper.SmoothStep(0f, 1f, t));
            rawBrightness = MathHelper.Lerp(0.24f, 0.96f, t * t);
            Projectile.rotation += spinSpeed * (0.75f + t * 1.15f);

            DoShake(0.95f + 0.55f * t);

            if (!Main.dedServ)
            {
                if (Projectile.velocity.LengthSquared() > 4f)
                    PushTrail(Projectile.Center, Projectile.velocity.ToRotation());

                Vector2 sunOrigin = useSkySun && SkySunMoonDetour.HasLiveSkySun ? SkySunMoonDetour.GetSunSkyWorldPos() : originPos;
                Vector2 fromOrigin = Projectile.Center - sunOrigin;
                Vector2 backDir = fromOrigin.LengthSquared() > 16f
                    ? -Vector2.Normalize(fromOrigin)
                    : -(TargetPos - startPos).SafeNormalize(Vector2.UnitY);
                Vector2 perp = new(-backDir.Y, backDir.X);
                float radius = 29f * sunScale;

                float dist = Vector2.Distance(Projectile.Center, TargetPos);
                float far = Utils.GetLerpValue(90f, 520f, dist, true) * MathHelper.Lerp(1f, 0.35f, Utils.GetLerpValue(0.65f, 1f, t, true));
                int count = (int)MathF.Round(MathHelper.Lerp(3f, 10f, far));

                for (int i = 0; i < count; i++)
                {
                    float side = Main.rand.NextFloat(-1f, 1f);
                    float edge = MathF.Sign(side) * MathHelper.Lerp(0.55f, 1.1f, MathF.Abs(side));
                    Vector2 pos = Projectile.Center + perp * (edge * radius) + backDir * Main.rand.NextFloat(radius * 0.2f, radius * 0.85f);
                    Vector2 dir = backDir.RotatedBy(-edge * 0.08f + Main.rand.NextFloat(-0.04f, 0.04f));
                    Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.25f, 0.85f));
                    ParticleSystem.SpawnParticle(ParticleID.Streak, pos, dir * Main.rand.NextFloat(18f, 34f), col, 0.95f, Main.rand.NextFloat(0.8f, 1.55f), data0: Main.rand.NextFloat(10f, 16f));
                }

                if (Projectile.velocity.LengthSquared() > 4f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float side = Main.rand.NextFloat(-0.8f, 0.8f);
                        Vector2 pos = Projectile.Center + perp * (side * radius) + backDir * Main.rand.NextFloat(radius * 0.6f, radius * 1.2f);
                        Vector2 vel = backDir.RotatedBy(Main.rand.NextFloat(-0.18f, 0.18f)) * Main.rand.NextFloat(4f, 9.5f);
                        Color col = Color.Lerp(accent, new Color(255, 100, 35), Main.rand.NextFloat(0.25f, 0.7f));
                        ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, 0.6f, Main.rand.NextFloat(1.3f, 2f), data0: 0.02f);
                    }

                    if (Main.rand.NextBool(2))
                    {
                        float side = Main.rand.NextFloat(-0.85f, 0.85f);
                        Vector2 pos = Projectile.Center + perp * (side * radius) + backDir * Main.rand.NextFloat(radius * 0.5f, radius * 1.1f);
                        Vector2 vel = backDir.RotatedBy(Main.rand.NextFloat(-0.12f, 0.12f)) * Main.rand.NextFloat(6f, 14f);
                        ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, pos, vel, Color.Lerp(accent, Color.White, 0.5f), 0.9f, Main.rand.NextFloat(0.45f, 0.8f), data0: 16f, data1: 2f, data2: 9f, data3: 0.92f);
                    }
                }
            }

            if (timer >= 30f)
            {
                Projectile.Center = TargetPos;
                Projectile.velocity = Vector2.Zero;
                glowPower = 1.75f;
                State = 2;
                lastSyncedState = 2;
                timer = 0f;

                BeginImpact(accent);

                if (Projectile.owner == Main.myPlayer)
                    Projectile.netUpdate = true;
            }
        }
        else if (State == 2)
        {
            BeginImpact(accent);
            inBG = false;

            float t = Utils.GetLerpValue(0f, 58f, timer, true);
            float shakeT = 1f - Utils.GetLerpValue(0f, 28f, timer, true);
            glowPower = MathHelper.Lerp(1.75f, 1.15f, t);
            rawBrightness = MathHelper.Lerp(1f, 0.68f, t);

            Projectile.Center = impactPos + Main.rand.NextVector2Circular(5f * shakeT, 5f * shakeT);
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation += spinSpeed * 0.12f;
            trailCount = Math.Max(0, trailCount - 2);

            DoShake(0.6f * shakeT);

            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Vector2 pos = impactPos + Main.rand.NextVector2Circular(260f, 260f);
                Vector2 dir = (pos - impactPos).SafeNormalize(-Vector2.UnitY);
                ParticleSystem.SpawnParticle(ParticleID.Gas, pos, dir * Main.rand.NextFloat(2f, 6.5f) + new Vector2(0f, -1.5f), Color.Lerp(accent, new Color(255, 110, 40), 0.45f), 0.65f, Main.rand.NextFloat(1.4f, 2.3f), data0: 0.03f);
            }

            if (timer >= 90f)
            {
                State = 3;
                lastSyncedState = 3;
                timer = 0f;
                BeginReturn();

                if (Projectile.owner == Main.myPlayer)
                    Projectile.netUpdate = true;
            }
        }
        else
        {
            BeginReturn();
            float t = Utils.GetLerpValue(0f, 45f, timer, true);
            float ease = MathHelper.SmoothStep(0f, 1f, t);
            bool backToSky = useSkySun && Main.dayTime && (Main.dedServ || SkySunMoonDetour.HasLiveSkySun);

            glowPower = MathHelper.Lerp(1.15f, 0f, ease);
            rawBrightness = MathHelper.Lerp(0.68f, 0f, ease);

            Vector2 goalPos = backToSky && !Main.dedServ ? SkySunMoonDetour.GetSunSkyWorldPos() : exitPos;
            float goalScale = backToSky ? SkyScale() : 0.6f;
            inBG = backToSky && t >= 0.45f;

            Vector2 next = Vector2.Lerp(impactPos, goalPos, ease);
            Projectile.velocity = next - Projectile.Center;
            Projectile.Center = next;
            sunScale = MathHelper.Lerp(maxSunScale, goalScale, ease);
            alpha = backToSky ? 1f : 1f - Utils.GetLerpValue(0.55f, 1f, t, true);

            DoShake(0.35f * (1f - t));

            if (backToSky && !Main.dedServ)
                Projectile.rotation = returnStartRot + MathHelper.WrapAngle(SkySunMoonDetour.SkySunRot - returnStartRot) * ease;
            else
                Projectile.rotation += spinSpeed * (1f - t * 0.7f);

            if (!Main.dedServ)
            {
                if (!inBG && Projectile.velocity.LengthSquared() > 4f)
                    PushTrail(Projectile.Center, Projectile.velocity.ToRotation());
                else
                    trailCount = Math.Max(0, trailCount - 2);

                float radius = 26f * sunScale;
                if (t < 0.75f && Projectile.velocity.LengthSquared() > 4f)
                {
                    Vector2 backDir = -Projectile.velocity.SafeNormalize(-Vector2.UnitY);
                    Vector2 perp = new(-backDir.Y, backDir.X);

                    for (int i = 0; i < 4; i++)
                    {
                        float side = Main.rand.NextFloat(-1f, 1f);
                        float edge = MathF.Sign(side) * MathHelper.Lerp(0.5f, 1f, MathF.Abs(side));
                        Vector2 pos = Projectile.Center + perp * (edge * radius) + backDir * Main.rand.NextFloat(radius * 0.25f, radius * 0.85f);
                        Vector2 dir = backDir.RotatedBy(-edge * 0.06f + Main.rand.NextFloat(-0.04f, 0.04f));
                        ParticleSystem.SpawnParticle(ParticleID.Streak, pos, dir * Main.rand.NextFloat(12f, 22f), Color.Lerp(accent, Color.White, 0.55f), 0.85f * alpha, Main.rand.NextFloat(0.55f, 1f), data0: 10f);
                    }
                }

                if (Main.rand.NextBool(2))
                    ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center + Main.rand.NextVector2Circular(radius * 0.75f, radius * 0.75f), -Projectile.velocity * 0.12f, Color.Lerp(accent, Color.White, 0.45f), 0.85f * alpha, Main.rand.NextFloat(0.35f, 0.7f), data0: 16f, data1: 2f, data2: 8f, data3: 0.93f);
            }

            if (timer > 45f)
            {
                Brightness = 0f;
                if (!Main.dedServ && backToSky && !playedReturnEndSound)
                {
                    playedReturnEndSound = true;
                    SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.2f, Volume = 0.75f }, goalPos);
                }

                if (Projectile.owner == Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient || timer > 55f)
                    Projectile.Kill();
            }
        }

        if (!Main.dedServ)
        {
            Vector2 screenMid = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
            float close = Utils.GetLerpValue(2800f, 650f, Vector2.Distance(Projectile.Center, screenMid), true);
            float sizeT = Utils.GetLerpValue(1f, maxSunScale, sunScale, true);
            Brightness = rawBrightness * MathHelper.Lerp(0.2f, 1f, close * MathHelper.Lerp(0.45f, 1f, sizeT));

            Vector3 tint = Vector3.Lerp(accent.ToVector3(), Vector3.One, 0.55f);
            float basePower = MathHelper.Clamp((1.1f + glowPower * 1.4f + impactFlash * 1.1f) * (0.55f + sunScale * 0.1f), 0.9f, 3.2f) * alpha;
            if (inBG)
                basePower *= 0.45f;

            Lighting.AddLight(Projectile.Center, tint * (basePower * 1.3f));

            float coreRadius = 28f * sunScale;
            float maxRange = coreRadius + MathHelper.Lerp(160f, 760f, sizeT) * (1f + impactFlash * 0.45f);
            int rays = sunScale >= 6f ? 40 : 24;
            Rectangle view = new((int)Main.screenPosition.X - 240, (int)Main.screenPosition.Y - 240, Main.screenWidth + 480, Main.screenHeight + 480);

            for (int i = 0; i < rays; i++)
            {
                Vector2 dir = (MathHelper.TwoPi * (i / (float)rays)).ToRotationVector2();
                float power = basePower;

                for (float dist = 48f; dist <= maxRange; dist += 48f)
                {
                    Vector2 pos = Projectile.Center + dir * dist;
                    if (!view.Contains((int)pos.X, (int)pos.Y))
                        break;

                    int tx = (int)(pos.X / 16f);
                    int ty = (int)(pos.Y / 16f);
                    if (!WorldGen.InWorld(tx, ty, 2))
                        break;

                    float falloff = 1f - Utils.GetLerpValue(coreRadius, maxRange, dist, true) * 0.65f;
                    Lighting.AddLight(pos, tint * (power * falloff));

                    if (dist > coreRadius)
                    {
                        Tile tile = Main.tile[tx, ty];
                        if (tile.HasUnactuatedTile && Main.tileSolid[tile.TileType] && !Main.tileSolidTop[tile.TileType])
                        {
                            power *= 0.55f;
                            if (power < 0.2f)
                                break;
                        }
                    }
                }
            }
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ && State == 3 && !playedReturnEndSound && useSkySun && Main.dayTime && SkySunMoonDetour.HasLiveSkySun)
        {
            playedReturnEndSound = true;
            SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.2f, Volume = 0.75f }, SkySunMoonDetour.GetSunSkyWorldPos());
        }
    }

    private Vector2 PullPos(Vector2 liveOrigin, float ease)
    {
        Vector2 toTarget = TargetPos - liveOrigin;
        float dist = toTarget.Length();
        float frac = dist > 540f ? 135f / dist : 0.25f;
        return liveOrigin + toTarget * (ease * frac);
    }

    private void PushTrail(Vector2 pos, float rot)
    {
        for (int i = trailPos.Length - 1; i > 0; i--)
        {
            trailPos[i] = trailPos[i - 1];
            trailRot[i] = trailRot[i - 1];
        }
        trailPos[0] = pos;
        trailRot[0] = rot;
        trailCount = Math.Min(trailCount + 1, trailPos.Length);
    }

    private void DoShake(float mult)
    {
        if (Main.dedServ || Main.GameUpdateCount % 3 != 0)
            return;

        Vector2 screenMid = Main.screenPosition + new Vector2(Main.screenWidth, Main.screenHeight) * 0.5f;
        float close = Utils.GetLerpValue(2600f, 180f, Vector2.Distance(Projectile.Center, screenMid), true);
        float size = Utils.GetLerpValue(0.8f, maxSunScale, sunScale, true);
        float strength = MathHelper.Clamp((3f + 16f * close * size) * mult, 0f, 18f);

        if (strength > 0.5f)
            LemonUtils.QuickScreenShake(Projectile.Center, strength, 11f, 6, 6500f, "TheSunApproach");
    }

    private static float SkyScale() =>
        (SkySunMoonDetour.HasLiveSkySun ? SkySunMoonDetour.SkySunScale : 1.1f) * SkySunMoonDetour.BgToWorldScale();

    private void GetDrawPose(bool bgPass, out Vector2 drawPos, out float drawScale, out float drawRot)
    {
        if (State == 0 && useSkySun && SkySunMoonDetour.HasLiveSkySun)
        {
            float t = Utils.GetLerpValue(0f, 30f, timer, true);
            float ease = t * t;
            Vector2 pos = PullPos(SkySunMoonDetour.GetSunSkyWorldPos(), ease);
            float scale = MathHelper.Lerp(SkyScale(), 5.4f, ease);

            drawPos = bgPass ? SkySunMoonDetour.WorldToBgPos(pos) : pos - Main.screenPosition;
            drawScale = bgPass ? scale * SkySunMoonDetour.WorldToBgScale() : scale;
            drawRot = Projectile.rotation;
            return;
        }

        if (State == 3 && useSkySun && Main.dayTime && SkySunMoonDetour.HasLiveSkySun)
        {
            float t = Utils.GetLerpValue(0f, 45f, timer, true);
            float ease = MathHelper.SmoothStep(0f, 1f, t);

            if (bgPass)
            {
                drawPos = Vector2.Lerp(SkySunMoonDetour.WorldToBgPos(impactPos), SkySunMoonDetour.SkySunPos, ease);
                drawScale = MathHelper.Lerp(maxSunScale * SkySunMoonDetour.WorldToBgScale(), SkySunMoonDetour.SkySunScale, ease);
            }
            else
            {
                drawPos = Vector2.Lerp(impactPos, SkySunMoonDetour.GetSunSkyWorldPos(), ease) - Main.screenPosition;
                drawScale = MathHelper.Lerp(maxSunScale, SkyScale(), ease);
            }

            drawRot = returnStartRot + MathHelper.WrapAngle(SkySunMoonDetour.SkySunRot - returnStartRot) * ease;
            return;
        }

        drawPos = bgPass ? SkySunMoonDetour.WorldToBgPos(Projectile.Center) : Projectile.Center - Main.screenPosition;
        drawScale = bgPass ? sunScale * SkySunMoonDetour.WorldToBgScale() : sunScale;
        drawRot = Projectile.rotation;
    }

    public void DrawInSurfaceBG(SpriteBatch spriteBatch, Vector2 screenPos, Color lightColor)
    {
        if (!clientInit || !inBG)
            return;

        drewBG = true;
        GetDrawPose(true, out Vector2 pos, out float scale, out float rot);
        DrawSun(spriteBatch, pos, scale, rot, true);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!clientInit)
            return false;

        if (inBG && drewBG)
        {
            drewBG = false;
            return false;
        }
        drewBG = false;

        if (trailCount > 2)
        {
            Color accent = SkySunMoonDetour.GetSunAccentColor();

            Main.spriteBatch.End();
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.4f);
            shader.UseOpacity(1.7f);
            shader.Apply();

            trailStrip.PrepareStrip(
                trailPos,
                trailRot,
                p =>
                {
                    float lead = Utils.GetLerpValue(0f, 0.14f, p, true);
                    float fade = 1f - p;
                    Color col = Color.Lerp(new Color(255, 250, 215), new Color(accent.R, accent.G, accent.B), Utils.GetLerpValue(0f, 0.55f, p, true));
                    col *= lead * fade * fade * (State == 3 ? 0.3f : 0.48f) * alpha;
                    col.A = 0;
                    return col;
                },
                p => MathHelper.Lerp(22f * sunScale, 6f, p) * Utils.GetLerpValue(0f, 0.12f, p, true),
                -Main.screenPosition,
                trailCount,
                true
            );
            trailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        GetDrawPose(false, out Vector2 pos, out float scale, out float rot);
        DrawSun(Main.spriteBatch, pos, scale, rot, false);
        return false;
    }

    private void DrawSun(SpriteBatch sb, Vector2 pos, float scale, float rot, bool bgPass)
    {
        Texture2D sunTex = SkySunMoonDetour.GetSunTexture(out Rectangle sunFrame, out Vector2 origin);
        Texture2D glowBall = HendecamTextures.GlowBallTexture.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;

        Color accent = SkySunMoonDetour.GetSunAccentColor();
        Color white = new(255, 252, 232, 0);
        Color tint = SkySunMoonDetour.GetSunDrawTint() * alpha;

        Matrix matrix = bgPass ? Main.BackgroundViewMatrix.TransformationMatrix : Main.GameViewMatrix.TransformationMatrix;
        float diameter = scale * MathF.Max(sunFrame.Width, sunFrame.Height);
        float boost = 1f + glowPower * 0.85f + impactFlash * 0.75f;
        float farHalo = (diameter / glowBall.Width) * 3.2f * boost;
        float midHalo = (diameter / glowBall.Width) * 2.05f * boost;
        float rimHalo = (diameter / glowBall.Width) * 1.38f;

        if (State != 0 && glowPower > 0.01f)
        {
            float pulse = 0.94f + 0.06f * MathF.Sin(Main.GlobalTimeWrappedHourly * 10f);
            float intensity = MathHelper.Clamp(glowPower, 0f, 1.75f) * (bgPass ? 0.5f : 1f) * alpha;

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, matrix);

            sb.Draw(glowBall, pos, null, accent * (0.48f * intensity), 0f, glowOrigin, farHalo * pulse, SpriteEffects.None, 0f);
            sb.Draw(glowBall, pos, null, Color.Lerp(accent, white, 0.35f) * (0.68f * intensity), 0f, glowOrigin, midHalo, SpriteEffects.None, 0f);
            sb.Draw(glowBall, pos, null, white * (0.6f * intensity), 0f, glowOrigin, rimHalo, SpriteEffects.None, 0f);

            if (!bgPass && State == 1 && Projectile.velocity.LengthSquared() > 16f)
            {
                Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitY);
                float dirRot = dir.ToRotation();
                Vector2 bowPos = pos + dir * (diameter * 0.46f);
                float unit = diameter / glowBall.Width;

                sb.Draw(glowBall, bowPos, null, accent * (0.9f * alpha), dirRot, glowOrigin, new Vector2(unit * 0.44f, unit * 1.6f), SpriteEffects.None, 0f);
                sb.Draw(glowBall, bowPos + dir * (diameter * 0.04f), null, white * (0.98f * alpha), dirRot, glowOrigin, new Vector2(unit * 0.2f, unit * 1.15f), SpriteEffects.None, 0f);
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, matrix);
        }

        sb.Draw(sunTex, pos, sunFrame, tint, rot, origin, scale, SpriteEffects.None, 0f);

        if (spawnGlow > 0f || impactFlash > 0.02f)
        {
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, matrix);

            if (spawnGlow > 0f)
            {
                Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
                float gScale = 2f * MathF.Cos(MathHelper.PiOver2 * spawnGlow);
                float gAlpha = MathF.Sqrt(spawnGlow) * alpha;
                Vector2 tearScale = new Vector2(0.28f, 1.3f) * (1.8f + scale * 0.25f) * gScale;

                sb.Draw(glowBall, pos, null, accent * (0.7f * gAlpha), 0f, glowOrigin, rimHalo * (0.85f + gScale * 0.25f), SpriteEffects.None, 0f);
                sb.Draw(tear, pos, null, new Color(255, 255, 240, 0) * gAlpha, glowSpin, tear.Size() * 0.5f, tearScale, SpriteEffects.None, 0f);
                sb.Draw(tear, pos, null, accent * gAlpha, glowSpin + MathHelper.PiOver2, tear.Size() * 0.5f, tearScale, SpriteEffects.None, 0f);
            }

            if (impactFlash > 0.02f)
            {
                float f = impactFlash * impactFlash;
                sb.Draw(glowBall, pos, null, accent * (0.95f * f), 0f, glowOrigin, midHalo * (0.85f + (1f - impactFlash) * 1.8f), SpriteEffects.None, 0f);
                sb.Draw(glowBall, pos, null, white * f, 0f, glowOrigin, rimHalo * (0.85f + (1f - impactFlash) * 1f), SpriteEffects.None, 0f);
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, matrix);
        }
    }
}