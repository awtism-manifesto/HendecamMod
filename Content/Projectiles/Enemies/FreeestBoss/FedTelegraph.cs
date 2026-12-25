using HendecamMod.Common.Systems.Assets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class FedTelegraph : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private ref float aiTimer => ref Projectile.ai[0];
    private float RayLength => Projectile.ai[1] == 0f ? 2800f : Projectile.ai[1];
    private float MaxTime => Projectile.ai[2] == 0f ? 42f : Projectile.ai[2];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 5000;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.aiStyle = -1;
        Projectile.penetrate = -1;
        Projectile.hostile = true;
        Projectile.hide = true;
        Projectile.scale = 1f;
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        behindNPCs.Add(index);
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        Projectile.position -= Projectile.velocity;
        if (Projectile.velocity != Vector2.Zero)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (++aiTimer > MaxTime)
            Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        float progress = Utils.GetLerpValue(0f, MaxTime, aiTimer, true);
        float fade = Utils.GetLerpValue(0f, 0.14f, progress, true) * Utils.GetLerpValue(1f, 0.84f, progress, true);
        if (fade <= 0.01f)
            return false;

        float flash = 0.85f + 0.15f * MathF.Sin(progress * MathHelper.TwoPi * 5f);
        float beamWidth = MathHelper.Lerp(152f, 118f, MathHelper.SmoothStep(0f, 1f, progress)) * Projectile.scale;
        Vector2 startPos = Projectile.Center - Main.screenPosition;
        Texture2D noiseTex = TextureAssets.Extra[193].Value;

        if (GameShaders.Misc.TryGetValue("FedTelegraph", out MiscShaderData shader))
        {
            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Additive, SamplerState.LinearWrap, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

            shader.UseImage0(TextureAssets.Extra[193])
                  .UseColor(new Color(45, 255, 80))
                  .UseSecondaryColor(new Color(225, 255, 210))
                  .UseOpacity(fade * flash * 1.1f)
                  .UseSaturation(progress)
                  .Apply();

            Main.spriteBatch.Draw(
                noiseTex,
                startPos,
                null,
                Color.White,
                Projectile.rotation,
                new Vector2(0f, noiseTex.Height * 0.5f),
                new Vector2(RayLength / noiseTex.Width, beamWidth / noiseTex.Height),
                SpriteEffects.None,
                0f
            );

            Main.spriteBatch.End();
            Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
        }
        else
        {
            Texture2D pixel = TextureAssets.MagicPixel.Value;
            Rectangle unit = new(0, 0, 1, 1);
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            float spacing = 155f;
            float scroll = (Main.GlobalTimeWrappedHourly * 380f) % spacing;
            float armLen = beamWidth * 0.34f * 1.414f;

            Main.EntitySpriteDraw(pixel, startPos, unit, new Color(30, 190, 55, 0) * (0.16f * fade * flash), Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(RayLength, beamWidth), SpriteEffects.None, 0);

            Color arrowCol = new Color(85, 255, 105, 0) * (0.85f * fade * flash);
            for (float d = scroll; d < RayLength - 40f; d += spacing)
            {
                Vector2 tip = startPos + dir * d;
                Main.EntitySpriteDraw(pixel, tip, unit, arrowCol, Projectile.rotation + MathHelper.Pi - MathHelper.PiOver4, new Vector2(0f, 0.5f), new Vector2(armLen, 14f), SpriteEffects.None, 0);
                Main.EntitySpriteDraw(pixel, tip, unit, arrowCol, Projectile.rotation + MathHelper.Pi + MathHelper.PiOver4, new Vector2(0f, 0.5f), new Vector2(armLen, 14f), SpriteEffects.None, 0);
            }
        }

        Texture2D pixelTex = TextureAssets.MagicPixel.Value;
        Vector2 laneDir = Projectile.rotation.ToRotationVector2();
        Vector2 perp = new(-laneDir.Y, laneDir.X);

        Color railOuter = new Color(50, 255, 80, 0) * (0.55f * fade * flash);
        Color railCore = new Color(225, 255, 215, 0) * (0.92f * fade * flash);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 railStart = startPos + perp * (side * beamWidth * 0.48f);
            Main.EntitySpriteDraw(pixelTex, railStart, new Rectangle(0, 0, 1, 1), railOuter, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(RayLength, 8f), SpriteEffects.None, 0);
            Main.EntitySpriteDraw(pixelTex, railStart, new Rectangle(0, 0, 1, 1), railCore, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(RayLength, 2.5f), SpriteEffects.None, 0);
        }

        return false;
    }
}