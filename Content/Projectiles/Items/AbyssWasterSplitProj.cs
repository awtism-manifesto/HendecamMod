using HendecamMod.Common.Systems;
using HendecamMod.Content.DamageClasses;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles.Items;

public class AbyssWasterSplitProj : ModProjectile
{
    private int ammoType;
    private Projectile shadow;

    private float initAi0;
    private float initAi1;
    private float initAi2;
    private bool ready;
    private int ticks;
    private float baseSpeed;

    private readonly VertexStrip trailStrip = new();
    private readonly Vector2[] trailPos = new Vector2[14];
    private readonly float[] trailRot = new float[14];
    private int trailCount;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 12;
        Projectile.height = 12;
        Projectile.scale = 1.35f;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<OmniDamage>();
        Projectile.penetrate = 1;
        Projectile.timeLeft = 120;
        Projectile.extraUpdates = 0;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
    }

    public void Setup(int projType, float ai0, float ai1, float ai2)
    {
        ammoType = projType;
        initAi0 = ai0;
        initAi1 = ai1;
        initAi2 = ai2;
        InitShadow();
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(ammoType);
        writer.Write(initAi0);
        writer.Write(initAi1);
        writer.Write(initAi2);
    }

    public override void ReceiveExtraAI(BinaryReader reader)
    {
        ammoType = reader.ReadInt32();
        initAi0 = reader.ReadSingle();
        initAi1 = reader.ReadSingle();
        initAi2 = reader.ReadSingle();
        InitShadow();
    }

    private void InitShadow()
    {
        ready = true;
        baseSpeed = MathF.Max(3f, Projectile.velocity.Length());

        if (ammoType <= ProjectileID.None || ammoType == Type || ammoType == ProjectileType<AbyssWasterProj>())
            return;

        Projectile s = AbyssWasterSystem.RentShadow(ammoType);
        if (s == null)
            return;

        AbyssWasterSystem.SyncShadow(Projectile, s);
        s.rotation = Projectile.velocity.ToRotation();
        s.ai[0] = initAi0;
        s.ai[1] = initAi1;
        s.ai[2] = initAi2;

        AbyssWasterSystem.RunShadow(Projectile, s, () => s.ModProjectile?.OnSpawn(Projectile.GetSource_FromThis()));

        bool explosive = AbyssWasterSystem.IsExplosive(s);
        Projectile.penetrate = s.penetrate == -1 && !explosive ? -1 : Math.Max(1, s.penetrate);
        Projectile.extraUpdates = Math.Clamp(s.extraUpdates, 0, 1);
        Projectile.tileCollide = s.tileCollide;
        Projectile.ignoreWater = s.ignoreWater;
        Projectile.ArmorPenetration = Math.Max(Projectile.ArmorPenetration, s.ArmorPenetration);
        Projectile.timeLeft = Math.Clamp(s.timeLeft > 0 ? s.timeLeft : 110, 25, 130) * (Projectile.extraUpdates + 1);

        shadow = s;
    }

    public override void AI()
    {
        if (!ready && ammoType > 0)
            InitShadow();

        if (!AbyssWasterSystem.InSafeWorld(Projectile.Center))
        {
            AbyssWasterSystem.ReturnShadow(shadow);
            shadow = null;
            Projectile.active = false;
            return;
        }

        ticks++;
        bool realTick = ticks % (Projectile.extraUpdates + 1) == 0;

        if (shadow != null && shadow.active)
        {
            Vector2 prevVel = Projectile.velocity;
            Vector2 prevDir = prevVel.SafeNormalize(Vector2.UnitX);

            AbyssWasterSystem.SyncShadow(Projectile, shadow);
            AbyssWasterSystem.RunShadow(Projectile, shadow, shadow.AI);

            if (!shadow.active)
            {
                AbyssWasterSystem.ReturnShadow(shadow);
                shadow = null;
            }
            else
            {
                if (realTick)
                {
                    shadow.timeLeft--;
                    int minTime = AbyssWasterSystem.IsExplosive(shadow) ? 3 : 0;
                    if (shadow.timeLeft <= minTime)
                        AbyssWasterSystem.KillShadow(Projectile, ref shadow, -1, maxGore: 0);
                }

                if (shadow != null && shadow.active && shadow.velocity.LengthSquared() >= 0.25f)
                {
                    Vector2 dv = shadow.velocity - prevVel;
                    if (MathF.Abs(dv.X) < 0.005f && dv.Y > 0f && dv.Y < 0.4f)
                    {
                        Projectile.velocity.Y += dv.Y * 0.45f;
                    }
                    else
                    {
                        Vector2 newDir = shadow.velocity.SafeNormalize(prevDir);
                        if (Vector2.Dot(prevDir, newDir) < 0.9999f)
                            Projectile.velocity += dv;
                    }
                }
            }

            float speed = Projectile.velocity.Length();
            if (speed > 0.1f && baseSpeed > 0.1f)
            {
                float clamped = MathHelper.Clamp(speed, baseSpeed * 0.45f, baseSpeed * 1.65f);
                if (MathF.Abs(clamped - speed) > 0.01f)
                    Projectile.velocity *= clamped / speed;
            }
        }

        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ)
        {
            if (realTick)
                Lighting.AddLight(Projectile.Center, new Vector3(0.4f, 0.22f, 0.06f));

            PushTrail(GetTailPos(), Projectile.rotation);
        }
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (shadow == null || !shadow.active)
            return;

        AbyssWasterSystem.SyncShadow(Projectile, shadow);
        NPC.HitModifiers mods = modifiers;
        AbyssWasterSystem.RunShadow(Projectile, shadow, () => ProjectileLoader.ModifyHitNPC(shadow, target, ref mods));
        modifiers = mods;
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (shadow == null || !shadow.active)
            return;

        bool ricochet = shadow.type == ProjectileID.CrystalDart;

        AbyssWasterSystem.SyncShadow(Projectile, shadow);
        AbyssWasterSystem.RunShadow(Projectile, shadow, () =>
        {
            shadow.StatusNPC(target.whoAmI);
            ProjectileLoader.OnHitNPC(shadow, target, hit, damageDone);
        });

        if (!shadow.active)
        {
            AbyssWasterSystem.ReturnShadow(shadow);
            shadow = null;
        }
        else if (AbyssWasterSystem.IsExplosive(shadow) && shadow.penetrate == -1)
        {
            AbyssWasterSystem.KillShadow(Projectile, ref shadow, target.whoAmI, maxGore: 0);
        }
        else if (shadow.penetrate > 0)
        {
            shadow.penetrate--;
            if (shadow.penetrate <= 0)
                AbyssWasterSystem.KillShadow(Projectile, ref shadow, target.whoAmI, maxGore: 0);
        }

        if (ricochet && Projectile.penetrate != 1)
        {
            NPC next = AbyssWasterSystem.FindTarget(Projectile.Center, 500f, target.whoAmI);
            if (next != null)
            {
                Projectile.velocity = Projectile.Center.DirectionTo(next.Center) * Projectile.velocity.Length();
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if (shadow == null || !shadow.active)
            return true;

        Vector2 impact = Projectile.Center + Projectile.velocity;
        float oldRot = oldVelocity.ToRotation();

        if (AbyssWasterSystem.TryTileBounce(Projectile, shadow, oldVelocity, out Vector2 bounceVel, maxGore: 0))
        {
            Projectile.velocity = bounceVel;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Main.dedServ)
            {
                PushTrail(impact, oldRot);
                PushTrail(impact, Projectile.rotation);
            }
            return false;
        }

        if (!shadow.active)
        {
            AbyssWasterSystem.ReturnShadow(shadow);
            shadow = null;
        }

        return true;
    }

    public override void OnKill(int timeLeft)
    {
        AbyssWasterSystem.KillShadow(Projectile, ref shadow, -1, maxGore: 0);
    }

    private Vector2 GetTailPos() =>
        Projectile.Center - Projectile.rotation.ToRotationVector2() * (6f * Projectile.scale);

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

    private Color StripColor(float p)
    {
        float fade = 1f - p;
        Color col = Color.Lerp(new Color(255, 225, 165), new Color(255, 145, 35), Utils.GetLerpValue(0f, 0.55f, p, true));
        col *= fade * fade * 0.78f;
        col.A = 0;
        return col;
    }

    private float StripWidth(float p) => MathHelper.Lerp(4f, 0.8f, p);

    public override bool PreDraw(ref Color lightColor)
    {
        if (trailCount > 1)
        {
            trailPos[0] = GetTailPos();
            trailRot[0] = Projectile.rotation;

            Main.spriteBatch.End();
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.2f);
            shader.UseOpacity(1.3f);
            shader.Apply();

            trailStrip.PrepareStrip(trailPos, trailRot, StripColor, StripWidth, -Main.screenPosition, trailCount, true);
            trailStrip.DrawTrail();
            Main.pixelShader.CurrentTechnique.Passes[0].Apply();

            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }

        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(tex, Projectile.Center - Main.screenPosition, null, Color.White, Projectile.rotation, tex.Size() * 0.5f, Projectile.scale, SpriteEffects.None, 0);
        return false;
    }
}