using HendecamMod.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Consumables;

public class GovernmentFeed : BossSummoner
{
    public override int NPCType => ModContent.NPCType<FreeestBird>();

    public override Vector2? CustomSpawnPosition(Player player) => player.Center + new Vector2(0f, -850f);

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 3;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 12;
    }

    public override void SetDefaults()
    {
        Item.width = 28;
        Item.height = 28;
        Item.maxStack = Item.CommonMaxStack;
        Item.rare = ItemRarityID.LightRed;
        Item.useAnimation = 30;
        Item.useTime = 30;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.consumable = true;
        Item.value = 480000;
    }
    public override bool CanUseItem(Player player)
    {
        if (NPC.AnyNPCs(NPCType))
            return false;

        int watcherType = ModContent.NPCType<FreeestBirdWatching>();
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.type == watcherType && npc.ai[0] == 1f)
                return false;
        }

        return true;
    }

    public override bool? UseItem(Player player)
    {
        int watcherType = ModContent.NPCType<FreeestBirdWatching>();
        NPC watcher = null;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.type == watcherType)
            {
                watcher = npc;
                break;
            }
        }

        if (watcher != null)
        {
            if (Main.netMode != NetmodeID.Server)
                SoundEngine.PlaySound(SoundID.Roar, player.position);

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                watcher.ai[0] = 1f;
                watcher.ai[1] = 0f;
                watcher.target = player.whoAmI;
                watcher.netUpdate = true;
            }

            return true;
        }

        return base.UseItem(player);
    }
}