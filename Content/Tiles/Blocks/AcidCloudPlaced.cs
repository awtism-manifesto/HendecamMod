using HendecamMod.Content.NPCs.Enemies;
using Terraria;
using Terraria.DataStructures;

namespace HendecamMod.Content.Tiles.Blocks;

public class AcidCloudPlaced : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = false;
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;

        DustType = DustID.Cloud;
        HitSound = SoundID.Dig;

        AddMapEntry(new Color(210, 255, 191));
    }



    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}
public  class AcidCloudCooldown : ModSystem
{
    public static int Cooldown;
    public const int MaxCooldown = 30;
    public override void PostUpdateEverything()
    {
        if (Cooldown > 0)
            Cooldown--;
    }
}
public class AcidCloudPlayer : ModPlayer
{
    public override void PostUpdate()
    {

        if (AcidCloudCooldown.Cooldown > 0) return;
        if (Main.netMode == NetmodeID.Server) return;
      
        Point min = (Player.position / 16).ToPoint();
        Point max = ((Player.position + Player.Size) / 16).ToPoint();

        for (int x = min.X; x <= max.X; x++)
            for (int y = min.Y; y <= max.Y; y++)
            {
                if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) continue;
                Tile tile = Main.tile[x, y];
                if (tile.HasTile && tile.TileType == ModContent.TileType<AcidCloudPlaced>())
                {
                    Player.Hurt(PlayerDeathReason.ByCustomReason($"{Player.name} was dissolved in an acid cloud"), 50, 0); // need to hook up w localization later
                    Player.AddBuff(BuffID.Poisoned, 180);
                    AcidCloudCooldown.Cooldown = AcidCloudCooldown.MaxCooldown;
                    return;
                }
            }
    }
}
public class AcidCloudNPC : GlobalNPC
{
    public override void PostAI(NPC npc)
    {
        if (AcidCloudCooldown.Cooldown > 0) return;
        if (Main.netMode == NetmodeID.MultiplayerClient) return;
        if (npc.type == NPCType<PoisonSlime>()) return;
        Point min = (npc.position / 16).ToPoint();
        Point max = ((npc.position + npc.Size) / 16).ToPoint();

        for (int x = min.X; x <= max.X; x++)
            for (int y = min.Y; y <= max.Y; y++)
            {
                if (x < 0 || y < 0 || x >= Main.maxTilesX || y >= Main.maxTilesY) continue;
                Tile tile = Main.tile[x, y];
                if (tile.HasTile && tile.TileType == ModContent.TileType<AcidCloudPlaced>())
                {
                    npc.SimpleStrikeNPC(50, 1, false, 0, null, true, 0);
                    npc.AddBuff(BuffID.Poisoned, 180);
                    AcidCloudCooldown.Cooldown = AcidCloudCooldown.MaxCooldown;
                    return;
                }
            }
    }
}