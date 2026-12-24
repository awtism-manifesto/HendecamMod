using HendecamMod.Common.Systems;
using HendecamMod.Content.Projectiles;
using System.IO;

namespace HendecamMod.Networking.Packets;

public sealed class CelestialSpawnPacket : HendecamPacket
{
    public CelestialSpawnPacket(bool isSun, Vector2 targetPos, int damage, float knockBack, float lobotometerCost)
    {
        Writer.Write(isSun);
        Writer.WriteVector2(targetPos);
        Writer.Write(damage);
        Writer.Write(knockBack);
        Writer.Write(lobotometerCost);
    }

    private CelestialSpawnPacket(bool isSun, float lobotometerCost)
    {
        Writer.Write(isSun);
        Writer.Write(lobotometerCost);
    }

    public override void Read(BinaryReader reader, int sender)
    {
        if (Main.dedServ)
        {
            bool isSun = reader.ReadBoolean();
            Vector2 targetPos = reader.ReadVector2();
            int damage = reader.ReadInt32();
            float knockBack = reader.ReadSingle();
            float lobotometerCost = reader.ReadSingle();

            if (sender < 0 || sender >= Main.maxPlayers)
                return;

            Player player = Main.player[sender];
            if (player == null || !player.active || player.dead)
                return;

            if (isSun ? TheSun.AnyActive() : TheFuckingMoon.AnyActive())
                return;

            int projType = isSun ? ProjectileType<TheSun>() : ProjectileType<TheFuckingMoon>();
            Projectile.NewProjectile(
                player.GetSource_ItemUse(player.HeldItem),
                player.Center,
                Vector2.Zero,
                projType,
                damage,
                knockBack,
                sender,
                0f,
                targetPos.X,
                targetPos.Y
            );

            NetSystem.SendPacket(new CelestialSpawnPacket(isSun, lobotometerCost), toClient: sender);
            return;
        }

        bool confirmedSun = reader.ReadBoolean();
        float confirmedCost = reader.ReadSingle();

        if (confirmedSun)
            TheSun.ClearSpawnPending();
        else
            TheFuckingMoon.ClearSpawnPending();

        if (confirmedCost > 0f && Main.LocalPlayer != null && Main.LocalPlayer.active)
            Main.LocalPlayer.GetModPlayer<LobotometerPlayer>().AddLobotometer(confirmedCost);
    }
}