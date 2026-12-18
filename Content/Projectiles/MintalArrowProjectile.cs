using HendecamMod.Content.DamageClasses;
using Microsoft.Xna.Framework.Graphics;
using Terraria.GameContent;

namespace HendecamMod.Content.Projectiles;

public class MintalArrowProjectile : ModProjectile
{
    
    

    private bool hasManaForHoming = true;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Projectile.type] = 12; 
        ProjectileID.Sets.TrailingMode[Projectile.type] = 0; 
    }

    public override void SetDefaults()
    {
        Projectile.width = 6;
        Projectile.height = 6;
        Projectile.friendly = true;
        Projectile.penetrate = 2; 
        Projectile.DamageType = GetInstance<RangedMagicDamage>();
        Projectile.light = 0.25f;
      
        Projectile.extraUpdates = 1;
        Projectile.timeLeft = 240;
        Projectile.usesLocalNPCImmunity = true;
        Projectile.localNPCHitCooldown = 20;
        Projectile.aiStyle = 1;
        AIType = ProjectileID.Bullet;
        Projectile.tileCollide = false;
    }



    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D texture = TextureAssets.Projectile[Type].Value;

      
        Vector2 drawOrigin = new Vector2(texture.Width * 0.5f, Projectile.height * 0.5f);
        for (int k = 0; k < Projectile.oldPos.Length; k++)
        {
            Vector2 drawPos = Projectile.oldPos[k] - Main.screenPosition + drawOrigin + new Vector2(0f, Projectile.gfxOffY);
            Color color = Projectile.GetAlpha(lightColor) * ((Projectile.oldPos.Length - k) / (float)Projectile.oldPos.Length);
            Main.EntitySpriteDraw(texture, drawPos, null, color, Projectile.rotation, drawOrigin, Projectile.scale, SpriteEffects.None);
        }

        return true;
    }

    public bool isHoming;

    public override void AI()
    {
        Player player = Main.player[Projectile.owner];
        isHoming = false;

        hasManaForHoming = player.statMana > 0;
        bool thisArrowControlled = false;

        for (int i = 0; i < 2; i++)
        {
            if (!player.controlUseItem && hasManaForHoming)
            {
                Vector2 targetPos = Main.screenPosition + new Vector2(Main.mouseX, Main.mouseY);
                float length = Projectile.velocity.Length();
                float targetAngle = Projectile.AngleTo(targetPos);
                Projectile.velocity = Projectile.velocity.ToRotation().AngleTowards(targetAngle, MathHelper.ToRadians(5f)).ToRotationVector2() * length;
                Projectile.velocity *= 1.01f;
                isHoming = true;
                thisArrowControlled = true;
            }
            else if (Projectile.timeLeft < 175)
            {
                Projectile.velocity *= 0.993f;
            }
        }

       
        

        if (thisArrowControlled)
        {
            ManaDrainSystem.AnyControlledArrow = true;
        }

    }

    
}
public class ManaDrainSystem : ModSystem
{
    public static bool AnyControlledArrow { get; set; }
    private int manaDrainTimer;
    private const int MANA_DRAIN_INTERVAL = 10; 
    private const int MANA_DRAIN_AMOUNT = 3;

    
    private bool flagResetThisFrame = false;

    public override void PreUpdateProjectiles()
    {
       
        AnyControlledArrow = false;
        flagResetThisFrame = true;
    }

    public override void PostUpdateProjectiles()
    {
       
    }

    public override void PostUpdatePlayers()
    {
        
        if (Main.netMode == NetmodeID.Server)
            return;

        Player player = Main.LocalPlayer;

      
        if (AnyControlledArrow)
        {
            manaDrainTimer++;

           

            if (manaDrainTimer >= MANA_DRAIN_INTERVAL)
            {
               
                if (player.CheckMana(MANA_DRAIN_AMOUNT, true))
                {
                    player.manaRegenDelay = (int)player.maxRegenDelay;
                }

               
                manaDrainTimer = 0;
            }
        }
        else
        {
           
            manaDrainTimer = 0;
        }

        
        flagResetThisFrame = false;
    }
}

