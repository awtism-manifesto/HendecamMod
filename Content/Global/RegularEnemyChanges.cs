using HendecamMod.Content.Projectiles.Enemies;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace HendecamMod.Content.Global;

public class RegularVanillaChanges : GlobalProjectile
{
    public override bool AppliesToEntity(Projectile entity, bool lateInstantiation)
    {
        return entity.type is ProjectileID.HarpyFeather or ProjectileID.FrostBeam;
    }

    public override void SetDefaults(Projectile entity)
    {
    }

    public override void OnSpawn(Projectile projectile, IEntitySource source)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            return;
        }

        if (source is not EntitySource_Parent { Entity: NPC npc })
        {
            return;
        }

        switch (projectile.type)
        {
            case ProjectileID.HarpyFeather:
                if (Main.expertMode && npc.type == NPCID.Harpy)
                {
                    SpawnHarpySpread(projectile);
                }
                break;

            case ProjectileID.FrostBeam:
                if (Main.expertMode && npc.type == NPCID.IceGolem)
                {
                    SpawnFrostCoreTack(projectile);
                }
                break;
        }
    }

    private static void SpawnHarpySpread(Projectile projectile)
    {
        int damage = (int)(projectile.damage * 0.75f);
        for (int i = 1; i < 3; i++)
        {
            Vector2 velocity = projectile.velocity.RotatedBy(MathHelper.ToRadians(i * 20f));
            Projectile.NewProjectile(
                projectile.GetSource_FromThis(),
                projectile.Center,
                velocity,
                ProjectileID.HarpyFeather,
                damage,
                projectile.knockBack,
                projectile.owner);
        }
    }

    private static void SpawnFrostCoreTack(Projectile projectile)
    {
        for (int i = 1; i < 8; i++)
        {
            Vector2 velocity = projectile.velocity.RotatedBy(MathHelper.ToRadians(i * 45f));
            int proj = Projectile.NewProjectile(
                projectile.GetSource_FromThis(),
                projectile.Center,
                velocity,
                ProjectileID.FrostBeam,
                projectile.damage,
                projectile.knockBack,
                projectile.owner);
            Main.projectile[proj].tileCollide = false;
            Main.projectile[proj].ai[2] = 1;

        }
    }
}