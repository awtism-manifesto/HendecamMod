using Terraria.Audio;
using Terraria.ID;

namespace HendecamMod.Content.Projectiles;

public class MerFlare2 : ModProjectile
{
   
    private const int TicksBetweenShots = 3;

    
    private int ShotsFired => (int)(Projectile.ai[1] - Projectile.localAI[0]);
    private int TargetWhoAmI => (int)Projectile.ai[0];

    public override void SetDefaults()
    {
        Projectile.width = 1;
        Projectile.height = 1;
        Projectile.friendly = false;
        Projectile.hostile = false;
        Projectile.penetrate = -1;
        Projectile.timeLeft = 300;     
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.aiStyle = -1;        
        Projectile.hide = true;        
        Projectile.netImportant = true;
    }

    public override bool? CanDamage() => false;

    public override bool PreDraw(ref Color lightColor) => false;

    public override void AI()
    {
       
        if (Projectile.owner != Main.myPlayer)
            return;

        Projectile.localAI[1]++; 

        if (Projectile.localAI[1] < TicksBetweenShots)
            return;

        Projectile.localAI[1] = 0f;

        
        if (!Main.npc.IndexInRange(TargetWhoAmI) || !Main.npc[TargetWhoAmI].active)
        {
            Projectile.Kill();
            return;
        }

        NPC target = Main.npc[TargetWhoAmI];
        int totalShots = (int)Projectile.ai[1];
        int fired = (int)Projectile.localAI[0];

        if (fired >= totalShots)
        {
            Projectile.Kill();
            return;
        }

       
        Vector2 spawnPos = target.Center + new Vector2(Main.rand.NextFloat(-67f, 67f), -770f);
        Vector2 direction = spawnPos.DirectionTo(target.Center);
        Vector2 velocity = direction * 32f;

        Projectile.NewProjectile(
            Projectile.GetSource_FromThis(),
            spawnPos,
            velocity,
            ProjectileType<MinieMag>(),
            (int)(Projectile.damage * 0.5f),
            Projectile.knockBack,
            Projectile.owner);

        SoundEngine.PlaySound(new SoundStyle($"{nameof(HendecamMod)}/Assets/Sounds/SVDShoot") with { Volume = 0.595f }, spawnPos);

        Projectile.localAI[0]++; 
    }

  
    public override void SendExtraAI(System.IO.BinaryWriter writer)
    {
        writer.Write(Projectile.localAI[0]);
        writer.Write(Projectile.localAI[1]);
    }

    public override void ReceiveExtraAI(System.IO.BinaryReader reader)
    {
        Projectile.localAI[0] = reader.ReadSingle();
        Projectile.localAI[1] = reader.ReadSingle();
    }
}