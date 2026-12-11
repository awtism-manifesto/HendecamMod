using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.FreeestBoss;

public class FreeTelegraph : ModProjectile
{
    public Color color = new(55, 255, 70, 0);

    private float aiTimer
    {
        get => Projectile.ai[0];
        set => Projectile.ai[0] = value;
    }

    private float rayLength
    {
        get => Projectile.ai[1];
        set => Projectile.ai[1] = value;
    }

    private float maxTime
    {
        get => Projectile.ai[2] == 0f ? 60f : Projectile.ai[2];
        set => Projectile.ai[2] = value;
    }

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
        Projectile.alpha = 255;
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
        color = new Color(55, 255, 70, 0) * 0.75f;

        if (aiTimer < maxTime * 0.5f)
            aiTimer = maxTime * 0.5f;

        Projectile.position -= Projectile.velocity;
        Projectile.rotation = Projectile.velocity.ToRotation();

        Projectile.alpha = Math.Max(0, 255 - (int)(255 * Math.Sin(Math.PI / maxTime * aiTimer)));

        if (++aiTimer > maxTime)
            Projectile.Kill();
    }

    public override Color? GetAlpha(Color lightColor)
    {
        return new Color(55, 255, 70, 0) * Projectile.Opacity * (Main.mouseTextColor / 255f) * 0.9f;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D beamTex = TextureAssets.Projectile[Type].Value;
        Texture2D tipTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;

        int frameHeight = beamTex.Height / Main.projFrames[Type];
        Rectangle beamRect = new(0, frameHeight * Projectile.frame, beamTex.Width, frameHeight);
        Vector2 beamOrigin = beamRect.Size() * 0.5f;

        int length = rayLength == 0f ? 3000 : (int)rayLength;
        Vector2 offset = Projectile.rotation.ToRotationVector2() * (length * 0.5f);
        Vector2 position = Projectile.Center - Main.screenPosition + new Vector2(0f, Projectile.gfxOffY) + offset;

        const float resolutionCompensation = 128f / 24f;
        Rectangle destination = new((int)position.X, (int)position.Y, length, (int)(beamRect.Height * 0.25f / resolutionCompensation));

        Color drawColor = Projectile.GetAlpha(lightColor);
        Vector2 tipPos = Projectile.Center - Main.screenPosition;
        Vector2 tipOrigin = tipTex.Size() * 0.5f;
        Vector2 glowScale = new(1.25f, 0.15f);

        Main.EntitySpriteDraw(new DrawData(beamTex, destination, beamRect, drawColor, Projectile.rotation, beamOrigin, SpriteEffects.None, 0));

        Main.EntitySpriteDraw(tipTex, tipPos, null, drawColor * 2f, Projectile.rotation + MathHelper.PiOver4, tipOrigin, glowScale, SpriteEffects.None, 0f);
        Main.EntitySpriteDraw(tipTex, tipPos, null, drawColor * 2f, Projectile.rotation + MathHelper.PiOver4 + MathHelper.PiOver2, tipOrigin, glowScale, SpriteEffects.None, 0f);

        return false;
    }
}