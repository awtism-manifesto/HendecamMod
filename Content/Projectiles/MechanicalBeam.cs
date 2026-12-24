using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles;

public class MechanicalBeam : ModProjectile
{
    private static MiscShaderData shader;
    public VertexStrip TrailStrip = new();
    public override string Texture => HendecamTextures.BlankTexturePath;
    public bool isCharged => Projectile.ai[0] != 0f;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Projectile.type] = 20;
        ProjectileID.Sets.TrailingMode[Projectile.type] = 2;
    }
    public override void OnSpawn(IEntitySource source)
    {
    }
    public override void SetDefaults()
    {
        Projectile.width = 20;
        Projectile.height = 20;
        Projectile.aiStyle = 0;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.ignoreWater = true;
        Projectile.light = 1f;
        Projectile.tileCollide = true;
        Projectile.timeLeft = 300;
        Projectile.penetrate = 2;
        Projectile.extraUpdates = 5;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = -1;
    }

    public override void AI()
    {
        if (Projectile.velocity.LengthSquared() > 0.01f)
            Projectile.rotation = Projectile.velocity.ToRotation();
    }
    public override void OnKill(int timeLeft)
    {
        for (int i = 0; i < 4; i++)
        {
            Vector2 vel = -Projectile.oldVelocity.RotatedByRandom(MathHelper.ToRadians(30)) * Main.rand.NextFloat(1f, 2.5f);
            ParticleSystem.SpawnParticle(
                ParticleID.Streak,
                Projectile.Center + new Vector2(20,0).RotatedBy(vel.ToRotation()),
                vel,
                Color.Lerp(Color.DarkBlue, Color.White, 1f),
                1f,
                Main.rand.NextFloat(1f, 1.2f) + (isCharged ? 0.3f : 0f),
                data0: Main.rand.NextFloat(8f, 12f) + (isCharged ? 4f : 0f)
            );
        }
    }
    public override Color? GetAlpha(Color lightColor) => Color.White;

    private Color StripColors(float progressOnStrip)
    {
        Color start = isCharged ? Color.DarkBlue : Color.DarkBlue;
        Color end = isCharged ? Color.Black : Color.SkyBlue;
        Color result = Color.Lerp(start, end, Utils.GetLerpValue(0f, 0.7f, progressOnStrip, true)) * (1f - Utils.GetLerpValue(0f, 0.98f, progressOnStrip, false));
        result.A /= 2;
        return result * Projectile.Opacity;
    }

    private float StripWidth(float progressOnStrip)
    {
        return isCharged ? 80f : 40f;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        shader ??= new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile")
            .UseProjectionMatrix(true)
            .UseImage0("Images/Extra_" + 192)
            .UseImage1("Images/Extra_" + 194)
            .UseImage2("Images/Extra_" + 190)
            .UseSaturation(-4f)
            .UseOpacity(2f);

        Texture2D effectTexture = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Vector2 drawPosition = Projectile.Center - Main.screenPosition;
        float scaleX = isCharged ? 1.25f : 0.75f;
        float scaleY = 1.75f;

        shader.Apply(null);
        TrailStrip.PrepareStrip(Projectile.oldPos, Projectile.oldRot, StripColors, StripWidth, Projectile.Size * 0.5f - Main.screenPosition, Projectile.oldPos.Length, true);
        TrailStrip.DrawTrail();
        Main.pixelShader.CurrentTechnique.Passes[0].Apply();

        Main.EntitySpriteDraw(effectTexture, drawPosition, null, new Color(255, 255, 255, 10), Projectile.rotation + MathHelper.PiOver2, effectTexture.Size() * 0.5f, new Vector2(scaleX, scaleY), SpriteEffects.None, 0);
        return false;
    }
}