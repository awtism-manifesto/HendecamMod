using HendecamMod.Common.Systems.Assets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class HoloSwordTelegraph : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private ref float aiTimer => ref Projectile.ai[0];
    private float TriangleLength => Projectile.ai[1] == 0f ? 260f : Projectile.ai[1];
    private float MaxTime => Projectile.ai[2] == 0f ? 24f : Projectile.ai[2];

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;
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
        behindProjectiles.Add(index);
    }

    public override bool? CanDamage() => false;

    public override void AI()
    {
        Projectile.position -= Projectile.velocity;
        Projectile.rotation = Projectile.velocity.ToRotation();

        if (++aiTimer > MaxTime)
            Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Rectangle triRect = new(0, 0, tearTex.Width, tearTex.Height / 2);
        Vector2 triOrigin = new(triRect.Width * 0.5f, triRect.Height);

        float progress = Utils.GetLerpValue(0f, MaxTime, aiTimer, true);
        float alpha = MathF.Sin(progress * MathHelper.Pi);
        float extend = MathHelper.SmoothStep(0.35f, 1f, Utils.GetLerpValue(0f, 0.35f, progress, true));
        float widthScale = MathHelper.Lerp(0.95f, 0.42f, progress) * Projectile.scale;
        float lengthScale = (TriangleLength * extend) / triRect.Height;

        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        float drawRot = Projectile.rotation + MathHelper.PiOver2;

        Color outerColor = new Color(65, 255, 105, 0) * (0.6f * alpha);
        Color midColor = new Color(145, 255, 165, 0) * (0.8f * alpha);
        Color coreColor = new Color(235, 255, 235, 0) * (0.95f * alpha);

        Main.EntitySpriteDraw(tearTex, drawPos, triRect, outerColor, drawRot, triOrigin, new Vector2(widthScale * 1.45f, lengthScale), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos, triRect, midColor, drawRot, triOrigin, new Vector2(widthScale * 0.9f, lengthScale * 0.96f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos, triRect, coreColor, drawRot, triOrigin, new Vector2(widthScale * 0.42f, lengthScale * 0.88f), SpriteEffects.None, 0);

        Vector2 starOrigin = tearTex.Size() * 0.5f;
        Main.EntitySpriteDraw(tearTex, drawPos, null, coreColor, Projectile.rotation + MathHelper.PiOver4, starOrigin, new Vector2(0.18f, 0.7f) * alpha, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, drawPos, null, outerColor, Projectile.rotation - MathHelper.PiOver4, starOrigin, new Vector2(0.18f, 0.7f) * alpha, SpriteEffects.None, 0);
        return false;
    }
}