using HendecamMod.Content.NPCs.Bosses;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Consumables
{
    public abstract class BossSummoner : ModItem
    {
        public abstract int NPCType { get; }
        public virtual Vector2? CustomSpawnPosition(Player player) => null;

        public override bool? UseItem(Player player)
        {
            if (Main.netMode != NetmodeID.Server)
            {
                SoundEngine.PlaySound(SoundID.Roar, player.position);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2? customPos = CustomSpawnPosition(player);

                if (customPos.HasValue)
                {
                    int npcID = NPC.NewNPC(player.GetSource_ItemUse(Item), (int)customPos.Value.X, (int)customPos.Value.Y, NPCType);

                    if (npcID < Main.maxNPCs)
                    {
                        Main.npc[npcID].netUpdate = true;
                        if (Main.netMode == NetmodeID.Server)
                        {
                            ChatHelper.BroadcastChatMessage(NetworkText.FromKey("Announcement.HasAwoken", Main.npc[npcID].TypeName), new Color(175, 75, 255));
                        }
                        else
                        {
                            Main.NewText(Language.GetTextValue("Announcement.HasAwoken", Main.npc[npcID].TypeName), 175, 75, 255);
                        }
                    }
                }
                else
                {
                    NPC.SpawnOnPlayer(player.whoAmI, NPCType);
                }
            }
            return true;
        }
    }
}