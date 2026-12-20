using HendecamMod.Common.Systems.Assets;
using HendecamMod.Content.Items.Mounts;
using Terraria;
using Terraria.ModLoader;

namespace HendecamMod.Content.Buffs.Mounts
{
    public class ApacheMountBuff : ModBuff
    {
        public override string Texture => HendecamTextures.BlankTexturePath;

        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;
            Main.buffNoSave[Type] = true;
        }

        public override void Update(Player player, ref int buffIndex)
        {
            player.mount.SetMount(ModContent.MountType<ApacheMount>(), player);
            player.buffTime[buffIndex] = 10;
        }
    }
}