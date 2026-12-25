using HendecamMod.Common.Systems.Particles;
using HendecamMod.Content.NPCs.Bosses.ApacheBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Projectiles.Enemies.ApacheBoss;

public class ChinookSupplyCrate : ModProjectile
{
    public override void SetDefaults()
    {
        Projectile.width = 20;
        Projectile.height = 20;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = true;
        Projectile.ignoreWater = false;
        Projectile.penetrate = 1;
        Projectile.timeLeft = 360;
    }

    public override bool TileCollideStyle(ref int width, ref int height, ref bool fallThrough, ref Vector2 hitboxCenterFrac)
    {
        NPC elf = Main.npc[(int)Projectile.ai[1]];
        if (elf.active && elf.type == ModContent.NPCType<ApacheElfShip>())
        {
            Player player = Main.player[elf.target];
            width = 15;
            height = 15;
            fallThrough = player.Center.Y >= Projectile.Bottom.Y + 20;
        }
        return true;
    }
    public static bool ExpertMode => Main.expertMode;
    public static bool MasterMode => Main.masterMode;
    public static bool LegendaryMode => (Main.getGoodWorld || Main.zenithWorld) && Main.masterMode;
    public override void AI()
    {
        Projectile.ai[0]++;
        Projectile.velocity.X *= 0.9f;
        Projectile.velocity.Y = MathHelper.Clamp(Projectile.velocity.Y + 0.15f, -10f, 10f);
        Projectile.rotation = MathHelper.Lerp(Projectile.rotation, Projectile.velocity.X * 0.06f, 0.15f);

        if (!Main.dedServ && Main.rand.NextBool(3))
        {
            Dust smoke = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.Smoke, 0f, -1f, 120, default, 1.1f);
            smoke.noGravity = true;
            smoke.velocity *= 0.3f;
        }
    }

    public override void OnKill(int timeLeft)
    {
        SoundEngine.PlaySound(SoundID.Item14, Projectile.Center);
        SoundEngine.PlaySound(SoundID.Dig, Projectile.Center);

        if (!Main.dedServ)
        {
            for (int i = 0; i < 18; i++)
            {
                Color randColor = Main.rand.NextFromList(Color.Orange, Color.OrangeRed, Color.SlateGray, Color.Gray);
                ParticleSystem.SpawnParticle(
                    ParticleID.Streak,
                    Projectile.Center,
                    Vector2.UnitY.RotatedByRandom(MathHelper.Pi) * Main.rand.NextFloat(2f, 4.5f),
                    randColor,
                    1f,
                    Main.rand.NextFloat(0.85f, 1.3f)
                );
            }

            for (int g = 0; g < 3; g++)
            {
                Gore.NewGore(Projectile.GetSource_Death(), Projectile.Center, new Vector2(Main.rand.NextFloat(-3f, 3f), Main.rand.NextFloat(-4f, -1f)), Main.rand.Next(61, 64), 0.9f);
            }
        }

        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            if (ExpertMode || MasterMode || LegendaryMode)
            {
                int shrapnelCount = 5;
                for (int i = 0; i < shrapnelCount; i++)
                {
                    float t = i / (float)(shrapnelCount - 1) - 0.5f;
                    float angle = -MathHelper.PiOver2 + t * MathHelper.ToRadians(90f) + Main.rand.NextFloat(-0.06f, 0.06f);
                    Vector2 shrapnelVel = angle.ToRotationVector2() * Main.rand.NextFloat(9.5f, 12.5f);

                    Projectile p = Projectile.NewProjectileDirect(
                        Projectile.GetSource_FromThis(),
                        Projectile.Center - new Vector2(0f, Projectile.height),
                        shrapnelVel,
                        ModContent.ProjectileType<DartshipBullet>(),
                        Projectile.damage,
                        1.5f,
                        Main.myPlayer
                    );
                    p.hostile = true;
                    p.friendly = false;
                }
            }
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Texture2D tex = TextureAssets.Projectile[Type].Value;
        Main.EntitySpriteDraw(
            tex,
            Projectile.Center - Main.screenPosition,
            null,
            lightColor,
            Projectile.rotation,
            tex.Size() / 2f,
            Projectile.scale,
            SpriteEffects.None,
            0
        );
        return false;
    }
}