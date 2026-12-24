using HendecamMod.Common.Systems;
using HendecamMod.Common.Systems.Players;
using HendecamMod.Content.DamageClasses;
using Microsoft.Xna.Framework.Graphics;
using System.IO;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles.Items;

public class AbyssWasterProj : ModProjectile
{
    private int BurstSet
    {
        get => (int)Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    internal int splitBudget = 3;

    private readonly int[] ammoTypes = new int[4];
    private readonly Projectile[] shadows = new Projectile[4];

    private bool ready;
    private int ticks;
    private float baseSpeed;

    private readonly VertexStrip trailStrip = new();
    private readonly Vector2[] trailPos = new Vector2[20];
    private readonly float[] trailRot = new float[20];
    private int trailCount;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.CultistIsResistantTo[Type] = true;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.scale = 1.15f;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<OmniDamage>();
        Projectile.penetrate = 1;
        Projectile.timeLeft = 200;
        Projectile.extraUpdates = 1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
    }

    public void Setup(int set, int bulletProj, int arrowProj, int rocketProj, int dartProj)
    {
        BurstSet = set;
        ammoTypes[0] = bulletProj;
        ammoTypes[1] = arrowProj;
        ammoTypes[2] = rocketProj;
        ammoTypes[3] = dartProj;
        InitShadows();
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter writer)
    {
        for (int i = 0; i < 4; i++)
            writer.Write(ammoTypes[i]);
    }
    private bool appliedRemoteRecoil;
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        for (int i = 0; i < 4; i++)
            ammoTypes[i] = reader.ReadInt32();
        InitShadows();

        if (!Main.dedServ && !appliedRemoteRecoil && Projectile.owner != Main.myPlayer && Projectile.owner >= 0 && Projectile.owner < Main.maxPlayers)
        {
            appliedRemoteRecoil = true;
            Player owner = Main.player[Projectile.owner];
            if (owner.active)
            {
                HendecamPlayer modPlayer = owner.GetModPlayer<HendecamPlayer>();
                float recoil = 0.1f + 0.2f * BurstSet;
                modPlayer.recoilFront = MathF.Max(modPlayer.recoilFront, recoil);
                modPlayer.recoilBack = MathF.Max(modPlayer.recoilBack, recoil);
            }
        }
    }

    private void InitShadows()
    {
        ready = true;
        Projectile.scale = 1.15f + BurstSet * 0.1f;

        bool infPierce = false;
        int extraPierce = 0;
        int maxUpdates = 0;
        bool ignoreTiles = false;
        bool ignoreWater = false;
        int armorPen = 0;

        for (int i = 0; i < 4; i++)
        {
            int projType = ammoTypes[i];
            shadows[i] = null;

            if (projType <= ProjectileID.None || projType == Type)
                continue;

            Projectile s = AbyssWasterSystem.RentShadow(projType);
            if (s == null)
                continue;

            AbyssWasterSystem.SyncShadow(Projectile, s);
            s.rotation = Projectile.velocity.ToRotation();
            AbyssWasterSystem.RunShadow(Projectile, s, () => s.ModProjectile?.OnSpawn(Projectile.GetSource_FromThis()), this);

            bool explosive = AbyssWasterSystem.IsExplosive(s, i);
            if (s.penetrate == -1)
            {
                if (!explosive)
                    infPierce = true;
            }
            else if (s.penetrate > 1)
            {
                extraPierce += s.penetrate - 1;
            }

            if (s.extraUpdates > maxUpdates)
                maxUpdates = s.extraUpdates;
            if (!s.tileCollide)
                ignoreTiles = true;
            if (s.ignoreWater)
                ignoreWater = true;
            if (s.ArmorPenetration > armorPen)
                armorPen = s.ArmorPenetration;

            shadows[i] = s;
        }

        if (maxUpdates > 1)
            Projectile.velocity *= 1f + Math.Min(maxUpdates - 1, 4) * 0.14f;

        baseSpeed = MathF.Max(4f, Projectile.velocity.Length());
        Projectile.penetrate = infPierce ? -1 : 1 + extraPierce;
        Projectile.extraUpdates = Math.Clamp(maxUpdates, 0, 1);
        Projectile.tileCollide = !ignoreTiles;
        Projectile.ignoreWater = ignoreWater;
        Projectile.ArmorPenetration = Math.Max(Projectile.ArmorPenetration, armorPen);
        Projectile.timeLeft = 150 * (Projectile.extraUpdates + 1);
    }
    public override void AI()
    {

        if (!ready && (ammoTypes[0] > 0 || ammoTypes[1] > 0 || ammoTypes[2] > 0 || ammoTypes[3] > 0))
            InitShadows();

        if (!AbyssWasterSystem.InSafeWorld(Projectile.Center))
        {
            for (int i = 0; i < 4; i++)
            {
                AbyssWasterSystem.ReturnShadow(shadows[i]);
                shadows[i] = null;
            }
            Projectile.active = false;
            return;
        }

        ticks++;
        bool realTick = ticks % (Projectile.extraUpdates + 1) == 0;

        Vector2 prevVel = Projectile.velocity;
        Vector2 prevDir = prevVel.SafeNormalize(Vector2.UnitX);
        Vector2 steer = Vector2.Zero;
        float gravityY = 0f;
        int steerCount = 0;

        for (int i = 0; i < 4; i++)
        {
            Projectile s = shadows[i];
            if (s == null || !s.active)
                continue;

            AbyssWasterSystem.SyncShadow(Projectile, s);
            AbyssWasterSystem.RunShadow(Projectile, s, s.AI, this);

            if (!s.active)
            {
                AbyssWasterSystem.ReturnShadow(s);
                shadows[i] = null;
                continue;
            }

            if (realTick)
            {
                s.timeLeft--;
                int minTime = AbyssWasterSystem.IsExplosive(s, i) ? 3 : 0;
                if (s.timeLeft <= minTime)
                {
                    AbyssWasterSystem.KillShadow(Projectile, ref shadows[i], -1, this, i);
                    continue;
                }
            }

            if (s.velocity.LengthSquared() < 0.25f)
                continue;

            Vector2 dv = s.velocity - prevVel;
            if (MathF.Abs(dv.X) < 0.005f && dv.Y > 0f && dv.Y < 0.4f)
            {
                gravityY = MathF.Max(gravityY, dv.Y);
            }
            else
            {
                Vector2 newDir = s.velocity.SafeNormalize(prevDir);
                if (Vector2.Dot(prevDir, newDir) < 0.9999f)
                {
                    steer += dv;
                    steerCount++;
                }
            }
        }

        if (steerCount > 0)
            Projectile.velocity += steer / steerCount;
        else if (gravityY > 0f)
            Projectile.velocity.Y += gravityY * 0.25f;

        float speed = Projectile.velocity.Length();
        if (speed > 0.1f && baseSpeed > 0.1f)
        {
            float clamped = MathHelper.Clamp(speed, baseSpeed * 0.55f, baseSpeed * 1.75f);
            if (MathF.Abs(clamped - speed) > 0.01f)
                Projectile.velocity *= clamped / speed;
        }

        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ)
        {
            if (realTick)
                Lighting.AddLight(Projectile.Center, new Vector3(0.55f, 0.32f, 0.08f));

            PushTrail(GetTailPos(), Projectile.rotation);
        }
    }

    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        for (int i = 0; i < 4; i++)
        {
            Projectile s = shadows[i];
            if (s == null || !s.active)
                continue;

            AbyssWasterSystem.SyncShadow(Projectile, s);
            NPC.HitModifiers mods = modifiers;
            AbyssWasterSystem.RunShadow(Projectile, s, () => ProjectileLoader.ModifyHitNPC(s, target, ref mods), this);
            modifiers = mods;
        }
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        bool ricochet = false;

        for (int i = 0; i < 4; i++)
        {
            Projectile s = shadows[i];
            if (s == null || !s.active)
                continue;

            if (s.type == ProjectileID.CrystalDart)
                ricochet = true;

            AbyssWasterSystem.SyncShadow(Projectile, s);
            AbyssWasterSystem.RunShadow(Projectile, s, () =>
            {
                s.StatusNPC(target.whoAmI);
                ProjectileLoader.OnHitNPC(s, target, hit, damageDone);
            }, this);

            if (!s.active)
            {
                AbyssWasterSystem.ReturnShadow(s);
                shadows[i] = null;
                continue;
            }

            if (AbyssWasterSystem.IsExplosive(s, i) && s.penetrate == -1)
            {
                AbyssWasterSystem.KillShadow(Projectile, ref shadows[i], target.whoAmI, this, i);
            }
            else if (s.penetrate > 0)
            {
                s.penetrate--;
                if (s.penetrate <= 0)
                    AbyssWasterSystem.KillShadow(Projectile, ref shadows[i], target.whoAmI, this, i);
            }
        }

        if (ricochet && Projectile.penetrate != 1)
        {
            NPC next = AbyssWasterSystem.FindTarget(Projectile.Center, 560f, target.whoAmI);
            if (next != null)
            {
                Projectile.velocity = Projectile.Center.DirectionTo(next.Center) * Projectile.velocity.Length();
                Projectile.rotation = Projectile.velocity.ToRotation();
            }
        }
    }

    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        Vector2 impact = Projectile.Center + Projectile.velocity;
        float oldRot = oldVelocity.ToRotation();
        bool bounced = false;
        Vector2 bounceVel = oldVelocity;

        for (int i = 0; i < 4; i++)
        {
            Projectile s = shadows[i];
            if (s == null || !s.active)
                continue;

            if (AbyssWasterSystem.TryTileBounce(Projectile, s, oldVelocity, out Vector2 vel, this, i))
            {
                bounced = true;
                bounceVel = vel;
            }
            else if (!s.active)
            {
                AbyssWasterSystem.ReturnShadow(s);
                shadows[i] = null;
            }
        }

        if (bounced)
        {
            for (int i = 0; i < 4; i++)
            {
                Projectile s = shadows[i];
                if (s != null && s.active && AbyssWasterSystem.IsExplosive(s, i) && s.timeLeft <= 3)
                    AbyssWasterSystem.KillShadow(Projectile, ref shadows[i], -1, this, i);
            }

            Projectile.velocity = bounceVel;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Main.dedServ)
            {
                PushTrail(impact, oldRot);
                PushTrail(impact, Projectile.rotation);
            }
            return false;
        }

        return true;
    }

    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 4; i++)
            AbyssWasterSystem.KillShadow(Projectile, ref shadows[i], -1, this, i);
    }

    private Vector2 GetTailPos() =>
        Projectile.Center - Projectile.rotation.ToRotationVector2() * (10f * Projectile.scale);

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
        col *= fade * fade * 0.85f;
        col.A = 0;
        return col;
    }

    private float StripWidth(float p) => MathHelper.Lerp(7.5f, 1.5f, p);

    public override bool PreDraw(ref Color lightColor)
    {
        if (trailCount > 1)
        {
            trailPos[0] = GetTailPos();
            trailRot[0] = Projectile.rotation;

            Main.spriteBatch.End();
            MiscShaderData shader = GameShaders.Misc["LightDisc"];
            shader.UseSaturation(-2.2f);
            shader.UseOpacity(1.4f);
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