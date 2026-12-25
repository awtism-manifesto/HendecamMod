using HendecamMod.Common.Systems.Assets;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria.Audio;
using Terraria.GameContent;

namespace HendecamMod.Content.Projectiles;

public class OrbitalRayWarn : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private const float SkyHeight = 2000f;
    private const float MaxDepth = 1000f;
    private const float WarnWidth = 54f;

    private ref float ChargeTime => ref Projectile.ai[0];
    private ref float BeamAngle => ref Projectile.ai[1];
    private ref float Timer => ref Projectile.localAI[0];

    private float groundDepth = MaxDepth;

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
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.width = 32;
        Projectile.height = 32;
        Projectile.penetrate = -1;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.timeLeft = 600;
        Projectile.hide = true;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        behindProjectiles.Add(index);
    }

    public override bool ShouldUpdatePosition() => false;

    public override bool? CanDamage() => false;

    public override void AI()
    {
        if (ChargeTime <= 0f)
            ChargeTime = 45f;

        if (BeamAngle == 0f)
            BeamAngle = MathHelper.PiOver2;

        if (Timer == 0f)
        {
            FindGround();
            SoundEngine.PlaySound(SoundID.Item15 with { Pitch = 0.2f, Volume = 0.9f }, BeamEnd);
        }

        Timer++;

        float progress = MathHelper.Clamp(Timer / ChargeTime, 0f, 1f);
        Lighting.AddLight(BeamEnd, 0.75f * progress, 1.05f * progress, 1.5f * progress);

        if (Timer >= ChargeTime)
        {
            if (Projectile.owner == Main.myPlayer)
            {
                Projectile ray = Projectile.NewProjectileDirect(
                    Projectile.GetSource_FromThis(),
                    Projectile.Center,
                    Vector2.Zero,
                    ProjectileType<OrbitalDeathRay>(),
                    Projectile.damage,
                    Projectile.knockBack,
                    Projectile.owner,
                    BeamAngle
                );
                ray.netUpdate = true;
            }

            Projectile.Kill();
        }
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
                    return;
                }
            }
        }

        for (float d = 0f; d <= MaxDepth; d += 4f)
        {
            if (Collision.SolidCollision(Projectile.Center + dir * d - new Vector2(6f), 12, 12))
            {
                groundDepth = d;
                return;
            }
        }

        groundDepth = MaxDepth;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        SpriteBatch sb = Main.spriteBatch;
        Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Vector2 origin = tear.Size() * 0.5f;

        float progress = MathHelper.Clamp(Timer / ChargeTime, 0f, 1f);
        float alpha = MathHelper.Clamp(progress * 3.2f, 0f, 1f);
        if (progress > 0.72f)
            alpha *= 0.72f + 0.28f * MathF.Sin(Timer * 0.8f);

        float width = MathHelper.Lerp(WarnWidth * 1.45f, WarnWidth * 0.55f, progress);
        float rot = BeamAngle - MathHelper.PiOver2;
        Vector2 mid = (BeamStart + BeamEnd) * 0.5f - Main.screenPosition;
        Vector2 end = BeamEnd - Main.screenPosition;

        float growth = MathF.Pow(progress, 1.25f);
        float pulse = 1f + MathF.Sin(Timer * 0.45f) * 0.08f * progress;
        float floorSpan = MathHelper.Lerp(140f, 760f, growth) * pulse;
        float floorThick = MathHelper.Lerp(18f, 68f, growth) * pulse;
        float spikeH = MathHelper.Lerp(90f, 340f, growth) * pulse;
        float spikeW = MathHelper.Lerp(14f, 52f, growth) * pulse;

        sb.End();
        sb.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        DrawTear(sb, tear, origin, mid, rot, width * 1.35f, BeamLength * 1.04f, new Color(255, 35, 115) * (0.52f * alpha));
        DrawTear(sb, tear, origin, mid, rot, width * 0.68f, BeamLength * 1.02f, new Color(90, 220, 255) * (0.85f * alpha));
        DrawTear(sb, tear, origin, mid, rot, width * 0.28f, BeamLength, Color.White * alpha);

        DrawTear(sb, tear, origin, end, MathHelper.PiOver2, floorThick * 1.35f, floorSpan * 1.2f, new Color(255, 35, 115) * (0.7f * alpha));
        DrawTear(sb, tear, origin, end, MathHelper.PiOver2, floorThick * 0.72f, floorSpan * 0.92f, new Color(90, 225, 255) * (0.9f * alpha));
        DrawTear(sb, tear, origin, end, MathHelper.PiOver2, floorThick * 0.32f, floorSpan * 0.65f, Color.White * alpha);

        DrawTear(sb, tear, origin, end - new Vector2(0f, spikeH * 0.22f), rot, spikeW * 1.25f, spikeH * 1.15f, new Color(90, 225, 255) * (0.75f * alpha));
        DrawTear(sb, tear, origin, end - new Vector2(0f, spikeH * 0.16f), rot, spikeW * 0.55f, spikeH * 0.8f, Color.White * alpha);

        sb.End();
        sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        return false;
    }

    private static void DrawTear(SpriteBatch sb, Texture2D tex, Vector2 origin, Vector2 pos, float rot, float width, float length, Color color)
    {
        sb.Draw(tex, pos, null, color, rot, origin, new Vector2(width / tex.Width, length / tex.Height), SpriteEffects.None, 0f);
    }
}