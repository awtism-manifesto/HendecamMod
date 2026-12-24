using HendecamMod.Content.DamageClasses;
using HendecamMod.DetoursIL;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;

namespace HendecamMod.Content.Projectiles;

public class TheSunBeam : ModProjectile
{
    public override string Texture => "HendecamMod/Assets/Textures/Misc/GlowBall";

    private float timer;
    private float grow;
    private float fade = 1f;
    private float length;
    private float halfWidth;

    private readonly VertexStrip strip = new();
    private readonly Vector2[] points = new Vector2[16];
    private readonly float[] rots = new float[16];

    private bool Major => Projectile.ai[1] > 0.5f;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 3000;
    }

    public override void SetDefaults()
    {
        Projectile.width = 16;
        Projectile.height = 16;
        Projectile.timeLeft = 90;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = GetInstance<StupidDamage>();
        Projectile.penetrate = -1;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 10;
        Projectile.hide = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        Projectile.rotation = Projectile.ai[0];
    }

    public override void DrawBehind(int index, List<int> behindNPCsAndTiles, List<int> behindNPCs, List<int> behindProjectiles, List<int> overPlayers, List<int> overWiresUI)
    {
        behindProjectiles.Add(index);
    }

    public override void AI()
    {
        timer++;
        Projectile.rotation += 0.01f * Projectile.ai[2];

        grow = MathHelper.SmoothStep(0f, 1f, Utils.GetLerpValue(0f, 14f, timer, true));
        fade = 1f - Utils.GetLerpValue(50f, 90f, timer, true);
        length = MathHelper.Lerp(220f, Major ? 2000f : 1200f, grow);
        halfWidth = (Major ? 200f : 100f) * grow * MathHelper.Lerp(0.35f, 1f, fade);

        if (Main.dedServ || grow <= 0.05f || fade <= 0.05f)
            return;

        Vector2 dir = Projectile.rotation.ToRotationVector2();
        Vector3 lightCol = Vector3.Lerp(SkySunMoonDetour.GetSunSolidAccent().ToVector3(), Vector3.One, Major ? 0.6f : 0.35f);
        float power = (Major ? 2f : 1.25f) * grow * fade;
        Rectangle view = new((int)Main.screenPosition.X - 160, (int)Main.screenPosition.Y - 160, Main.screenWidth + 320, Main.screenHeight + 320);
    }

    public override bool? CanDamage() => fade > 0.2f;

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        Vector2 end = Projectile.Center + Projectile.rotation.ToRotationVector2() * length;
        float point = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center, end, halfWidth * 0.9f, ref point);
    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        target.AddBuff(BuffID.OnFire, 1250);
        target.AddBuff(BuffID.OnFire3, 1250);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (grow <= 0.01f || fade <= 0.01f)
            return false;

        Vector2 dir = Projectile.rotation.ToRotationVector2();
        for (int i = 0; i < points.Length; i++)
        {
            points[i] = Projectile.Center + dir * (length * (i / (float)(points.Length - 1)));
            rots[i] = Projectile.rotation;
        }

        Main.spriteBatch.End();
        Main.graphics.GraphicsDevice.BlendState = BlendState.AlphaBlend;
        Main.graphics.GraphicsDevice.SamplerStates[0] = SamplerState.LinearClamp;

        MiscShaderData shader = GameShaders.Misc["LightDisc"];
        shader.UseSaturation(-1.6f);
        shader.UseOpacity(1.25f);
        shader.Apply();

        Color accent = SkySunMoonDetour.GetSunAccentColor();
        Color innerCol = Major ? new Color(255, 248, 220, 0) : accent;
        float alpha = grow * fade;

        strip.PrepareStripWithProceduralPadding(
            points,
            rots,
            p =>
            {
                float tipFade = 1f - Utils.GetLerpValue(0.35f, 1f, p, true);
                return accent * ((Major ? 0.52f : 0.34f) * alpha * tipFade * tipFade);
            },
            p => MathHelper.Lerp(8f, halfWidth * 1.45f, p),
            -Main.screenPosition,
            true
        );
        strip.DrawTrail();

        strip.PrepareStripWithProceduralPadding(
            points,
            rots,
            p =>
            {
                float tipFade = 1f - Utils.GetLerpValue(0.35f, 1f, p, true);
                return innerCol * ((Major ? 0.72f : 0.42f) * alpha * tipFade * tipFade);
            },
            p => MathHelper.Lerp(3f, halfWidth * 0.65f, p),
            -Main.screenPosition,
            true
        );
        strip.DrawTrail();

        Main.pixelShader.CurrentTechnique.Passes[0].Apply();
        Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);

        return false;
    }
}