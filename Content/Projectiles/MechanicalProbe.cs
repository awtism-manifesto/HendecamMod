using HendecamMod.Common.Utilities;
using HendecamMod.Content.Buffs;
using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;
using Terraria.GameContent;

namespace HendecamMod.Content.Projectiles;

public class MechanicalProbe : ModProjectile
{
    public ref float Slot => ref Projectile.ai[0];
    public ref float MaxTime => ref Projectile.ai[1];
    public ref float Recoil => ref Projectile.localAI[0];

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.friendly = true;
        Projectile.hostile = false;
        Projectile.DamageType = DamageClass.Magic;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 900;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
    }

    public override void OnSpawn(IEntitySource source)
    {
        Projectile.timeLeft = MaxTime > 0f ? (int)MaxTime : 900;
    }
    public override bool? CanDamage() => false;

    public override void AI()
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead)
        {
            Projectile.Kill();
            return;
        }

        if (Projectile.timeLeft <= 24)
        {
            float ret = Utils.GetLerpValue(24f, 0f, Projectile.timeLeft, true);
            Vector2 toOwner = owner.Center - Projectile.Center;
            if (toOwner.LengthSquared() < 14f * 14f)
            {
                Projectile.Kill();
                return;
            }

            Projectile.rotation = toOwner.ToRotation();
            Projectile.Center = Vector2.Lerp(Projectile.Center, owner.Center, 0.16f + ret * 0.4f);
            Projectile.scale = MathHelper.Lerp(1f, 0.3f, ret * ret);
            Projectile.Opacity = Utils.GetLerpValue(0f, 8f, Projectile.timeLeft, true);
            Lighting.AddLight(Projectile.Center, new Vector3(0.85f, 0.15f, 0.25f) * Projectile.Opacity);
            return;
        }

        float deploy = Utils.GetLerpValue(900f, 882f, Projectile.timeLeft, true);
        float easedDeploy = 1f - MathF.Pow(1f - deploy, 3f);

        float angle = MathHelper.Lerp(-MathHelper.Pi * 0.85f, -MathHelper.Pi * 0.15f, Slot / 4f);
        float bob = MathF.Sin(Main.GameUpdateCount * 0.06f + Slot * 1.2f) * 4f;
        Vector2 hoverOffset = new(MathF.Cos(angle) * 76f, MathF.Sin(angle) * 66f - 6f + bob);

        Vector2 mouse = owner.GetHCPlayer().MousePosition;
        Vector2 aimDir = (mouse - Projectile.Center).SafeNormalize(Vector2.UnitX);
        Projectile.rotation = aimDir.ToRotation();

        Vector2 targetPos = owner.Center + hoverOffset * easedDeploy - aimDir * (Recoil * 14f);
        Projectile.Center = Vector2.Lerp(Projectile.Center, targetPos, 0.25f);
        Recoil *= 0.8f;

        Projectile.scale = MathHelper.Lerp(0.35f, 1f, easedDeploy);
        Projectile.Opacity = deploy;

        Lighting.AddLight(Projectile.Center, new Vector3(0.85f, 0.15f, 0.25f) * Projectile.Opacity);
    }

    public override void OnKill(int timeLeft)
    {
        Player owner = Main.player[Projectile.owner];
        if (!owner.active || owner.dead || Projectile.owner != Main.myPlayer)
            return;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.whoAmI != Projectile.whoAmI && proj.owner == Projectile.owner && proj.type == Type)
                return;
        }

        owner.AddBuff(BuffType<DroneSwarmCooldown>(), 2700 - (int)MaxTime);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Vector2 drawPos = Projectile.Center - Main.screenPosition;
        SpriteEffects fx = MathF.Abs(MathHelper.WrapAngle(Projectile.rotation)) > MathHelper.PiOver2
            ? SpriteEffects.FlipVertically
            : SpriteEffects.None;

        Main.EntitySpriteDraw(tex, drawPos, null, lightColor * Projectile.Opacity, Projectile.rotation, tex.Size() * 0.5f, Projectile.scale, fx, 0);
        return false;
    }
}