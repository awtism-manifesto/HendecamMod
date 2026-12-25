using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Buffs;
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

public class TheFuckingMoon : ModProjectile, ISurfaceBGDrawable
{
    private int State
    {
        get => (int)Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    private Vector2 TargetPos => new(Projectile.ai[1], Projectile.ai[2]);

    public SurfaceBGLayer BackgroundLayer => SurfaceBGLayer.BeforeFar;
    public bool HidesSkyMoon => fromNight && Projectile.active;
    public float LightLoss { get; private set; }

    private static uint pendingUntil;
    private static uint serverLockUntil;

    private bool clientInit;
    private bool fromNight;
    private bool useSkyMoon;
    private bool enteredDive;
    private bool playedImpactVfx;
    private bool spawnedImpactProj;
    private bool enteredReturn;
    private bool playedReturnEndSound;
    private bool inBG;
    private bool drewBG;

    private int lastSyncedState;
    private float timer;
    private float moonScale = 1f;
    private float diveStartScale = 3.8f;
    private float maxMoonScale = 6f;
    private float returnStartRot;
    private float fullPhaseBlend;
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
        int type = ProjectileType<TheFuckingMoon>();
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
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3600;
    }

    public override void SetDefaults()
    {
        Projectile.width = 64;
        Projectile.height = 64;
        Projectile.penetrate = -1;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<StupidDamage>();
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 22;
        Projectile.timeLeft = 240;
        Projectile.netImportant = true;
    }

    public override bool ShouldUpdatePosition() => false;

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(fromNight);
        writer.Write(timer);
        writer.Write(spinSpeed);
        writer.WriteVector2(fallbackOriginOffset);
        writer.WriteVector2(exitOffset);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        bool netFromNight = reader.ReadBoolean();
        float netTimer = reader.ReadSingle();
        float netSpinSpeed = reader.ReadSingle();
        Vector2 netFallbackOrigin = reader.ReadVector2();
        Vector2 netExitOffset = reader.ReadVector2();

        if (Main.netMode == NetmodeID.MultiplayerClient && Projectile.owner == Main.myPlayer)
            return;

        fromNight = netFromNight;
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
        fromNight = !Main.dayTime;
        spinSpeed = Main.rand.NextBool() ? 0.11f : -0.11f;
        fallbackOriginOffset = new Vector2(Main.rand.NextFloat(-240f, 240f), -840f);
        exitOffset = new Vector2(Main.rand.NextFloat(-220f, 220f), -1080f);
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
            if (p.whoAmI == Projectile.whoAmI || p.type != Type || p.ModProjectile is not TheFuckingMoon other)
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
            exitOffset = new Vector2(0f, -1080f);
        if (fallbackOriginOffset == Vector2.Zero)
            fallbackOriginOffset = new Vector2(0f, -840f);
        exitPos = TargetPos + exitOffset;

        if (fromNight && SkySunMoonDetour.IsSkyMoonOnScreen())
        {
            useSkyMoon = true;
            originPos = SkySunMoonDetour.GetSkyWorldPos();
            Projectile.rotation = SkySunMoonDetour.SkyMoonRot;
            moonScale = SkyScale();
            fullPhaseBlend = State == 0 ? 0f : 1f;
            inBG = State == 0;
        }
        else
        {
            useSkyMoon = false;
            originPos = TargetPos + fallbackOriginOffset;
            Projectile.rotation = Main.rand.NextFloat(MathHelper.TwoPi);
            moonScale = 2.6f;
            fullPhaseBlend = 1f;
            inBG = false;
        }

        startPos = State == 0 ? originPos : PullPos(originPos, 1f);
        diveStartScale = 3.8f;
        Projectile.Center = State >= 2 ? impactPos : startPos;
        Projectile.velocity = Vector2.Zero;

        if (State == 0 && timer <= 10f)
        {
            Player owner = Main.player[Projectile.owner];
            SoundEngine.PlaySound(SoundID.Item122 with { Pitch = -0.35f, Volume = 0.9f }, owner.active ? owner.Center : TargetPos);
            LemonUtils.QuickScreenShake(startPos, 4f, 9f, 12, 6000f, "TheFuckingMoonApproach");
        }
        else
        {
            spawnGlow = 0f;
            if (State >= 1)
                enteredDive = true;
            if (State >= 2)
            {
                moonScale = maxMoonScale;
                glowPower = 1.5f;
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
        bool skyLive = useSkyMoon && !Main.dedServ && SkySunMoonDetour.HasLiveSkyMoon;
        Vector2 liveOrigin = skyLive ? SkySunMoonDetour.GetSkyWorldPos() : originPos;
        startPos = PullPos(liveOrigin, 1f);
        diveStartScale = 3.8f;
        inBG = false;
        trailCount = 0;

        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item117 with { Pitch = -0.5f, Volume = 1.1f }, startPos);
    }

    private void BeginImpact(Color accent)
    {
        impactPos = TargetPos;
        moonScale = maxMoonScale;

        if (!playedImpactVfx)
        {
            playedImpactVfx = true;
            impactFlash = 1f;

            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item14 with { Pitch = -0.4f, Volume = 1.25f }, impactPos);
                SoundEngine.PlaySound(SoundID.NPCDeath14 with { Pitch = -0.5f, Volume = 1.1f }, impactPos);
                SoundEngine.PlaySound(SoundID.DD2_ExplosiveTrapExplode with { Pitch = -0.3f, Volume = 1f }, impactPos);

                LemonUtils.QuickScreenShake(impactPos, 24f, 12f, 34, 5500f, "TheFuckingMoonImpact");

                float rim = 24f * maxMoonScale;
                for (int i = 0; i < 60; i++)
                {
                    float ang = MathHelper.TwoPi * (i / 60f) + Main.rand.NextFloat(-0.08f, 0.08f);
                    Vector2 dir = ang.ToRotationVector2();
                    Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.15f, 0.75f));

                    ParticleSystem.SpawnParticle(ParticleID.Streak, impactPos + dir * Main.rand.NextFloat(rim * 0.15f, rim * 0.55f), dir * Main.rand.NextFloat(16f, 40f), col, 1f, Main.rand.NextFloat(0.85f, 1.65f), data0: Main.rand.NextFloat(12f, 20f));

                    if (i % 2 == 0)
                        ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, impactPos + dir * Main.rand.NextFloat(rim * 0.1f, rim * 0.5f), dir * Main.rand.NextFloat(6f, 18f), col, 0.95f, Main.rand.NextFloat(0.6f, 1.1f), data0: 30f, data1: 2f, data2: 16f, data3: 0.91f);
                }

                for (int i = 0; i < 30; i++)
                {
                    Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
                    Color col = Color.Lerp(accent, Color.SlateGray, Main.rand.NextFloat(0.3f, 0.7f));
                    ParticleSystem.SpawnParticle(ParticleID.Gas, impactPos + dir * Main.rand.NextFloat(rim * 0.25f, rim * 0.95f), dir * Main.rand.NextFloat(3.5f, 11.5f), col, 0.8f, Main.rand.NextFloat(1.3f, 2.2f), data0: 0.03f);
                }
            }
        }

        if (!spawnedImpactProj && Projectile.owner == Main.myPlayer)
        {
            spawnedImpactProj = true;
            Projectile.NewProjectile(
                Projectile.GetSource_FromThis(),
                impactPos,
                Vector2.Zero,
                ProjectileType<MoonExplosion>(),
                (int)(Projectile.damage * 2f),
                Projectile.knockBack,
                Projectile.owner,
                0f,
                400f
            );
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
            SoundEngine.PlaySound(SoundID.Item122 with { Pitch = 0.25f, Volume = 0.75f }, impactPos);
    }

    public override bool? CanDamage() => State == 1 || (State == 2 && timer <= 8f);

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float radius = 24f * moonScale;
        Vector2 closest = new(
            MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right),
            MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom)
        );
        return Vector2.DistanceSquared(Projectile.Center, closest) <= radius * radius;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffType<MoonBurn>(), 1200);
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
            impactFlash = MathF.Max(0f, impactFlash - 0.04f);

        timer++;
        Color accent = SkySunMoonDetour.GetMoonSolidAccent();

        if (State == 0)
        {
            float t = Utils.GetLerpValue(0f, 28f, timer, true);
            float ease = t * t;
            LightLoss = fromNight ? MathHelper.SmoothStep(0f, 1f, t) : 0f;
            glowPower = MathHelper.Lerp(0f, 0.2f, ease);
            fullPhaseBlend = useSkyMoon ? Utils.GetLerpValue(0f, 18f, timer, true) : 1f;

            bool skyLive = useSkyMoon && !Main.dedServ && SkySunMoonDetour.HasLiveSkyMoon;
            Vector2 liveOrigin = skyLive ? SkySunMoonDetour.GetSkyWorldPos() : originPos;
            if (skyLive)
                originPos = liveOrigin;

            inBG = skyLive && t < 0.68f;
            Projectile.Center = PullPos(liveOrigin, ease);
            Projectile.velocity = Vector2.Zero;
            moonScale = MathHelper.Lerp(skyLive ? SkyScale() : 2.6f, 3.8f, ease);
            Projectile.rotation += spinSpeed * t * 0.5f;
            trailCount = 0;

            DoShake(0.45f + 0.35f * t);

            if (timer >= 28f)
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
            LightLoss = fromNight ? 1f : 0f;
            fullPhaseBlend = 1f;

            float t = Utils.GetLerpValue(0f, 26f, timer, true);
            float ease = MathHelper.Lerp(t * t, t * t * t, 0.6f);

            Vector2 next = Vector2.Lerp(startPos, TargetPos, ease);
            Projectile.velocity = next - Projectile.Center;
            Projectile.Center = next;
            moonScale = MathHelper.Lerp(diveStartScale, maxMoonScale, MathHelper.SmoothStep(0f, 1f, t));
            glowPower = MathHelper.Lerp(0.2f, 1.35f, MathHelper.SmoothStep(0f, 1f, t));
            Projectile.rotation += spinSpeed * (0.75f + t * 1.15f);

            DoShake(0.75f + 0.45f * t);

            if (!Main.dedServ)
            {
                if (Projectile.velocity.LengthSquared() > 4f)
                    PushTrail(Projectile.Center, Projectile.velocity.ToRotation());

                Vector2 moonOrigin = useSkyMoon && SkySunMoonDetour.HasLiveSkyMoon ? SkySunMoonDetour.GetSkyWorldPos() : originPos;
                Vector2 fromOrigin = Projectile.Center - moonOrigin;
                Vector2 backDir = fromOrigin.LengthSquared() > 16f
                    ? -Vector2.Normalize(fromOrigin)
                    : -(TargetPos - startPos).SafeNormalize(Vector2.UnitY);
                Vector2 perp = new(-backDir.Y, backDir.X);
                float radius = 23f * moonScale;

                float dist = Vector2.Distance(Projectile.Center, TargetPos);
                float far = Utils.GetLerpValue(80f, 480f, dist, true) * MathHelper.Lerp(1f, 0.35f, Utils.GetLerpValue(0.65f, 1f, t, true));
                int count = (int)MathF.Round(MathHelper.Lerp(2f, 8f, far));

                for (int i = 0; i < count; i++)
                {
                    float side = Main.rand.NextFloat(-1f, 1f);
                    float edge = MathF.Sign(side) * MathHelper.Lerp(0.55f, 1.08f, MathF.Abs(side));
                    Vector2 pos = Projectile.Center + perp * (edge * radius) + backDir * Main.rand.NextFloat(radius * 0.2f, radius * 0.9f);
                    Vector2 dir = backDir.RotatedBy(-edge * 0.08f + Main.rand.NextFloat(-0.04f, 0.04f));
                    Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.25f, 0.85f));
                    ParticleSystem.SpawnParticle(ParticleID.Streak, pos, dir * Main.rand.NextFloat(16f, 30f), col, 0.9f, Main.rand.NextFloat(0.65f, 1.3f), data0: Main.rand.NextFloat(9f, 14f));
                }

                if (Projectile.velocity.LengthSquared() > 4f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float side = Main.rand.NextFloat(-0.78f, 0.78f);
                        Vector2 pos = Projectile.Center + perp * (side * radius) + backDir * Main.rand.NextFloat(radius * 0.65f, radius * 1.25f);
                        Vector2 vel = backDir.RotatedBy(Main.rand.NextFloat(-0.18f, 0.18f)) * Main.rand.NextFloat(3.5f, 8.5f);
                        Color col = Color.Lerp(accent, Color.LightSlateGray, Main.rand.NextFloat(0.4f, 0.75f));
                        ParticleSystem.SpawnParticle(ParticleID.Gas, pos, vel, col, 0.55f, Main.rand.NextFloat(1f, 1.65f), data0: 0.02f);
                    }

                    if (Main.rand.NextBool(2))
                    {
                        float side = Main.rand.NextFloat(-0.85f, 0.85f);
                        Vector2 pos = Projectile.Center + perp * (side * radius) + backDir * Main.rand.NextFloat(radius * 0.55f, radius * 1.15f);
                        Vector2 vel = backDir.RotatedBy(Main.rand.NextFloat(-0.12f, 0.12f)) * Main.rand.NextFloat(5f, 12f);
                        ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, pos, vel, Color.Lerp(accent, Color.White, 0.45f), 0.85f, Main.rand.NextFloat(0.35f, 0.65f), data0: 16f, data1: 2f, data2: 9f, data3: 0.92f);
                    }
                }
            }

            if (timer >= 26f)
            {
                Projectile.Center = TargetPos;
                Projectile.velocity = Vector2.Zero;
                glowPower = 1.5f;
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
            LightLoss = fromNight ? 1f : 0f;
            fullPhaseBlend = 1f;

            float t = Utils.GetLerpValue(0f, 22f, timer, true);
            glowPower = MathHelper.Lerp(1.5f, 1.15f, t);

            Projectile.Center = impactPos + Main.rand.NextVector2Circular(4f * (1f - t), 4f * (1f - t));
            Projectile.velocity = Vector2.Zero;
            Projectile.rotation += spinSpeed * 0.12f;
            trailCount = Math.Max(0, trailCount - 2);

            DoShake(0.45f * (1f - t));

            if (!Main.dedServ && Main.rand.NextBool(2))
            {
                Vector2 pos = impactPos + Main.rand.NextVector2Circular(180f, 180f);
                Vector2 dir = (pos - impactPos).SafeNormalize(-Vector2.UnitY);
                ParticleSystem.SpawnParticle(ParticleID.Gas, pos, dir * Main.rand.NextFloat(1.5f, 5f) + new Vector2(0f, -1.5f), Color.Lerp(accent, Color.SlateGray, 0.5f), 0.6f, Main.rand.NextFloat(1.1f, 1.8f), data0: 0.03f);
            }

            if (timer >= 22f)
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
            float t = Utils.GetLerpValue(0f, 42f, timer, true);
            float ease = MathHelper.SmoothStep(0f, 1f, t);
            bool backToSky = useSkyMoon && !Main.dayTime && (Main.dedServ || SkySunMoonDetour.HasLiveSkyMoon);

            LightLoss = fromNight ? 1f - MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(0.25f, 1f, t, true)) : 0f;
            glowPower = MathHelper.Lerp(1.15f, 0f, ease);
            fullPhaseBlend = backToSky ? 1f - Utils.GetLerpValue(22f, 40f, timer, true) : 1f;

            Vector2 goalPos = backToSky && !Main.dedServ ? SkySunMoonDetour.GetSkyWorldPos() : exitPos;
            float goalScale = backToSky ? SkyScale() : 0.45f;
            inBG = backToSky && t >= 0.45f;

            Vector2 next = Vector2.Lerp(impactPos, goalPos, ease);
            Projectile.velocity = next - Projectile.Center;
            Projectile.Center = next;
            moonScale = MathHelper.Lerp(maxMoonScale, goalScale, ease);
            alpha = backToSky ? 1f : 1f - Utils.GetLerpValue(0.55f, 1f, t, true);

            DoShake(0.25f * (1f - t));

            if (backToSky && !Main.dedServ)
                Projectile.rotation = returnStartRot + MathHelper.WrapAngle(SkySunMoonDetour.SkyMoonRot - returnStartRot) * ease;
            else
                Projectile.rotation += spinSpeed * (1f - t * 0.7f);

            if (!Main.dedServ)
            {
                if (!inBG && Projectile.velocity.LengthSquared() > 4f)
                    PushTrail(Projectile.Center, Projectile.velocity.ToRotation());
                else
                    trailCount = Math.Max(0, trailCount - 2);

                float radius = 20f * moonScale;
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
                        ParticleSystem.SpawnParticle(ParticleID.Streak, pos, dir * Main.rand.NextFloat(10f, 20f), Color.Lerp(accent, Color.White, 0.55f), 0.85f * alpha, Main.rand.NextFloat(0.45f, 0.85f), data0: 10f);
                    }
                }

                if (Main.rand.NextBool(2))
                    ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center + Main.rand.NextVector2Circular(radius * 0.75f, radius * 0.75f), -Projectile.velocity * 0.12f, Color.Lerp(accent, Color.White, 0.4f), 0.85f * alpha, Main.rand.NextFloat(0.3f, 0.58f), data0: 16f, data1: 2f, data2: 8f, data3: 0.93f);
            }

            if (timer > 42f)
            {
                LightLoss = 0f;
                if (!Main.dedServ && backToSky && !playedReturnEndSound)
                {
                    playedReturnEndSound = true;
                    SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.25f, Volume = 0.7f }, goalPos);
                }

                if (Projectile.owner == Main.myPlayer || Main.netMode != NetmodeID.MultiplayerClient || timer > 52f)
                    Projectile.Kill();
            }
        }

        if (!Main.dedServ)
        {
            Vector3 tint = Vector3.Lerp(accent.ToVector3(), Vector3.One, 0.55f);
            float power = MathHelper.Clamp((0.7f + glowPower * 2.2f + impactFlash * 1.4f) * (0.45f + moonScale * 0.16f), 0.7f, 4.2f) * alpha;
            if (inBG)
                power *= 0.45f;

            Lighting.AddLight(Projectile.Center, tint * (power * 1.25f));

            float r = 24f * moonScale;
            float reach = 1f + glowPower * 1.35f + impactFlash * 0.85f;
            if (r >= 60f)
            {
                for (int i = 0; i < 8; i++)
                    Lighting.AddLight(Projectile.Center + (MathHelper.TwoPi * (i / 8f)).ToRotationVector2() * (r * 0.6f * reach), tint * power);

                if (r >= 120f)
                {
                    for (int i = 0; i < 12; i++)
                        Lighting.AddLight(Projectile.Center + (MathHelper.TwoPi * (i / 12f)).ToRotationVector2() * (r * 1.15f * reach), tint * (power * 0.8f));

                    if (glowPower >= 0.35f)
                    {
                        for (int i = 0; i < 16; i++)
                            Lighting.AddLight(Projectile.Center + (MathHelper.TwoPi * (i / 16f)).ToRotationVector2() * (r * 1.75f * reach), tint * (power * 0.55f));
                    }
                }
            }
        }
    }

    public override void OnKill(int timeLeft)
    {
        if (!Main.dedServ && State == 3 && !playedReturnEndSound && useSkyMoon && !Main.dayTime && SkySunMoonDetour.HasLiveSkyMoon)
        {
            playedReturnEndSound = true;
            SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.25f, Volume = 0.7f }, SkySunMoonDetour.GetSkyWorldPos());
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
        float close = Utils.GetLerpValue(2400f, 150f, Vector2.Distance(Projectile.Center, screenMid), true);
        float size = Utils.GetLerpValue(0.6f, maxMoonScale, moonScale, true);
        float strength = MathHelper.Clamp((2.5f + 13f * close * size) * mult, 0f, 15f);

        if (strength > 0.5f)
            LemonUtils.QuickScreenShake(Projectile.Center, strength, 10f, 6, 5500f, "TheFuckingMoonApproach");
    }

    private static float SkyScale() =>
        (SkySunMoonDetour.HasLiveSkyMoon ? SkySunMoonDetour.SkyMoonScale : 1.1f) * SkySunMoonDetour.BgToWorldScale();

    private void GetDrawPose(bool bgPass, out Vector2 drawPos, out float drawScale, out float drawRot)
    {
        if (State == 0 && useSkyMoon && SkySunMoonDetour.HasLiveSkyMoon)
        {
            float t = Utils.GetLerpValue(0f, 28f, timer, true);
            float ease = t * t;
            Vector2 pos = PullPos(SkySunMoonDetour.GetSkyWorldPos(), ease);
            float scale = MathHelper.Lerp(SkyScale(), 3.8f, ease);

            drawPos = bgPass ? SkySunMoonDetour.WorldToBgPos(pos) : pos - Main.screenPosition;
            drawScale = bgPass ? scale * SkySunMoonDetour.WorldToBgScale() : scale;
            drawRot = Projectile.rotation;
            return;
        }

        if (State == 3 && useSkyMoon && !Main.dayTime && SkySunMoonDetour.HasLiveSkyMoon)
        {
            float t = Utils.GetLerpValue(0f, 42f, timer, true);
            float ease = MathHelper.SmoothStep(0f, 1f, t);

            if (bgPass)
            {
                drawPos = Vector2.Lerp(SkySunMoonDetour.WorldToBgPos(impactPos), SkySunMoonDetour.SkyMoonPos, ease);
                drawScale = MathHelper.Lerp(maxMoonScale * SkySunMoonDetour.WorldToBgScale(), SkySunMoonDetour.SkyMoonScale, ease);
            }
            else
            {
                drawPos = Vector2.Lerp(impactPos, SkySunMoonDetour.GetSkyWorldPos(), ease) - Main.screenPosition;
                drawScale = MathHelper.Lerp(maxMoonScale, SkyScale(), ease);
            }

            drawRot = returnStartRot + MathHelper.WrapAngle(SkySunMoonDetour.SkyMoonRot - returnStartRot) * ease;
            return;
        }

        drawPos = bgPass ? SkySunMoonDetour.WorldToBgPos(Projectile.Center) : Projectile.Center - Main.screenPosition;
        drawScale = bgPass ? moonScale * SkySunMoonDetour.WorldToBgScale() : moonScale;
        drawRot = Projectile.rotation;
    }

    public void DrawInSurfaceBG(SpriteBatch spriteBatch, Vector2 screenPos, Color lightColor)
    {
        if (!clientInit || !inBG)
            return;

        drewBG = true;
        GetDrawPose(true, out Vector2 pos, out float scale, out float rot);
        DrawMoon(spriteBatch, pos, scale, rot, true);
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
            Color accent = SkySunMoonDetour.GetMoonAccentColor();

            Main.spriteBatch.End();
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.4f);
            shader.UseOpacity(1.6f);
            shader.Apply();

            trailStrip.PrepareStrip(
                trailPos,
                trailRot,
                p =>
                {
                    float lead = Utils.GetLerpValue(0f, 0.14f, p, true);
                    float fade = 1f - p;
                    Color col = Color.Lerp(new Color(230, 246, 255), new Color(accent.R, accent.G, accent.B), Utils.GetLerpValue(0f, 0.55f, p, true));
                    col *= lead * fade * fade * (State == 3 ? 0.28f : 0.44f) * alpha;
                    col.A = 0;
                    return col;
                },
                p => MathHelper.Lerp(17f * moonScale, 4f, p) * Utils.GetLerpValue(0f, 0.12f, p, true),
                -Main.screenPosition,
                trailCount,
                true
            );
            trailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        GetDrawPose(false, out Vector2 pos, out float scale, out float rot);
        DrawMoon(Main.spriteBatch, pos, scale, rot, false);
        return false;
    }

    private void DrawMoon(SpriteBatch sb, Vector2 pos, float scale, float rot, bool bgPass)
    {
        Texture2D moonTex = SkySunMoonDetour.GetMoonFrames(out Rectangle phaseFrame, out Rectangle fullFrame, out Vector2 origin);
        Texture2D glowBall = HendecamTextures.GlowBallTexture.Value;
        Vector2 glowOrigin = glowBall.Size() * 0.5f;

        Color accent = SkySunMoonDetour.GetMoonAccentColor();
        Color white = new(245, 252, 255, 0);
        Color tint = SkySunMoonDetour.GetMoonDrawTint() * alpha;

        Matrix matrix = bgPass ? Main.BackgroundViewMatrix.TransformationMatrix : Main.GameViewMatrix.TransformationMatrix;
        float diameter = scale * MathF.Max(fullFrame.Width, fullFrame.Height);
        float boost = 1f + glowPower * 0.85f + impactFlash * 0.7f;
        float farHalo = (diameter / glowBall.Width) * 3.1f * boost;
        float midHalo = (diameter / glowBall.Width) * 1.95f * boost;
        float rimHalo = (diameter / glowBall.Width) * 1.32f;

        if (State != 0 && glowPower > 0.01f)
        {
            float pulse = 0.94f + 0.06f * MathF.Sin(Main.GlobalTimeWrappedHourly * 9f);
            float intensity = MathHelper.Clamp(glowPower, 0f, 1.5f) * (bgPass ? 0.5f : 1f) * alpha;

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, matrix);

            sb.Draw(glowBall, pos, null, accent * (0.42f * intensity), 0f, glowOrigin, farHalo * pulse, SpriteEffects.None, 0f);
            sb.Draw(glowBall, pos, null, Color.Lerp(accent, white, 0.35f) * (0.62f * intensity), 0f, glowOrigin, midHalo, SpriteEffects.None, 0f);
            sb.Draw(glowBall, pos, null, white * (0.55f * intensity), 0f, glowOrigin, rimHalo, SpriteEffects.None, 0f);

            if (!bgPass && State == 1 && Projectile.velocity.LengthSquared() > 16f)
            {
                Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitY);
                float dirRot = dir.ToRotation();
                Vector2 bowPos = pos + dir * (diameter * 0.46f);
                float unit = diameter / glowBall.Width;

                sb.Draw(glowBall, bowPos, null, accent * (0.85f * alpha), dirRot, glowOrigin, new Vector2(unit * 0.42f, unit * 1.55f), SpriteEffects.None, 0f);
                sb.Draw(glowBall, bowPos + dir * (diameter * 0.04f), null, white * (0.95f * alpha), dirRot, glowOrigin, new Vector2(unit * 0.18f, unit * 1.1f), SpriteEffects.None, 0f);
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, matrix);
        }

        bool sameFrame = phaseFrame == fullFrame;
        if (!sameFrame && fullPhaseBlend < 0.99f)
            sb.Draw(moonTex, pos, phaseFrame, tint, rot, origin, scale, SpriteEffects.None, 0f);
        if (sameFrame || fullPhaseBlend > 0.01f)
            sb.Draw(moonTex, pos, fullFrame, tint * (sameFrame ? 1f : fullPhaseBlend), rot, origin, scale, SpriteEffects.None, 0f);

        if (spawnGlow > 0f || impactFlash > 0.02f)
        {
            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, matrix);

            if (spawnGlow > 0f)
            {
                Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
                float gScale = 2f * MathF.Cos(MathHelper.PiOver2 * spawnGlow);
                float gAlpha = MathF.Sqrt(spawnGlow) * alpha;
                Vector2 tearScale = new Vector2(0.24f, 1.15f) * (1.6f + scale * 0.25f) * gScale;

                sb.Draw(glowBall, pos, null, accent * (0.65f * gAlpha), 0f, glowOrigin, rimHalo * (0.85f + gScale * 0.25f), SpriteEffects.None, 0f);
                sb.Draw(tear, pos, null, new Color(255, 255, 255, 0) * gAlpha, glowSpin, tear.Size() * 0.5f, tearScale, SpriteEffects.None, 0f);
                sb.Draw(tear, pos, null, accent * gAlpha, glowSpin + MathHelper.PiOver2, tear.Size() * 0.5f, tearScale, SpriteEffects.None, 0f);
            }

            if (impactFlash > 0.02f)
            {
                float f = impactFlash * impactFlash;
                sb.Draw(glowBall, pos, null, accent * (0.9f * f), 0f, glowOrigin, midHalo * (0.85f + (1f - impactFlash) * 1.7f), SpriteEffects.None, 0f);
                sb.Draw(glowBall, pos, null, white * f, 0f, glowOrigin, rimHalo * (0.85f + (1f - impactFlash) * 0.9f), SpriteEffects.None, 0f);
            }

            sb.End();
            sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, matrix);
        }
    }
}