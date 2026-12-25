using HendecamMod.Content.NPCs.Bosses.FreeestBoss;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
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

        NPC watcher = FindWatcher(ModContent.NPCType<FreeestBirdWatching>());
        if (watcher == null)
            return true;

        if (watcher.ai[0] == FreeestBirdWatching.StateLaunching)
            return false;

        if (Main.zenithWorld && watcher.ai[0] == FreeestBirdWatching.StateStalking)
            return false;

        return true;
    }

    public override bool? UseItem(Player player)
    {
        int watcherType = ModContent.NPCType<FreeestBirdWatching>();
        NPC watcher = FindWatcher(watcherType);

        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            if (watcher != null)
            {
                watcher.ai[0] = Main.zenithWorld
                    ? FreeestBirdWatching.StateStalking
                    : FreeestBirdWatching.StateLaunching;
                watcher.ai[1] = 0f;
                watcher.target = player.whoAmI;
                watcher.netUpdate = true;
            }
            else
            {
                float initialState = Main.zenithWorld
                    ? FreeestBirdWatching.StateStalking
                    : FreeestBirdWatching.StateWatching;

                Vector2 spawnPos = player.Center + new Vector2(player.direction * 350f, -180f);
                int idx = NPC.NewNPC(
                    player.GetSource_ItemUse(Item),
                    (int)spawnPos.X,
                    (int)spawnPos.Y,
                    watcherType,
                    ai0: initialState
                );
                if (idx < Main.maxNPCs)
                {
                    Main.npc[idx].target = player.whoAmI;
                    Main.npc[idx].netUpdate = true;
                }
            }
        }

        return true;
    }

    private static NPC FindWatcher(int watcherType)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.type == watcherType)
                return npc;
        }

        return null;
    }
}