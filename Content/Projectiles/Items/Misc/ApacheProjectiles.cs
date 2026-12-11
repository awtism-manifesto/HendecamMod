using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Utilities;
using HendecamMod.Content.Items.Mounts;
using HendecamMod.Content.NPCs.Town.AlpineNPC;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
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

namespace HendecamMod.Content.Projectiles.Mounts
{
    public class ApacheMountBullet : ModProjectile
    {
        public override string Texture => "HendecamMod/Content/Projectiles/Enemies/ApacheBoss/DartshipBullet";

        public MiscShaderData Shader => GameShaders.Misc["MagicMissile"];

        public VertexStrip TrailStrip = new();

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Projectile.type] = 30;
            ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 8;
            Projectile.height = 8;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.ignoreWater = true;
            Projectile.tileCollide = true;
            Projectile.timeLeft = 360;
            Projectile.penetrate = 1;
            Projectile.extraUpdates = 1;
        }

        public override void OnSpawn(IEntitySource source)
        {
            if (Projectile.velocity != Vector2.Zero)
            {
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
        }
        public override void AI()
        {
            if (Projectile.velocity != Vector2.Zero)
            {
                Projectile.rotation = Projectile.velocity.ToRotation();
            }

            Lighting.AddLight(Projectile.Center, 0.85f, 0.65f, 0.15f);

            if (!Main.dedServ && Main.rand.NextBool(6))
            {
                Dust spark = Dust.NewDustPerfect(
                    Projectile.Center + Main.rand.NextVector2Circular(2f, 2f),
                    DustID.OrangeTorch,
                    -Projectile.velocity * 0.12f,
                    0,
                    Color.DarkOrange,
                    0.55f * Projectile.scale
                );
                spark.noGravity = true;
            }
        }
        public override bool? CanHitNPC(NPC target)
        {
            if (target.friendly)
                return true;

            return null;
        }
        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;

            SoundEngine.PlaySound(SoundID.Item10 with { Pitch = 0.45f, Volume = 0.35f }, Projectile.Center);

            for (int i = 0; i < 6; i++)
            {
                Vector2 vel = (-Projectile.velocity.SafeNormalize(Vector2.UnitY)).RotatedByRandom(0.9f) * Main.rand.NextFloat(1.5f, 4.5f);
                Dust spark = Dust.NewDustPerfect(Projectile.Center, DustID.OrangeTorch, vel, 0, Color.OrangeRed, Main.rand.NextFloat(0.6f, 1.0f));
                spark.noGravity = true;
            }

            for (int i = 0; i < 3; i++)
            {
                Dust smoke = Dust.NewDustPerfect(Projectile.Center, DustID.Smoke, Main.rand.NextVector2Circular(1.5f, 1.5f), 120, default, Main.rand.NextFloat(0.6f, 1.0f));
                smoke.noGravity = true;
            }
        }

        public override Color? GetAlpha(Color lightColor)
        {
            return Color.White;
        }

        private Color StripColors(float progressOnStrip)
        {
            float fade = 1f - Utils.GetLerpValue(0f, 0.96f, progressOnStrip, true);
            Color color = Color.Lerp(new Color(220, 252, 255), Color.OrangeRed, Utils.GetLerpValue(0f, 0.45f, progressOnStrip, true));
            color *= fade * fade;
            color.A = (byte)(color.A * 0.45f);
            return color * Projectile.Opacity;
        }

        private float StripWidth(float progressOnStrip)
        {
            return MathHelper.Lerp(20f, 2f, progressOnStrip) * Projectile.scale;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Texture2D orbTex = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall").Value;

            Vector2 drawPos = Projectile.Center - Main.screenPosition;
            float rot = Projectile.velocity == Vector2.Zero ? Projectile.rotation : Projectile.velocity.ToRotation();

            Shader.Apply(null);
            TrailStrip.PrepareStrip(
                Projectile.oldPos,
                Projectile.oldRot,
                StripColors,
                StripWidth,
                Projectile.Size * 0.5f - Main.screenPosition,
                Projectile.oldPos.Length,
                true
            );
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();

            Vector2 orbOrigin = orbTex.Size() * 0.5f;
            Main.EntitySpriteDraw(
                orbTex,
                drawPos,
                null,
                Color.OrangeRed * (0.65f * Projectile.Opacity),
                rot,
                orbOrigin,
                new Vector2(0.42f, 0.15f) * Projectile.scale,
                SpriteEffects.None,
                0
            );

            Vector2 tearOrigin = tearTex.Size() * 0.5f;
            Main.EntitySpriteDraw(
                tearTex,
                drawPos,
                null,
                Color.OrangeRed * Projectile.Opacity,
                rot + MathHelper.PiOver2,
                tearOrigin,
                new Vector2(0.28f, 0.90f) * Projectile.scale,
                SpriteEffects.None,
                0
            );

            Main.EntitySpriteDraw(
                tearTex,
                drawPos,
                null,
                new Color(240, 252, 255, 0) * Projectile.Opacity,
                rot + MathHelper.PiOver2,
                tearOrigin,
                new Vector2(0.14f, 0.62f) * Projectile.scale,
                SpriteEffects.None,
                0
            );

            return false;
        }
    }

    public class ApacheMountRocket : ModProjectile
    {
        public MiscShaderData Shader = new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile")
            .UseProjectionMatrix(true)
            .UseImage0("Images/Extra_191")
            .UseImage1("Images/Extra_194")
            .UseImage2("Images/Extra_190")
            .UseSaturation(-2.8f)
            .UseOpacity(2f);

        public override string Texture => "HendecamMod/Content/Projectiles/Enemies/ApacheBoss/DartshipRocket";

        public static VertexStrip TrailStrip = new();

        private ref float Timer => ref Projectile.ai[0];
        private Vector2 StartPos = Vector2.Zero;
        public bool doExplode = false;
        public bool ExpertMode => Main.expertMode;
        public bool MasterMode => Main.masterMode;
        public bool LegendaryMode => (Main.getGoodWorld || Main.zenithWorld) && Main.masterMode;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Projectile.type] = 30;
            ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 18;
            Projectile.height = 18;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 300;
            Projectile.alpha = 0;
            Projectile.Opacity = 1f;
            Projectile.tileCollide = true;
            Projectile.scale = 0.75f;
        }

        public override void OnSpawn(IEntitySource source)
        {
            Player player = Main.player[Projectile.owner];
            StartPos = player.GetHCPlayer().MousePosition;
        }
        public override void AI()
        {
            Timer++;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (Timer < 10f)
            {
                Projectile.tileCollide = false;
            }
            else
            {
                Projectile.tileCollide = true;
                if (!Main.dedServ && Main.rand.NextBool(3))
                {
                    Vector2 tailPos = Projectile.Center - Projectile.rotation.ToRotationVector2() * 14f;
                    Dust d = Dust.NewDustPerfect(tailPos, DustID.SolarFlare, -Projectile.velocity * 0.15f, 100, default, 1.3f);
                    d.noGravity = true;
                }
            }
            if (doExplode)
            {
                if (Projectile.timeLeft > 3)
                {
                    Projectile.timeLeft = 3;
                }
                if (!Projectile.hide)
                {
                    Projectile.hide = true;

                    Projectile.Resize(100, 100);
                    SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);

                    if (Main.dedServ) return;
                    Color randColor;

                    for (int i = 0; i < 12; i++)
                    {
                        randColor = Main.rand.NextFromList(Color.Orange, Color.OrangeRed, Color.SlateGray, Color.Gray);
                        ParticleSystem.SpawnParticle(
                            ParticleID.Streak,
                            Projectile.Center,
                            Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat(2f, 4.5f),
                            randColor,
                            1f,
                            Main.rand.NextFloat(0.85f, 1.3f)
                        );
                    }
                    for (int i = 0; i < 18; i++)
                    {
                        randColor = Main.rand.NextFromList(Color.Orange, Color.OrangeRed, Color.SlateGray, Color.Gray);
                        ParticleSystem.SpawnParticle(
                            ParticleID.Gas,
                            Projectile.Center,
                            Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat(1f, 2.8f),
                            randColor,
                            0.95f,
                            Main.rand.NextFloat(0.6f, 0.95f),
                            data0: 0.03f
                        );
                    }
                }
            }
        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            doExplode = true;
            return false;
        }
        public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
        {
            width = 10;
            height = 10;
            fallThrough = StartPos != Vector2.Zero && (StartPos.Y - 20f >= Projectile.Center.Y);
            return true;
        }
        public override bool? CanHitNPC(NPC target)
        {
            if (target.friendly)
                return true;

            return null;
        }
        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            doExplode = true;
            base.OnHitNPC(target, hit, damageDone);
        }
        public override void OnKill(int timeLeft)
        {
        }

        private Color StripColors(float progressOnStrip)
        {
            Color color = Color.Lerp(new Color(255, 120, 0), new Color(15, 0, 0, 255), MathHelper.Clamp(progressOnStrip * 1.5f, 0f, 1f));
            color.A = (byte)(color.A * 0.6f);
            return color * (1f - progressOnStrip) * Projectile.Opacity;
        }

        private float StripWidth(float progressOnStrip)
        {
            return 40f * (1f - progressOnStrip * 0.5f) * Projectile.scale;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            Main.spriteBatch.End();

            Shader.Apply(null);
            Vector2 trailOffset = Projectile.Size * 0.5f - Projectile.rotation.ToRotationVector2() * 10f - Main.screenPosition;
            TrailStrip.PrepareStrip(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, trailOffset, Projectile.oldPos.Length, true);
            TrailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();

            Main.spriteBatch.Begin(
                SpriteSortMode.Deferred,
                BlendState.AlphaBlend,
                Main.DefaultSamplerState,
                DepthStencilState.None,
                Main.Rasterizer,
                null,
                Main.GameViewMatrix.TransformationMatrix
            );

            Texture2D rocketTex = TextureAssets.Projectile[Type].Value;
            Vector2 drawPos = Projectile.Center - Main.screenPosition;
            Vector2 origin = rocketTex.Size() / 2f;

            Main.EntitySpriteDraw(
                rocketTex,
                drawPos,
                null,
                lightColor * Projectile.Opacity,
                Projectile.rotation + MathHelper.PiOver2,
                origin,
                Projectile.scale,
                SpriteEffects.None,
                0
            );

            return false;
        }
    }

    public class ApacheMountShovingRocket : ModProjectile
    {
        public override string Texture => "HendecamMod/Content/Projectiles/Enemies/ApacheBoss/ShovingRocket";

        private static MiscShaderData trailShader;
        private static readonly VertexStrip trailStrip = new();

        public ref float DescendTicks => ref Projectile.ai[0];
        public ref float LockTicks => ref Projectile.ai[1];
        public ref float Timer => ref Projectile.localAI[0];

        public Vector2 LaunchDir = Vector2.UnitX;
        public float TargetTravelDist = 420f;
        public float TraveledDist;
        public bool Launched;

        private const float PullbackDuration = 8f;
        private float LaunchTick => DescendTicks + LockTicks;

        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.TrailCacheLength[Type] = 30;
            ProjectileID.Sets.TrailingMode[Type] = 2;
        }

        public override void SetDefaults()
        {
            Projectile.width = 20;
            Projectile.height = 20;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 300;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.Opacity = 1f;
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(Timer);
            writer.WriteVector2(LaunchDir);
            writer.Write(TargetTravelDist);
            writer.Write(TraveledDist);
            writer.Write(Launched);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            Timer = reader.ReadSingle();
            LaunchDir = reader.ReadVector2();
            TargetTravelDist = reader.ReadSingle();
            TraveledDist = reader.ReadSingle();
            Launched = reader.ReadBoolean();
        }

        public override bool? CanDamage()
        {
            return Launched && (Timer - LaunchTick > PullbackDuration);
        }
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            float point = 0f;
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float halfLen = 25f * Projectile.scale;
            return Collision.CheckAABBvLineCollision(
                targetHitbox.TopLeft(),
                targetHitbox.Size(),
                Projectile.Center - dir * halfLen,
                Projectile.Center + dir * halfLen,
                20f * Projectile.scale,
                ref point
            );
        }

        private void ResetTrailToCurrent()
        {
            for (int i = 0; i < Projectile.oldPos.Length; i++)
            {
                Projectile.oldPos[i] = Projectile.position;
                Projectile.oldRot[i] = Projectile.rotation;
            }
        }

        public override void AI()
        {
            if (DescendTicks <= 0f) DescendTicks = 18f;
            if (LockTicks <= 0f) LockTicks = 12f;

            Timer++;

            if (!Launched)
            {
                Player owner = Main.player[Projectile.owner];
                if (!owner.active || owner.dead)
                {
                    Projectile.Kill();
                    return;
                }

                ApacheMountPlayer mp = owner.GetModPlayer<ApacheMountPlayer>();
                if (!mp.IsRidingApache)
                {
                    Projectile.Kill();
                    return;
                }

                float deployProgress = MathHelper.Clamp(Timer / DescendTicks, 0f, 1f);
                float smoothDeploy = MathF.Sin(deployProgress * MathHelper.PiOver2);

                float hangOffsetY = MathHelper.Lerp(8f, 32f, smoothDeploy);
                Vector2 localHangOffset = new(4f * mp.Facing, hangOffsetY);
                Projectile.Center = mp.BodyPos + localHangOffset.RotatedBy(mp.BodyRotation);
                Projectile.velocity = Vector2.Zero;

                float forwardRot = mp.BodyRotation + (mp.Facing == -1 ? MathHelper.Pi : 0f);
                Projectile.rotation = forwardRot;
                ResetTrailToCurrent();

                if (Projectile.owner == Main.myPlayer && Timer < LaunchTick)
                    TargetTravelDist = MathHelper.Clamp(Vector2.Distance(Projectile.Center, Main.MouseWorld), 140f, 1100f);

                if (Timer >= LaunchTick)
                {
                    Launched = true;
                    LaunchDir = forwardRot.ToRotationVector2();
                    Projectile.rotation = forwardRot;
                    Projectile.velocity = -LaunchDir * 4.5f;

                    mp.BodyRecoilOffset += -LaunchDir * 6f;
                    Projectile.netUpdate = true;
                }
            }
            else
            {
                float launchElapsed = Timer - LaunchTick;

                if (launchElapsed <= PullbackDuration)
                {
                    float pullbackT = launchElapsed / PullbackDuration;
                    Projectile.rotation = LaunchDir.ToRotation();
                    Projectile.velocity = LaunchDir * MathHelper.Lerp(-4.8f, 0f, MathF.Sin(pullbackT * MathHelper.PiOver2));
                    ResetTrailToCurrent();

                    if (launchElapsed == PullbackDuration)
                        SoundEngine.PlaySound(SoundID.Item61, Projectile.Center);
                }
                else
                {
                    float accelTicks = launchElapsed - PullbackDuration;
                    float currentSpeed = MathHelper.Clamp(5f + accelTicks * accelTicks * 0.32f, 5f, 42f);

                    Projectile.velocity = LaunchDir * currentSpeed;
                    Projectile.rotation = LaunchDir.ToRotation();
                    TraveledDist += currentSpeed;

                    if (!Main.dedServ && Main.rand.NextBool(2))
                    {
                        Vector2 tailPos = Projectile.Center - LaunchDir * 18f;
                        Dust d = Dust.NewDustPerfect(tailPos, DustID.SolarFlare, -Projectile.velocity * 0.2f, 100, default, 1.5f);
                        d.noGravity = true;
                    }

                    if (TraveledDist >= TargetTravelDist)
                        Projectile.Kill();
                }
            }
        }
        public override bool? CanHitNPC(NPC target)
        {
            if (target.friendly)
                return true;

            return null;
        }
        public override void OnKill(int timeLeft)
        {
            if (!Launched)
                return;

            SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);

            if (Projectile.owner == Main.myPlayer)
            {
                Projectile.NewProjectile(
                    Projectile.GetSource_FromThis(),
                    Projectile.Center,
                    Vector2.Zero,
                    ModContent.ProjectileType<ApacheMountShovingExplosion>(),
                    Projectile.damage,
                    14f,
                    Projectile.owner,
                    ai0: 24f,
                    ai1: 220f
                );
            }
        }

        private Color StripColors(float progressOnStrip)
        {
            Color color = Color.Lerp(new Color(255, 130, 20), new Color(20, 5, 0, 255), MathHelper.Clamp(progressOnStrip * 1.4f, 0f, 1f));
            color.A = (byte)(color.A * 0.65f);
            return color * (1f - progressOnStrip) * Projectile.Opacity;
        }

        private float StripWidth(float progressOnStrip)
        {
            return 42f * (1f - progressOnStrip * 0.45f) * Projectile.scale;
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (Launched && Timer - LaunchTick > PullbackDuration)
            {
                trailShader ??= new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile")
                    .UseProjectionMatrix(true)
                    .UseImage0("Images/Extra_191")
                    .UseImage1("Images/Extra_194")
                    .UseImage2("Images/Extra_190")
                    .UseSaturation(-2.8f)
                    .UseOpacity(2f);

                Main.spriteBatch.End();

                trailShader.Apply(null);
                Vector2 trailOffset = Projectile.Size * 0.5f - Projectile.rotation.ToRotationVector2() * 14f - Main.screenPosition;
                trailStrip.PrepareStrip(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, trailOffset, Projectile.oldPos.Length, true);
                trailStrip.DrawTrail();
                Main.pixelShader.CurrentTechnique.Passes[0].Apply();

                Main.spriteBatch.Begin(
                    SpriteSortMode.Deferred,
                    BlendState.AlphaBlend,
                    Main.DefaultSamplerState,
                    DepthStencilState.None,
                    Main.Rasterizer,
                    null,
                    Main.GameViewMatrix.TransformationMatrix
                );
            }

            Texture2D rocketTex = TextureAssets.Projectile[Type].Value;
            Main.EntitySpriteDraw(
                rocketTex,
                Projectile.Center - Main.screenPosition,
                null,
                lightColor * Projectile.Opacity,
                Projectile.rotation + MathHelper.PiOver2,
                rocketTex.Size() / 2f,
                Projectile.scale,
                SpriteEffects.None,
                0
            );

            return false;
        }
    }

    public class ApacheMountShovingExplosion : PerlinExplosion
    {
        public override int Lifetime => 60;
        public override Vector2 ScaleRatio => new(1.5f, 1f);

        public float spawnGlow = 1f;
        public float glowRot;
        public Vector2 glowScale = new(1.8f, 1.8f);

        public bool AppliedShockwaveEffects
        {
            get => Projectile.localAI[0] == 1f;
            set => Projectile.localAI[0] = value ? 1f : 0f;
        }
        public override void SetStaticDefaults()
        {
            ProjectileID.Sets.Explosive[Type] = false;
        }
        public override void SetDefaults()
        {
            Projectile.width = 48;
            Projectile.height = 48;
            Projectile.aiStyle = -1;
            Projectile.friendly = true;
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Generic;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.Opacity = 1f;
        }

        public override void OnSpawn(IEntitySource source)
        {
            spawnGlow = 1f;
        }

        public override bool? CanDamage()
        {
            return spawnGlow <= 0f && Projectile.timeLeft > (int)(Lifetime * 0.35f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (spawnGlow > 0f)
                return false;

            float renderedWidth = MathF.Min(Projectile.width, 512f) * ScaleRatio.X;
            float renderedHeight = MathF.Min(Projectile.height, 512f) * ScaleRatio.Y;

            float radiusX = renderedWidth * 0.42f;
            float radiusY = renderedHeight * 0.42f;
            if (radiusX <= 1f || radiusY <= 1f)
                return false;

            float closestX = MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right);
            float closestY = MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom);

            float dx = (closestX - Projectile.Center.X) / radiusX;
            float dy = (closestY - Projectile.Center.Y) / radiusY;

            return (dx * dx + dy * dy) <= 1f;
        }

        public override Color GetCurrentExplosionColor(float pulseCompletionRatio)
        {
            return Color.Lerp(new Color(255, 165, 45), new Color(185, 35, 15), pulseCompletionRatio);
        }

        public override void AI()
        {
            if (MaxRadius <= 0f)
                MaxRadius = 220f;

            if (spawnGlow > 0f)
            {
                Projectile.timeLeft = Lifetime;
                spawnGlow = MathHelper.Max(0f, spawnGlow - 0.07f);
                glowRot += 0.14f;
                return;
            }

            base.AI();

            if (!AppliedShockwaveEffects)
            {
                AppliedShockwaveEffects = true;
                SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);

                if (!Main.dedServ)
                {
                    for (int i = 0; i < 20; i++)
                    {
                        Color randColor = Main.rand.NextFromList(Color.Orange, Color.OrangeRed, Color.SlateGray, Color.Gray);
                        ParticleSystem.SpawnParticle(
                            ParticleID.Streak,
                            Projectile.Center,
                            Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat(3f, 8f),
                            randColor,
                            1f,
                            Main.rand.NextFloat(1.1f, 1.7f)
                        );
                    }

                    for (int i = 0; i < 28; i++)
                    {
                        Color randColor = Main.rand.NextFromList(Color.Orange, Color.OrangeRed, Color.SlateGray, Color.Gray);
                        ParticleSystem.SpawnParticle(
                            ParticleID.Gas,
                            Projectile.Center,
                            Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat(1.5f, 5.5f),
                            randColor,
                            0.95f,
                            Main.rand.NextFloat(0.9f, 1.5f),
                            data0: 0.04f
                        );
                    }
                }
            }
        }
        public override bool? CanHitNPC(NPC target)
        {
            if (target.friendly)
                return true;

            return null;
        }
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (target.type == ModContent.NPCType<Alpine>())
            {
                modifiers.FlatBonusDamage += 9999;
                modifiers.FinalDamage *= 999f;
                modifiers.SetCrit();
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (target.knockBackResist > 0f && !target.boss)
            {
                Vector2 offset = target.Center - Projectile.Center;
                float dist = offset.Length();
                float falloff = MathHelper.Clamp(1f - (dist / 450f), 0f, 1f);
                float launchSpeed = MathHelper.Lerp(12f, 26f, MathF.Pow(falloff, 0.65f));

                Vector2 pushDir = offset.SafeNormalize(new Vector2(hit.HitDirection, -0.4f));
                if (MathF.Abs(pushDir.Y) < 0.25f)
                {
                    pushDir.Y = -0.35f;
                    pushDir.Normalize();
                }

                target.velocity = pushDir * launchSpeed;
                target.netUpdate = true;
            }
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
        }

        public override bool PreDraw(ref Color lightColor)
        {
            if (spawnGlow > 0f)
            {
                Texture2D effectTexture = TextureAssets.Extra[ExtrasID.SharpTears].Value;
                Vector2 drawPosition = Projectile.Center - Main.screenPosition;
                float scale = 2f * (float)Math.Cos(Math.PI / 2 * spawnGlow);
                float opacity = Projectile.Opacity * (float)Math.Sqrt(spawnGlow);
                Vector2 tearScale = new(0.2f, 1f);

                Main.EntitySpriteDraw(effectTexture, drawPosition, null, new Color(255, 255, 255, 0) * opacity,
                    glowRot, effectTexture.Size() / 2f, glowScale * scale * tearScale, SpriteEffects.None, 0);
                Main.EntitySpriteDraw(effectTexture, drawPosition, null, new Color(255, 184, 34, 0) * opacity,
                    glowRot + MathHelper.PiOver2, effectTexture.Size() / 2f, glowScale * scale * tearScale, SpriteEffects.None, 0);

                return false;
            }

            return base.PreDraw(ref lightColor);
        }
    }
}