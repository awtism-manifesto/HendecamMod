using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Projectiles.Mounts;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Mounts
{
    public class ApacheMountPlayer : ModPlayer
    {
        public bool IsRidingApache => Player.mount.Active && Player.mount.Type == ModContent.MountType<ApacheMount>();
        private bool wasRidingApache;

        internal Color CachedDrawColor = Color.White;
        internal float CachedDrawScale = 1f;
        internal Texture2D CachedBackTexture;
        internal Texture2D CachedFrontTexture;

        public int Facing = 1;
        public float BodyRotation;
        public Vector2 BodyPos;
        public Vector2 BodyRecoilOffset;
        public Vector2 AimWorldPos;

        public Vector2 FrontGunPivot;
        public Vector2 BodyGunPivot;
        public Vector2 TopGunPivot;
        public Vector2 BodyGunMuzzlePos;
        public Vector2 TopGunMuzzlePos;
        public Vector2 RotorPos;
        public Vector2 TailRotorPos;

        public Vector2 LocalBodyPos;
        public Vector2 LocalFrontGunPivot;
        public Vector2 LocalBodyGunPivot;
        public Vector2 LocalTopGunPivot;
        public Vector2 LocalBodyGunMuzzlePos;
        public Vector2 LocalTopGunMuzzlePos;

        public float BodyGunRotation;
        public float TargetBodyGunRotation;
        public float TopGunRotation;
        public float TargetTopGunRotation;
        public Vector2 BodyGunRecoil;
        public Vector2 TopGunRecoil;
        public float BodyGunMuzzleGlow;
        public float TopGunMuzzleGlow;

        public int BodyGunFrame;
        public int BodyGunFrameCounter;
        public int TopGunFrame;
        private bool topGunAnimating;
        private int topGunAnimCounter;

        private int bodyGunFireCooldown;
        private int bodyGunAimTimer;
        private int topGunFireCooldown;
        private int topGunAimTimer;
        public int ShoverAimTimer;
        private int shoverLockHoldTimer;
        private int shoverCooldown;

        private int BodyGunFireRate = 6;
        private int BodyGunBaseDamage = 55;
        private int TopGunFireRate = 25;
        private int TopGunBaseDamage = 110;
        private int ShoverRocketBaseDamage = 300;
        private const int ShoverDescendTicks = 18;
        private const int ShoverLockTicks = 12;
        private const int ShoverPullbackHoldTicks = 8;
        private const int ShoverTotalAimTicks = ShoverDescendTicks + ShoverLockTicks + ShoverPullbackHoldTicks;
        private const int ShoverCooldownTicks = 95;

        public const int RotorBladeCount = 4;
        public const int RotorTrailLength = 24;
        public Vector2[][] RotorTrailPos;
        public float[][] RotorTrailRot;
        public Vector2[][] TailRotorTrailPos;
        public float[][] TailRotorTrailRot;
        public int CurrentDrawingBlade;

        public float RotorSpinFactor = 0.08f;
        public float RotorAngle;
        public float RotorSpeed = 0.24f;
        public float RotorRadiusX = 80f;
        public float RotorRadiusY = 12f;
        public float RotorTrailArc = 1.25f;
        public float RotorTrailPersistence = 1f;
        public float RotorWidthMultiplier = 1.25f;
        public float RotorPosScale = 0.55f;

        public float TailRotorAngle;
        public float TailRotorSpeed = 0.42f;
        public float TailRotorRadiusX = 11f;
        public float TailRotorRadiusY = 11f;
        public float TailRotorTrailArc = 2.6f;
        public float TailRotorTrailPersistence = 0.5f;
        public float TailRotorWidthMultiplier = 1.0f;
        public float TailRotorPosScale = 0.75f;

        private float ActiveSpinCurve => MathHelper.Lerp(0.1f, 1f, RotorSpinFactor * RotorSpinFactor);
        private float ActiveRotorArc => MathHelper.Max(0.18f, RotorTrailArc * ActiveSpinCurve);
        private float ActiveTailRotorArc => MathHelper.Max(0.35f, TailRotorTrailArc * ActiveSpinCurve);

        private void EnsureRotorArrays()
        {
            if (RotorTrailPos != null)
                return;

            RotorTrailPos = new Vector2[RotorBladeCount][];
            RotorTrailRot = new float[RotorBladeCount][];
            TailRotorTrailPos = new Vector2[RotorBladeCount][];
            TailRotorTrailRot = new float[RotorBladeCount][];

            for (int i = 0; i < RotorBladeCount; i++)
            {
                RotorTrailPos[i] = new Vector2[RotorTrailLength];
                RotorTrailRot[i] = new float[RotorTrailLength];
                TailRotorTrailPos[i] = new Vector2[RotorTrailLength];
                TailRotorTrailRot[i] = new float[RotorTrailLength];
            }
        }

        public void OnMountStart()
        {
            Facing = Player.direction;
            BodyRotation = 0f;
            RotorSpinFactor = 0.08f;
            BodyRecoilOffset = Vector2.Zero;
            BodyGunRecoil = Vector2.Zero;
            TopGunRecoil = Vector2.Zero;
            BodyGunMuzzleGlow = 0f;
            TopGunMuzzleGlow = 0f;
            ShoverAimTimer = 0;
            shoverLockHoldTimer = 0;
            bodyGunAimTimer = 0;
            topGunAimTimer = 0;
            topGunAnimating = false;
            topGunAnimCounter = 0;
            TopGunFrame = 0;

            float neutral = Facing == -1 ? 0f : MathHelper.Pi;
            BodyGunRotation = neutral;
            TargetBodyGunRotation = neutral;
            TopGunRotation = neutral;
            TargetTopGunRotation = neutral;

            EnsureRotorArrays();
            UpdateKinematics(updateTrails: true);
        }

        public void OnMountEnd()
        {
            Player.fullRotation = 0f;
            BodyRotation = 0f;
            RotorSpinFactor = 0.08f;
            ShoverAimTimer = 0;
            shoverLockHoldTimer = 0;
            topGunAnimating = false;
            TopGunFrame = 0;
            wasRidingApache = false;
        }

        public override bool CanUseItem(Item item)
        {
            if (IsRidingApache)
                return item.mountType == ModContent.MountType<ApacheMount>();

            return base.CanUseItem(item);
        }

        public override void HideDrawLayers(PlayerDrawSet drawInfo)
        {
            if (!IsRidingApache)
                return;

            PlayerDrawLayers.Skin.Hide();
            PlayerDrawLayers.Leggings.Hide();
            PlayerDrawLayers.Shoes.Hide();
            PlayerDrawLayers.ArmOverItem.Hide();
            PlayerDrawLayers.HandOnAcc.Hide();
            PlayerDrawLayers.HeldItem.Hide();
            PlayerDrawLayers.Shield.Hide();
            PlayerDrawLayers.Wings.Hide();
            PlayerDrawLayers.WaistAcc.Hide();
        }

        private bool IsGrounded()
        {
            if (Player.velocity.Y < 0f)
                return false;

            if (Collision.SolidCollision(new Vector2(Player.position.X, Player.position.Y + Player.height), Player.width, 2))
                return true;

            if (!Player.controlDown)
            {
                int leftTile = (int)(Player.position.X / 16f);
                int rightTile = (int)((Player.position.X + Player.width - 0.01f) / 16f);
                int bottomTile = (int)((Player.position.Y + Player.height + 1f) / 16f);

                for (int x = leftTile; x <= rightTile; x++)
                {
                    Tile tile = Framing.GetTileSafely(x, bottomTile);
                    if (tile.HasUnactuatedTile && Main.tileSolidTop[tile.TileType])
                    {
                        float tileTopY = bottomTile * 16f;
                        if (MathF.Abs((Player.position.Y + Player.height) - tileTopY) <= 2f)
                            return true;
                    }
                }
            }

            return false;
        }

        public override void PreUpdateMovement()
        {
            if (!IsRidingApache)
                return;

            if (IsGrounded() && !Player.controlUp && !Player.controlJump)
            {
                Player.controlLeft = false;
                Player.controlRight = false;
                Player.velocity.X *= 0.95f;
            }
        }

        public override void PostUpdate()
        {
            if (!IsRidingApache)
            {
                if (wasRidingApache)
                    OnMountEnd();
                return;
            }

            wasRidingApache = true;
            EnsureRotorArrays();

            RotorSpinFactor = MathHelper.Min(1f, RotorSpinFactor + 0.012f);

            if (bodyGunFireCooldown > 0) bodyGunFireCooldown--;
            if (bodyGunAimTimer > 0) bodyGunAimTimer--;
            if (topGunFireCooldown > 0) topGunFireCooldown--;
            if (topGunAimTimer > 0) topGunAimTimer--;
            if (ShoverAimTimer > 0) ShoverAimTimer--;
            if (shoverLockHoldTimer > 0) shoverLockHoldTimer--;
            if (shoverCooldown > 0) shoverCooldown--;

            bool isLocal = Player.whoAmI == Main.myPlayer;
            bool canFire = isLocal && !Player.dead && !Player.CCed && !Player.mouseInterface && !Main.mapFullscreen;

            if (isLocal)
                AimWorldPos = Main.MouseWorld;

            if (canFire && Main.mouseMiddle && shoverCooldown <= 0 && ShoverAimTimer <= 0)
            {
                ShoverAimTimer = ShoverTotalAimTicks;
                shoverLockHoldTimer = ShoverDescendTicks + ShoverLockTicks;
                shoverCooldown = ShoverCooldownTicks;

                int dmg = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(ShoverRocketBaseDamage);
                Projectile.NewProjectile(
                    Player.GetSource_FromThis(),
                    BodyPos == Vector2.Zero ? Player.MountedCenter : BodyPos,
                    Vector2.Zero,
                    ModContent.ProjectileType<ApacheMountShovingRocket>(),
                    dmg,
                    12f,
                    Player.whoAmI,
                    ai0: ShoverDescendTicks,
                    ai1: ShoverLockTicks
                );
            }

            if (ShoverAimTimer > 0)
            {
                if (shoverLockHoldTimer > 0)
                {
                    Vector2 bodyRef = BodyPos == Vector2.Zero ? Player.MountedCenter : BodyPos;
                    Vector2 rocketRef = bodyRef + new Vector2(4f * Facing, 32f).RotatedBy(BodyRotation);
                    Vector2 aimOrigin = Vector2.DistanceSquared(AimWorldPos, rocketRef) > 64f * 64f ? rocketRef : bodyRef;
                    float targetAimAngle = (AimWorldPos - aimOrigin).ToRotation();
                    AimBody360(targetAimAngle, 0.24f, 0.22f);
                }

                Player.direction = Facing;
            }
            else
            {
                Facing = Player.direction;
                float targetLean = IsGrounded() ? 0f : MathHelper.Clamp(Player.velocity.X * 0.03f, -0.35f, 0.35f);
                BodyRotation = MathHelper.Lerp(BodyRotation, targetLean, 0.14f);
            }

            Player.fullRotation = BodyRotation;
            Player.fullRotationOrigin = Player.MountedCenter - Player.position;

            UpdateKinematics(updateTrails: false);

            bool pressingLeft = canFire && Main.mouseLeft;
            bool pressingRight = canFire && Main.mouseRight;

            if (pressingLeft)
                bodyGunAimTimer = Math.Max(bodyGunAimTimer, 12);
            if (pressingRight)
                topGunAimTimer = Math.Max(topGunAimTimer, 20);

            float neutralAngle = Facing == -1 ? 0f : MathHelper.Pi;
            float forwardAngle = neutralAngle + BodyRotation;

            TargetBodyGunRotation = bodyGunAimTimer > 0
                ? (AimWorldPos - BodyGunPivot).ToRotation() + MathHelper.Pi
                : forwardAngle;

            TargetTopGunRotation = topGunAimTimer > 0
                ? (AimWorldPos - TopGunPivot).ToRotation() + MathHelper.Pi
                : forwardAngle;

            BodyGunRotation = Utils.AngleLerp(BodyGunRotation, TargetBodyGunRotation, bodyGunAimTimer > 0 ? 0.22f : 0.10f);
            TopGunRotation = Utils.AngleLerp(TopGunRotation, TargetTopGunRotation, topGunAimTimer > 0 ? 0.12f : 0.15f);

            UpdateMuzzles();

            if (pressingLeft && bodyGunFireCooldown <= 0)
            {
                bodyGunFireCooldown = BodyGunFireRate;
                Vector2 shootDir = new Vector2(-1f, 0f).RotatedBy(BodyGunRotation);
                Vector2 vel = shootDir.RotatedByRandom(MathHelper.ToRadians(3f)) * 22f;

                BodyGunRecoil = -shootDir * 6f;
                BodyRecoilOffset += -shootDir * 1.1f;
                BodyGunMuzzleGlow = 1f;
                SoundEngine.PlaySound(SoundID.Item11, BodyGunPivot);

                int dmg = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(BodyGunBaseDamage);
                Projectile.NewProjectile(
                    Player.GetSource_FromThis(),
                    BodyGunMuzzlePos,
                    vel,
                    ModContent.ProjectileType<ApacheMountBullet>(),
                    dmg,
                    2f,
                    Player.whoAmI
                );
            }

            if (pressingRight && topGunFireCooldown <= 0)
            {
                topGunFireCooldown = TopGunFireRate;
                Vector2 shootDir = new Vector2(-1f, 0f).RotatedBy(TopGunRotation);

                TopGunRecoil = -shootDir * 9f;
                BodyRecoilOffset += -shootDir * 2.5f;
                TopGunMuzzleGlow = 1f;
                SoundEngine.PlaySound(SoundID.Item61, TopGunPivot);

                topGunAnimating = true;
                topGunAnimCounter = 0;
                TopGunFrame = 1;

                int dmg = (int)Player.GetTotalDamage(DamageClass.Generic).ApplyTo(TopGunBaseDamage);
                Projectile.NewProjectile(
                    Player.GetSource_FromThis(),
                    TopGunMuzzlePos,
                    shootDir * 20f,
                    ModContent.ProjectileType<ApacheMountRocket>(),
                    dmg,
                    5f,
                    Player.whoAmI
                );
            }

            UpdateGunAnimation(pressingLeft || bodyGunFireCooldown > 1, ref BodyGunFrameCounter, ref BodyGunFrame, 3, 3);

            if (topGunAnimating)
            {
                if (++topGunAnimCounter >= 4)
                {
                    topGunAnimCounter = 0;
                    TopGunFrame++;
                    if (TopGunFrame >= 3)
                    {
                        TopGunFrame = 0;
                        topGunAnimating = false;
                    }
                }
            }
            else
            {
                TopGunFrame = 0;
            }

            BodyRecoilOffset = Vector2.Lerp(BodyRecoilOffset, Vector2.Zero, 0.16f);
            BodyGunRecoil = Vector2.Lerp(BodyGunRecoil, Vector2.Zero, 0.35f);
            TopGunRecoil = Vector2.Lerp(TopGunRecoil, Vector2.Zero, 0.35f);
            BodyGunMuzzleGlow = MathHelper.Max(0f, BodyGunMuzzleGlow - 0.14f);
            TopGunMuzzleGlow = MathHelper.Max(0f, TopGunMuzzleGlow - 0.09f);

            UpdateKinematics(updateTrails: true);
            SpawnRotorGroundWind();
        }

        private void SpawnRotorGroundWind()
        {
            if (Main.dedServ || IsGrounded() || RotorSpinFactor <= 0.15f)
                return;

            float maxDistTiles = 6f;
            float windWidth = 180f;

            RaycastData ray = Helpers.QuickRaycast(BodyPos, Vector2.UnitY, maxDistTiles: maxDistTiles);
            if (!ray.Hit)
                return;

            float maxDistPixels = maxDistTiles * 16f;
            float proximity = 1f - Utils.GetLerpValue(32f, maxDistPixels, ray.Length, true);
            if (proximity <= 0.05f)
                return;

            float intensity = proximity * ActiveSpinCurve;
            int perSideCount = 2;

            for (int side = -1; side <= 1; side += 2)
            {
                for (int k = 0; k < perSideCount; k++)
                {
                    float frac = (k + Main.rand.NextFloat(0f, 1f)) / perSideCount;
                    float offsetX = side * MathHelper.Lerp(4f, windWidth * 0.5f, frac);
                    Vector2 linePos = ray.End + new Vector2(offsetX, Main.rand.NextFloat(-6f, 5f));

                    float outwardSpeed = MathHelper.Lerp(2.4f, 6.5f, proximity) * ActiveSpinCurve * Main.rand.NextFloat(0.9f, 1.1f);
                    Vector2 lineVel = new(side * outwardSpeed + Player.velocity.X * 0.15f, Main.rand.NextFloat(-0.5f, 0.2f));

                    Color lineColor = Color.Lerp(Color.LightCyan, Color.SlateGray, Main.rand.NextFloat(0.2f, 0.7f));
                    lineColor.A = (byte)(Main.rand.Next(85, 145) * intensity);

                    ParticleSystem.SpawnParticle(
                        ParticleID.Gas,
                        linePos,
                        lineVel,
                        lineColor,
                        Main.rand.NextFloat(0.55f, 0.9f) * MathHelper.Lerp(0.35f, 1f, intensity),
                        Main.rand.NextFloat(0.85f, 1.35f) * MathHelper.Lerp(0.2f, 0.75f, proximity),
                        data0: Main.rand.NextFloat(0.03f, 0.06f)
                    );
                }
            }
        }

        private void AimBody360(float targetAimAngle, float rotLerp, float maxTurnSpeed)
        {
            float currentAimAngle = new Vector2(Facing, 0f).RotatedBy(BodyRotation).ToRotation();
            float angleDiff = MathHelper.WrapAngle(targetAimAngle - currentAimAngle);
            float turnStep = MathHelper.Clamp(angleDiff * rotLerp, -maxTurnSpeed, maxTurnSpeed);
            float newAimAngle = MathHelper.WrapAngle(currentAimAngle + turnStep);

            float cos = MathF.Cos(newAimAngle);
            if (Facing == 1 && cos < -0.08f)
                Facing = -1;
            else if (Facing == -1 && cos > 0.08f)
                Facing = 1;

            Player.direction = Facing;
            BodyRotation = Facing == -1
                ? MathHelper.WrapAngle(newAimAngle + MathHelper.Pi)
                : newAimAngle;
        }

        private static void UpdateGunAnimation(bool active, ref int counter, ref int frame, int speed, int frameCount)
        {
            if (!active)
            {
                frame = 0;
                counter = 0;
                return;
            }

            if (++counter > speed)
            {
                counter = 0;
                frame = (frame + 1) % frameCount;
            }
        }

        public void UpdateKinematics(bool updateTrails)
        {
            Vector2 pivotWorld = Player.MountedCenter;
            Vector2 seatOffset = new(-20f * Facing, 8f);

            BodyPos = pivotWorld + seatOffset.RotatedBy(BodyRotation) + BodyRecoilOffset;
            FrontGunPivot = BodyPos + new Vector2(66f * Facing, 4f).RotatedBy(BodyRotation);
            BodyGunPivot = BodyPos + new Vector2(-12f * Facing, 8f).RotatedBy(BodyRotation) + BodyGunRecoil;
            TopGunPivot = BodyPos + new Vector2(-36f * Facing, -24f).RotatedBy(BodyRotation) + TopGunRecoil;
            RotorPos = BodyPos + new Vector2(0f * Facing, -40f).RotatedBy(BodyRotation);
            TailRotorPos = BodyPos + new Vector2(-90f * Facing, -8f).RotatedBy(BodyRotation);

            LocalBodyPos = pivotWorld + seatOffset + BodyRecoilOffset.RotatedBy(-BodyRotation);
            LocalFrontGunPivot = LocalBodyPos + new Vector2(66f * Facing, 4f);
            LocalBodyGunPivot = LocalBodyPos + new Vector2(-12f * Facing, 8f) + BodyGunRecoil.RotatedBy(-BodyRotation);
            LocalTopGunPivot = LocalBodyPos + new Vector2(-36f * Facing, -24f) + TopGunRecoil.RotatedBy(-BodyRotation);

            UpdateMuzzles();

            if (!updateTrails || Main.dedServ)
                return;

            EnsureRotorArrays();

            float spinCurve = ActiveSpinCurve;
            float activeRotorArc = ActiveRotorArc;
            float activeTailRotorArc = ActiveTailRotorArc;

            int spinDir = Facing;
            RotorAngle = MathHelper.WrapAngle(RotorAngle + RotorSpeed * spinCurve * spinDir);
            TailRotorAngle = MathHelper.WrapAngle(TailRotorAngle + TailRotorSpeed * spinCurve * spinDir);

            for (int b = 0; b < RotorBladeCount; b++)
            {
                float bladeOffset = b * MathHelper.PiOver2;

                for (int i = 0; i < RotorTrailLength; i++)
                {
                    float progress = i / (float)(RotorTrailLength - 1);

                    float mainAngle = RotorAngle + bladeOffset - progress * activeRotorArc * spinDir;
                    Vector2 mainWorldVec = new Vector2(MathF.Cos(mainAngle) * RotorRadiusX, MathF.Sin(mainAngle) * RotorRadiusY).RotatedBy(BodyRotation);
                    RotorTrailPos[b][i] = RotorPos + mainWorldVec * RotorPosScale;
                    RotorTrailRot[b][i] = mainWorldVec.ToRotation() + MathHelper.PiOver2;

                    float tailAngle = TailRotorAngle + bladeOffset - progress * activeTailRotorArc * spinDir;
                    Vector2 tailWorldVec = new Vector2(MathF.Cos(tailAngle) * TailRotorRadiusX, MathF.Sin(tailAngle) * TailRotorRadiusY).RotatedBy(BodyRotation);
                    TailRotorTrailPos[b][i] = TailRotorPos + tailWorldVec * TailRotorPosScale;
                    TailRotorTrailRot[b][i] = tailWorldVec.ToRotation() + MathHelper.PiOver2;
                }
            }
        }

        private void UpdateMuzzles()
        {
            float bodyBarrelLen = !Main.dedServ ? ApacheMount.BodyGunTexture.Value.Width * 0.55f : 22f;
            float topBarrelLen = !Main.dedServ ? ApacheMount.TopGunTexture.Value.Width * 0.62f : 22f;

            BodyGunMuzzlePos = BodyGunPivot + new Vector2(-bodyBarrelLen, 0f).RotatedBy(BodyGunRotation);
            TopGunMuzzlePos = TopGunPivot + new Vector2(-topBarrelLen, -2f * (MathF.Cos(TopGunRotation) >= 0f ? 1f : -1f)).RotatedBy(TopGunRotation);

            Vector2 pivotWorld = Player.MountedCenter;
            LocalBodyGunMuzzlePos = pivotWorld + (BodyGunMuzzlePos - pivotWorld).RotatedBy(-BodyRotation);
            LocalTopGunMuzzlePos = pivotWorld + (TopGunMuzzlePos - pivotWorld).RotatedBy(-BodyRotation);
        }

        public Color MainRotorStripColors(float progressOnStrip)
        {
            Color baseCol = new(115, 130, 144, 255);
            baseCol.A /= 3;
            return baseCol * MathF.Pow(1f - progressOnStrip, RotorTrailPersistence);
        }

        public Color TailRotorStripColors(float progressOnStrip)
        {
            Color result = new(115, 130, 144, 255);
            result.A /= 3;
            return result * MathF.Pow(1f - progressOnStrip, TailRotorTrailPersistence);
        }

        public float MainRotorStripWidth(float progressOnStrip)
        {
            float sampleAngle = RotorAngle + CurrentDrawingBlade * MathHelper.PiOver2 - progressOnStrip * ActiveRotorArc * Facing;
            Vector2 localVec = new(MathF.Cos(sampleAngle) * RotorRadiusX, MathF.Sin(sampleAngle) * RotorRadiusY);
            return localVec.Length() * RotorWidthMultiplier;
        }

        public float TailRotorStripWidth(float progressOnStrip)
        {
            float sampleAngle = TailRotorAngle + CurrentDrawingBlade * MathHelper.PiOver2 - progressOnStrip * ActiveTailRotorArc * Facing;
            Vector2 localVec = new(MathF.Cos(sampleAngle) * TailRotorRadiusX, MathF.Sin(sampleAngle) * TailRotorRadiusY);
            return localVec.Length() * TailRotorWidthMultiplier;
        }
    }
}