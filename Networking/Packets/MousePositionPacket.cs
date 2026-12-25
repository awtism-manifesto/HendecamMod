using HendecamMod.Common.Systems.Players;
using System.IO;
using Terraria;
using Terraria.ID;

namespace HendecamMod.Networking.Packets;

public sealed class MousePositionPacket : HendecamPacket
{
    public MousePositionPacket(Player player)
        : this(player, player.GetModPlayer<HendecamPlayer>().AimOffset, false, 0f, 0f)
    {
    }

    public MousePositionPacket(Player player, Vector2 aimOffset, bool hasRecoil, float recoilFront, float recoilBack)
    {
        Writer.Write((byte)player.whoAmI);
        Writer.WriteVector2(aimOffset);
        Writer.Write(hasRecoil);
        if (hasRecoil)
        {
            Writer.Write(recoilFront);
            Writer.Write(recoilBack);
        }
    }

    public override void Read(BinaryReader reader, int sender)
    {
        byte playerIdx = reader.ReadByte();
        Vector2 aimOffset = reader.ReadVector2();
        bool hasRecoil = reader.ReadBoolean();
        float recoilFront = hasRecoil ? reader.ReadSingle() : 0f;
        float recoilBack = hasRecoil ? reader.ReadSingle() : 0f;

        int whoAmI = Main.netMode == NetmodeID.Server && sender >= 0 && sender < Main.maxPlayers
            ? sender
            : playerIdx;

        if (whoAmI < 0 || whoAmI >= Main.maxPlayers)
            return;

        if (Main.netMode == NetmodeID.MultiplayerClient && whoAmI == Main.myPlayer)
            return;

        Player player = Main.player[whoAmI];
        if (player == null || !player.active || !player.TryGetModPlayer(out HendecamPlayer modPlayer))
            return;

        modPlayer.ApplySyncedAim(aimOffset, hasRecoil, recoilFront, recoilBack);

        if (Main.netMode == NetmodeID.Server)
        {
            NetSystem.SendPacket(new MousePositionPacket(player, aimOffset, hasRecoil, recoilFront, recoilBack), ignoreClient: sender);
        }
    }
}