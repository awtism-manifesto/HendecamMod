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

public class HoloBouncyTelegraph : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    private ref float aiTimer => ref Projectile.ai[0];
    private float RayLength => Projectile.ai[1] == 0f ? 1600f : Projectile.ai[1];
    private float MaxTime => Projectile.ai[2] == 0f ? 26f : Projectile.ai[2];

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
        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Texture2D tearTex = TextureAssets.Extra[ExtrasID.SharpTears].Value;
        Rectangle unit = new(0, 0, 1, 1);

        float progress = Utils.GetLerpValue(0f, MaxTime, aiTimer, true);
        float alpha = MathF.Sin(progress * MathHelper.Pi);
        float pulse = 0.75f + 0.25f * MathF.Sin(progress * MathHelper.TwoPi * 3f);

        Vector2 startPos = Projectile.Center - Main.screenPosition;
        float thickness = MathHelper.Lerp(6.5f, 2f, progress) * Projectile.scale;

        Color outerColor = new Color(65, 255, 180, 0) * (0.45f * alpha * pulse);
        Color coreColor = new Color(230, 255, 245, 0) * (0.95f * alpha);

        Main.EntitySpriteDraw(pixel, startPos, unit, outerColor, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(RayLength, thickness * 2.4f), SpriteEffects.None, 0);
        Main.EntitySpriteDraw(pixel, startPos, unit, coreColor, Projectile.rotation, new Vector2(0f, 0.5f), new Vector2(RayLength, thickness * 0.7f), SpriteEffects.None, 0);

        Vector2 tipOrigin = tearTex.Size() * 0.5f;
        Main.EntitySpriteDraw(tearTex, startPos, null, coreColor, Projectile.rotation + MathHelper.PiOver4, tipOrigin, new Vector2(0.18f, 0.85f) * alpha, SpriteEffects.None, 0);
        Main.EntitySpriteDraw(tearTex, startPos, null, outerColor, Projectile.rotation - MathHelper.PiOver4, tipOrigin, new Vector2(0.22f, 0.95f) * alpha, SpriteEffects.None, 0);
        return false;
    }
}