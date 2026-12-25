using HendecamMod.Common.Systems;
using HendecamMod.Common.Systems.Assets;
using HendecamMod.Common.Systems.Particles;
using HendecamMod.Common.Utilities;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles;

public class OrbitalDeathRay : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private const int FireTime = 120;
    private const float SkyHeight = 2000f;
    private const float MaxDepth = 1000f;
    private const float MaxWidth = 560f;

    private ref float BeamAngle => ref Projectile.ai[0];
    private ref float Timer => ref Projectile.ai[1];

    private float groundDepth = MaxDepth;
    private bool hitGround;
    private float laserWidth;
    private float laserOpacity;

    private Vector2 BeamDir => BeamAngle.ToRotationVector2();
    private Vector2 BeamStart => Projectile.Center - BeamDir * SkyHeight;
    private Vector2 BeamEnd => Projectile.Center + BeamDir * groundDepth;
    private float BeamLength => SkyHeight + groundDepth;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 4000;
    }

    public override void SetDefaults()
    {
        Projectile.width = 32;
        Projectile.height = 32;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.timeLeft = FireTime;
        Projectile.ignoreWater = true;
        Projectile.tileCollide = false;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 6;
        Projectile.hide = true;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        behindProjectiles.Add(index);
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => laserWidth > 28f;

    public override void OnSpawn(IEntitySource source)
    {
        if (BeamAngle == 0f)
            BeamAngle = MathHelper.PiOver2;

        FindGround();

        SoundEngine.PlaySound(SoundID.Zombie104 with { Volume = 1.15f, Pitch = -0.25f }, BeamEnd);
        SoundEngine.PlaySound(SoundID.Item122 with { Volume = 1.1f, Pitch = -0.18f }, BeamEnd);

        if (Main.dedServ)
            return;

        LemonUtils.QuickScreenShake(BeamEnd, 22f, 10f, 30, 3000f);

        Vector2 perp = new(-BeamDir.Y, BeamDir.X);
        float halfSpan = MaxWidth * 0.36f;

        for (int i = 0; i < 24; i++)
        {
            float speed = Main.rand.NextFloat(14f, 22f);
            float maxDist = Math.Max(0f, BeamLength - speed * 26f);
            float minDist = Math.Max(0f, BeamLength - 1100f);
            float dist = minDist < maxDist ? Main.rand.NextFloat(minDist, maxDist) : maxDist;

            Vector2 pos = BeamStart + BeamDir * dist + perp * Main.rand.NextFloat(-halfSpan, halfSpan);
            Color color = Main.rand.NextFromList(Color.Cyan, Color.DeepSkyBlue, Color.HotPink, Color.White);
            ParticleSystem.SpawnParticle(ParticleID.Streak, pos, BeamDir * speed, color, 1f, Main.rand.NextFloat(0.95f, 1.55f));
        }
    }

    public override void AI()
    {
        if (BeamAngle == 0f)
            BeamAngle = MathHelper.PiOver2;

        if (Timer == 0f)
            FindGround();

        float progress = Timer / FireTime;

        if (progress < 0.08f)
        {
            float t = progress / 0.08f;
            laserWidth = MathHelper.Lerp(0f, MaxWidth, t) + MathF.Sin(t * MathHelper.Pi) * 75f;
        }
        else if (progress > 0.86f)
        {
            float t = (progress - 0.86f) / 0.14f;
            laserWidth = MathHelper.Lerp(MaxWidth, 0f, t * t);
        }
        else
        {
            laserWidth = MaxWidth + MathF.Sin(Timer * 0.25f) * 16f;
        }

        laserOpacity = progress > 0.86f ? MathHelper.Clamp(1f - (progress - 0.86f) / 0.14f, 0f, 1f) : 1f;

        if (!Main.dedServ)
        {
            if (Timer % 8 == 0)
                LemonUtils.QuickScreenShake(BeamEnd, 6f, 9f, 8, 2800f);

            if (laserWidth >= 60f)
            {
                Vector2 perp = new(-BeamDir.Y, BeamDir.X);
                float halfSpan = laserWidth * 0.36f;

                for (int i = 0; i < 6; i++)
                {
                    float speed = Main.rand.NextFloat(14f, 22f);
                    float maxDist = Math.Max(0f, BeamLength - speed * 26f);
                    float minDist = Math.Max(0f, BeamLength - 1100f);
                    float dist = minDist < maxDist ? Main.rand.NextFloat(minDist, maxDist) : maxDist;

                    Vector2 pos = BeamStart + BeamDir * dist + perp * Main.rand.NextFloat(-halfSpan, halfSpan);
                    ParticleSystem.SpawnParticle(ParticleID.Streak, pos, BeamDir * speed, Color.White, 0.95f, Main.rand.NextFloat(0.8f, 1.35f));
                }
            }
        }

        if (laserOpacity > 0.05f)
        {
            float light = 1.9f * (laserWidth / MaxWidth);
            DelegateMethods.v3_1 = new Vector3(0.6f, 0.88f, 1.0f) * light;
            Utils.PlotTileLine(BeamStart, BeamEnd, Math.Max(laserWidth * 0.65f, 32f), DelegateMethods.CastLight);
        }

        Timer++;
    }

    private void FindGround()
    {
        Vector2 dir = BeamDir;

        if (Collision.SolidCollision(Projectile.Center - new Vector2(6f), 12, 12))
        {
            for (float d = 0f; d >= -240f; d -= 4f)
            {
                if (!Collision.SolidCollision(Projectile.Center + dir * d - new Vector2(6f), 12, 12))
                {
                    groundDepth = d + 4f;
                    hitGround = true;
                    return;
                }
            }
        }

        for (float d = 0f; d <= MaxDepth; d += 4f)
        {
            if (Collision.SolidCollision(Projectile.Center + dir * d - new Vector2(6f), 12, 12))
            {
                groundDepth = d;
                hitGround = true;
                return;
            }
        }

        groundDepth = MaxDepth;
        hitGround = false;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        float point = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), BeamStart, BeamEnd, laserWidth * 0.78f, ref point);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.Electrified, 360);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (laserWidth <= 0.5f || laserOpacity <= 0.01f)
            return false;

        if (!GameShaders.Misc.TryGetValue("OrbitalDeathRay", out MiscShaderData beamShader))
            return false;

        SpriteBatch sb = Main.spriteBatch;
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Vector2 startPos = BeamStart - Main.screenPosition;
        Vector2 endPos = BeamEnd - Main.screenPosition;
        Vector2 beamOrigin = new(0f, pixel.Height * 0.5f);
        Vector2 orbOrigin = pixel.Size() * 0.5f;
        Vector2 tearOrigin = tear.Size() * 0.5f;
        float floorFlag = hitGround ? 1f : 0f;
        float len = BeamLength;
        float w = laserWidth;

        sb.End();
        sb.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        Main.graphics.GraphicsDevice.SamplerStates[1] = SamplerState.LinearWrap;

        beamShader.UseColor(new Color(215, 25, 115))
                  .UseSecondaryColor(new Color(255, 85, 175))
                  .UseOpacity(laserOpacity * 0.55f)
                  .UseShaderSpecificData(new Vector4(len, 0.85f, 0.08f, floorFlag))
                  .Apply();
        sb.Draw(pixel, startPos, null, Color.White, BeamAngle, beamOrigin, new Vector2(len / pixel.Width, w * 1.32f / pixel.Height), SpriteEffects.None, 0f);

        beamShader.UseColor(new Color(55, 155, 255))
                  .UseSecondaryColor(new Color(110, 230, 255))
                  .UseOpacity(laserOpacity * 0.72f)
                  .UseShaderSpecificData(new Vector4(len, 1.1f, 0.06f, floorFlag))
                  .Apply();
        sb.Draw(pixel, startPos, null, Color.White, BeamAngle, beamOrigin, new Vector2(len / pixel.Width, w * 0.98f / pixel.Height), SpriteEffects.None, 0f);

        beamShader.UseColor(new Color(150, 240, 255))
                  .UseSecondaryColor(new Color(235, 252, 255))
                  .UseOpacity(laserOpacity * 0.85f)
                  .UseShaderSpecificData(new Vector4(len, 1.3f, 0.04f, floorFlag))
                  .Apply();
        sb.Draw(pixel, startPos, null, Color.White, BeamAngle, beamOrigin, new Vector2(len / pixel.Width, w * 0.66f / pixel.Height), SpriteEffects.None, 0f);

        beamShader.UseColor(new Color(242, 252, 255))
                  .UseSecondaryColor(Color.White)
                  .UseOpacity(laserOpacity * 0.95f)
                  .UseShaderSpecificData(new Vector4(len, 1.5f, 0.02f, floorFlag))
                  .Apply();
        sb.Draw(pixel, startPos, null, Color.White, BeamAngle, beamOrigin, new Vector2(len / pixel.Width, w * 0.38f / pixel.Height), SpriteEffects.None, 0f);

        float pulse = 1f + MathF.Sin(Main.GlobalTimeWrappedHourly * 10f) * 0.04f;
        float tip = w * pulse * 1.5f;

        if (GameShaders.Misc.TryGetValue("OrbitalDeathRayFlare", out MiscShaderData flareShader))
        {
            flareShader.UseColor(new Color(225, 25, 115))
                       .UseSecondaryColor(new Color(255, 105, 185))
                       .UseOpacity(laserOpacity * 0.65f)
                       .UseShaderSpecificData(new Vector4(1f, floorFlag, floorFlag, 0f))
                       .Apply();
            sb.Draw(pixel, endPos, null, Color.White, 0f, orbOrigin, new Vector2(tip * 1.65f / pixel.Width, tip * 0.72f / pixel.Height), SpriteEffects.None, 0f);

            flareShader.UseColor(new Color(60, 195, 255))
                       .UseSecondaryColor(new Color(195, 248, 255))
                       .UseOpacity(laserOpacity * 0.78f)
                       .UseShaderSpecificData(new Vector4(0.75f, floorFlag, floorFlag * 0.5f, 0f))
                       .Apply();
            sb.Draw(pixel, endPos, null, Color.White, 0f, orbOrigin, new Vector2(tip * 1.32f / pixel.Width, tip * 0.58f / pixel.Height), SpriteEffects.None, 0f);

            flareShader.UseColor(new Color(185, 248, 255))
                       .UseSecondaryColor(Color.White)
                       .UseOpacity(laserOpacity * 0.88f)
                       .UseShaderSpecificData(new Vector4(0.4f, floorFlag, 0f, 0f))
                       .Apply();
            sb.Draw(pixel, endPos, null, Color.White, 0f, orbOrigin, new Vector2(tip * 1.02f / pixel.Width, tip * 0.44f / pixel.Height), SpriteEffects.None, 0f);

            flareShader.UseColor(new Color(245, 253, 255))
                       .UseSecondaryColor(Color.White)
                       .UseOpacity(laserOpacity * 0.95f)
                       .UseShaderSpecificData(new Vector4(0.2f, floorFlag, 0f, 0f))
                       .Apply();
            sb.Draw(pixel, endPos, null, Color.White, 0f, orbOrigin, new Vector2(tip * 0.74f / pixel.Width, tip * 0.3f / pixel.Height), SpriteEffects.None, 0f);
        }

        Main.pixelShader.CurrentTechnique.Passes[0].Apply();

        if (hitGround)
        {
            Vector2 surface = endPos - new Vector2(0f, 4f);
            sb.Draw(tear, surface, null, new Color(255, 45, 130) * (laserOpacity * 0.72f), MathHelper.PiOver2, tearOrigin, new Vector2(tip * 0.14f / tear.Width, tip * 1.85f / tear.Height), SpriteEffects.None, 0f);
            sb.Draw(tear, surface, null, new Color(100, 230, 255) * (laserOpacity * 0.88f), MathHelper.PiOver2, tearOrigin, new Vector2(tip * 0.08f / tear.Width, tip * 1.45f / tear.Height), SpriteEffects.None, 0f);
            sb.Draw(tear, surface, null, Color.White * laserOpacity, MathHelper.PiOver2, tearOrigin, new Vector2(tip * 0.04f / tear.Width, tip * 1.05f / tear.Height), SpriteEffects.None, 0f);

            sb.Draw(tear, surface + new Vector2(-tip * 0.38f, -tip * 0.06f), null, new Color(130, 235, 255) * (laserOpacity * 0.68f), MathHelper.PiOver2 + 0.24f, tearOrigin, new Vector2(tip * 0.06f / tear.Width, tip * 0.78f / tear.Height), SpriteEffects.None, 0f);
            sb.Draw(tear, surface + new Vector2(tip * 0.38f, -tip * 0.06f), null, new Color(130, 235, 255) * (laserOpacity * 0.68f), MathHelper.PiOver2 - 0.24f, tearOrigin, new Vector2(tip * 0.06f / tear.Width, tip * 0.78f / tear.Height), SpriteEffects.None, 0f);
        }

        sb.End();
        LemonUtils.BeginSpriteBatchProjectile();

        return false;
    }
}