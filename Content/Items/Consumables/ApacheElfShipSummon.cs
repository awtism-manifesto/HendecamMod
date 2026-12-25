using HendecamMod.Common.Systems;
using HendecamMod.Content.NPCs.Bosses.ApacheBoss;
using HendecamMod.Content.NPCs.Town.AlpineNPC;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Consumables;

public class ApacheElfShipSummon : BossSummoner
{
    public override int NPCType => ModContent.NPCType<ApacheElfShip>();

    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
        ItemID.Sets.SortingPriorityBossSpawns[Type] = 13;
    }

    public override void SetDefaults()
    {
        Item.width = 38;
        Item.height = 30;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Cyan;
        Item.useAnimation = 15;
        Item.useTime = 15;
        Item.useStyle = ItemUseStyleID.HoldUp;
    }

    public override void ModifyResearchSorting(ref ContentSamples.CreativeHelper.ItemGroup itemGroup)
    {
        itemGroup = ContentSamples.CreativeHelper.ItemGroup.BossSpawners;
    }

    public override bool CanUseItem(Player player)
    {
        return !NPC.AnyNPCs(NPCType) && !NPC.AnyNPCs(ModContent.NPCType<FallingAlpine>());
    }

    public override bool? UseItem(Player player)
    {
        if (Main.netMode != NetmodeID.Server)
            SoundEngine.PlaySound(SoundID.AbigailUpgrade, player.position);

        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            string key = BossDownedSystem.downedApacheElfShip
                ? this.GetLocalizationKey("RematchSummon")
                : this.GetLocalizationKey("FirstSummon");
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(key), new Color(185, 105, 105));
        }

        return base.UseItem(player);
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient(ItemID.HallowedBar, 5);
        recipe.AddIngredient<CandyHeart>(15);
        recipe.AddTile(TileID.MythrilAnvil);
        if (ModLoader.TryGetMod("SOTS", out Mod SOTSMerica) && SOTSMerica.TryFind("HelicopterParts", out ModItem HelicopterParts))
            recipe.AddIngredient(HelicopterParts.Type);
        recipe.Register();
    }
}