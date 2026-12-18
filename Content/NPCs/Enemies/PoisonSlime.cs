using HendecamMod.Content.Buffs;
using HendecamMod.Content.Dusts;
using HendecamMod.Content.Items.Placeables;
using HendecamMod.Content.Tiles.Blocks;
using Terraria.GameContent.ItemDropRules;
using Terraria.ModLoader.Utilities;

namespace HendecamMod.Content.NPCs.Enemies;

// Party Zombie is a pretty basic clone of a vanilla NPC. To learn how to further adapt vanilla NPC behaviors, see https://github.com/tModLoader/tModLoader/wiki/Advanced-Vanilla-Code-Adaption#example-npc-npc-clone-with-modified-projectile-hoplite
public class PoisonSlime : ModNPC
{
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = Main.npcFrameCount[NPCID.BlueSlime];

        NPCID.Sets.ShimmerTransformToNPC[NPC.type] = NPCID.ShimmerSlime;

        NPCID.Sets.NPCBestiaryDrawModifiers value = new NPCID.Sets.NPCBestiaryDrawModifiers
        {
            // Influences how the NPC looks in the Bestiary
            Velocity = 1f // Draws the NPC in the bestiary as if its walking +1 tiles in the x direction
        };
        NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, value);
    }

    public override void SetDefaults()
    {
        NPC.width = 34;
        NPC.height = 24;
        NPC.damage = 55;
        NPC.defense = 25;
        NPC.lifeMax = 170;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.value = 1280f;
        NPC.knockBackResist = 0.7f;
        NPC.aiStyle = NPCAIStyleID.Slime; 

        AIType = NPCID.BlueSlime; // Use vanilla zombie's type when executing AI code. (This also means it will try to despawn during daytime)
        AnimationType = NPCID.GreenSlime; // Use vanilla zombie's type when executing animation code. Important to also match Main.npcFrameCount[NPC.type] in SetStaticDefaults.
        Banner = Type;
        BannerItem = ItemType<PoisonSlimeBanner>();
    }
    public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
    {


        int buffType = BuffID.Poisoned;


        int timeToAdd = (int)(Main.rand.NextFloat(2, 5) * 45);
        target.AddBuff(buffType, timeToAdd);
    }
    public override void ModifyNPCLoot(NPCLoot npcLoot)
    {
        // Since Party Zombie is essentially just another variation of Zombie, we'd like to mimic the Zombie drops.
        // To do this, we can either (1) copy the drops from the Zombie directly or (2) just recreate the drops in our code.
        // (1) Copying the drops directly means that if Terraria updates and changes the Zombie drops, your ModNPC will also inherit the changes automatically.
        // (2) Recreating the drops can give you more control if desired but requires consulting the wiki, bestiary, or source code and then writing drop code.

        // (1) This example shows copying the drops directly. For consistency and mod compatibility, we suggest using the smallest positive NPCID when dealing with npcs with many variants and shared drop pools.
        var zombieDropRules = Main.ItemDropsDB.GetRulesForNPCID(NPCID.GreenSlime, false); // false is important here
        foreach (var zombieDropRule in zombieDropRules)
        {
            // In this foreach loop, we simple add each drop to the PartyZombie drop pool. 
            npcLoot.Add(zombieDropRule);
        }

        npcLoot.Add(ItemDropRule.Common(ItemID.PoisonStaff, 20));
        npcLoot.Add(ItemDropRule.Common(ItemID.FlaskofPoison, 10, 3, 6));
        npcLoot.Add(ItemDropRule.Common(ItemType<AcidCloud>(), 1, 5, 35));
    }

    public override void OnKill()
    {
      
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (!Main.expertMode) return;

        int tileType = ModContent.TileType<AcidCloudPlaced>();
        int radius = 3; 
        int centerX = (int)(NPC.Center.X / 16f);
        int centerY = (int)(NPC.Center.Y / 16f);

        for (int x = centerX - radius; x <= centerX + radius; x++)
        {
            for (int y = centerY - radius; y <= centerY + radius; y++)
            {
               
                if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY)
                    continue;

                
                float dx = x - centerX;
                float dy = y - centerY;
                float dist = MathF.Sqrt(dx * dx + dy * dy);
                if (dist < radius - 0.5f || dist > radius + 0.5f)
                    continue;

                Tile tile = Main.tile[x, y];

              
                if (tile.HasTile)
                    continue;
               

                WorldGen.PlaceTile(x, y, tileType, mute: true, forced: false);
            }
        }
    }
    public override float SpawnChance(NPCSpawnInfo spawnInfo)
    {
        
        return SpawnCondition.HardmodeJungle.Chance * 0.67f;
    }
}