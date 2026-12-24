using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Systems.Particles.Renderers;
using HendecamMod.Content.Buffs;
using HendecamMod.Content.DamageClasses;
using HendecamMod.DetoursIL;
using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;

namespace HendecamMod.Content.Projectiles;

public class MoonExplosion : PerlinExplosion
{
    public override int Lifetime => 60;
    public override Vector2 ScaleRatio => new(1.5f, 1.0f);

    public override void SetDefaults()
    {
        Projectile.width = 64;
        Projectile.height = 64;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<StupidDamage>();
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
        Projectile.timeLeft = Lifetime;
        Projectile.Opacity = 1f;
    }
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.Explosive[Type] = false;
    }
    public override void OnSpawn(IEntitySource source)
    {
        if (MaxRadius <= 0f)
            MaxRadius = 100f;

        if (Main.dedServ)
            return;

        Color accent = SkySunMoonDetour.GetMoonSolidAccent();

        for (int i = 0; i < 56; i++)
        {
            Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
            Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.2f, 0.75f));
            ParticleSystem.SpawnParticle(ParticleID.Streak, Projectile.Center + dir * Main.rand.NextFloat(25f, 110f), dir * Main.rand.NextFloat(12f, 34f), col, 1f, Main.rand.NextFloat(1f, 1.85f), data0: Main.rand.NextFloat(14f, 22f));
        }

        for (int i = 0; i < 40; i++)
        {
            Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
            Color col = Color.Lerp(accent, Color.SlateGray, Main.rand.NextFloat(0.25f, 0.75f));
            ParticleSystem.SpawnParticle(ParticleID.Gas, Projectile.Center + dir * Main.rand.NextFloat(35f, 165f), dir * Main.rand.NextFloat(2.5f, 11.5f), col, 0.95f, Main.rand.NextFloat(1.4f, 2.4f), data0: 0.035f);
        }

        for (int i = 0; i < 24; i++)
        {
            Vector2 dir = Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2();
            Color col = Color.Lerp(accent, Color.White, Main.rand.NextFloat(0.3f, 0.8f));
            ParticleSystem.SpawnParticle<AfterDustParticleRendererGlowy>(ParticleID.Glowy, Projectile.Center + dir * Main.rand.NextFloat(20f, 95f), dir * Main.rand.NextFloat(4f, 16f), col, 0.95f, Main.rand.NextFloat(0.55f, 1.05f), data0: 28f, data1: 2f, data2: 14f, data3: 0.92f);
        }
    }

    public override bool? CanDamage() => Projectile.timeLeft > (int)(Lifetime * 0.3f);

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float radiusX = MathF.Min(Projectile.width, 512f) * ScaleRatio.X * 0.44f;
        float radiusY = MathF.Min(Projectile.height, 512f) * ScaleRatio.Y * 0.44f;
        if (radiusX <= 1f || radiusY <= 1f)
            return false;

        float closestX = MathHelper.Clamp(Projectile.Center.X, targetHitbox.Left, targetHitbox.Right);
        float closestY = MathHelper.Clamp(Projectile.Center.Y, targetHitbox.Top, targetHitbox.Bottom);
        float dx = (closestX - Projectile.Center.X) / radiusX;
        float dy = (closestY - Projectile.Center.Y) / radiusY;
        return dx * dx + dy * dy <= 1f;
    }

    public override Color GetCurrentExplosionColor(float pulseCompletionRatio)
    {
        if (Main.bloodMoon)
            return Color.Lerp(new Color(255, 190, 0), new Color(175, 20, 40), pulseCompletionRatio);
        if (Main.pumpkinMoon)
            return Color.Lerp(new Color(255, 225, 0), new Color(210, 80, 15), pulseCompletionRatio);
        if (Main.snowMoon)
            return Color.Lerp(new Color(235, 250, 0), new Color(65, 165, 255), pulseCompletionRatio);
        return Color.Lerp(new Color(235, 248, 255), new Color(75, 140, 235), pulseCompletionRatio);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffType<MoonBurn>(), 1200);
    }

    public override void AI()
    {
        if (MaxRadius <= 0f)
            MaxRadius = 100f;

        base.AI();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float completion = Utils.GetLerpValue(Lifetime, 0f, Projectile.timeLeft, true);
        float fade = 1f - MathF.Sqrt(completion);
        Texture2D glowBall = HendecamTextures.GlowBallTexture.Value;
        Vector2 origin = glowBall.Size() * 0.5f;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        Color accent = SkySunMoonDetour.GetMoonAccentColor();
        Color white = new(245, 252, 255, 0);

        float sphereWidth = MathF.Min(Projectile.width, 512f) * ScaleRatio.X;
        float glowScale = (sphereWidth / glowBall.Width) * 1.55f;

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        Main.spriteBatch.Draw(glowBall, drawPos, null, accent * (0.8f * fade), 0f, origin, glowScale, SpriteEffects.None, 0f);
        Main.spriteBatch.Draw(glowBall, drawPos, null, white * (0.95f * fade * fade), 0f, origin, glowScale * 0.6f, SpriteEffects.None, 0f);

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        return base.PreDraw(ref lightColor);
    }
}