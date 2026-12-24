using HendecamMod.Common.Systems.Assets;
using HendecamMod.Content.DamageClasses;
using HendecamMod.Content.Global;
using Terraria.DataStructures;
using static HendecamMod.Content.Items.Accessories.IronLung;

namespace HendecamMod.Content.Projectiles.Items.VapeProjectiles;

// This example is similar to the Wooden Arrow projectile
public class ThoriumVapeSmoke : ModProjectile
{
    public override string Texture => HendecamTextures.BlankTexturePath;

    public override void SetDefaults()
    {
        Projectile.width = 16; // The width of projectile hitbox
        Projectile.height = 16; // The height of projectile hitbox
        Projectile.usesLocalNPCImmunity = true;
        Projectile.penetrate = 4;
        Projectile.localNPCHitCooldown = 20;
       
        Projectile.friendly = true;
        Projectile.DamageType = GetInstance<StupidDamage>();
        Projectile.timeLeft = 61;
        Projectile.GetGlobalProjectile<VapeMark>().VapeProj = true;
    }
    public override void OnSpawn(IEntitySource source)
    {
        var vapeMark = Projectile.GetGlobalProjectile<VapeMark>();
        vapeMark.VapeProj = true;
        vapeMark.DustScale = 3.05f;


    }
    public override void AI()
    {


        Player player = Main.player[Projectile.owner];
        if (player.GetModPlayer<IronLungPlayer>().IronLungs == true)
        {
            Projectile.extraUpdates = 1;
        }
        if (player.GetModPlayer<IronLungPlayer>().IronLungs == false)
        {
            // Apply gravity after a quarter of a second
            Projectile.ai[0] += 1f;
            if (Projectile.ai[0] >= 6f)
            {
                Projectile.ai[0] = 6f;
                Projectile.velocity.Y -= 0.139f;
            }
        }

        // The projectile is rotated to face the direction of travel
        Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;

       

        for (int i = 0; i < 2; i++)
        {
            float posOffsetX = 0f;
            float posOffsetY = 0f;
            if (i == 1)
            {
                posOffsetX = Projectile.velocity.X * 2.5f;
                posOffsetY = Projectile.velocity.Y * 2.5f;
            }

           
           
            Dust fireDust = Dust.NewDustDirect(new Vector2(Projectile.position.X + 1f + posOffsetX, Projectile.position.Y + 1f + posOffsetY) - Projectile.velocity * 0.1f, Projectile.width - 10, Projectile.height - 10, DustID.Vortex, 0f, 0f, 100, Color.AliceBlue, 1.25f);
            fireDust.fadeIn = 0.1f + Main.rand.Next(2) * 0.1f;
            fireDust.noGravity = true;
            fireDust.velocity *= 1.33f;
            Dust fire2Dust = Dust.NewDustDirect(new Vector2(Projectile.position.X + 1f + posOffsetX, Projectile.position.Y + 1f + posOffsetY) - Projectile.velocity * 0.1f, Projectile.width - 10, Projectile.height - 10, DustID.Gold, 0f, 0f, 100, default, 0.75f);
            fire2Dust.fadeIn = 0.05f + Main.rand.Next(1) * 0.05f;
            fire2Dust.noGravity = true;
            fire2Dust.velocity *= 1.05f;
        }

    }

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
       

        Projectile.damage = (int)(Projectile.damage * 0.91f);
    }

   
}