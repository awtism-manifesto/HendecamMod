using HendecamMod.Common.Systems;
using HendecamMod.Content.Projectiles;
using System.IO;

namespace HendecamMod.Networking.Packets;

public sealed class CelestialSpawnPacket : HendecamPacket
{
    private const byte ActionRequest = 0;
    private const byte ActionApprove = 1;
    private const byte ActionDeny = 2;

    private CelestialSpawnPacket(byte action, bool isSun, Vector2 targetPos, int damage, float knockBack, float lobotometerCost)
    {
        Writer.Write(action);
        Writer.Write(isSun);
        if (action != ActionDeny)
        {
            Writer.WriteVector2(targetPos);
            Writer.Write(damage);
            Writer.Write(knockBack);
            Writer.Write(lobotometerCost);
        }
    }

    public static CelestialSpawnPacket Request(bool isSun, Vector2 targetPos, int damage, float knockBack, float lobotometerCost)
        => new(ActionRequest, isSun, targetPos, damage, knockBack, lobotometerCost);

    public static CelestialSpawnPacket Approve(bool isSun, Vector2 targetPos, int damage, float knockBack, float lobotometerCost)
        => new(ActionApprove, isSun, targetPos, damage, knockBack, lobotometerCost);

    public static CelestialSpawnPacket Deny(bool isSun)
        => new(ActionDeny, isSun, Vector2.Zero, 0, 0f, 0f);

    public override void Read(BinaryReader reader, int sender)
    {
        byte action = reader.ReadByte();
        bool isSun = reader.ReadBoolean();

        if (action == ActionDeny)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                return;

            if (isSun)
                TheSun.MarkSpawnPending(12u);
            else
                TheFuckingMoon.MarkSpawnPending(12u);
            return;
        }

        Vector2 targetPos = reader.ReadVector2();
        int damage = reader.ReadInt32();
        float knockBack = reader.ReadSingle();
        float lobotometerCost = reader.ReadSingle();

        if (action == ActionRequest)
        {
            if (Main.netMode != NetmodeID.Server)
                return;

            if (sender < 0 || sender >= Main.maxPlayers)
                return;

            Player player = Main.player[sender];
            if (player == null || !player.active || player.dead)
                return;

            bool blocked = isSun
                ? TheSun.AnyActive() || TheSun.IsServerLocked()
                : TheFuckingMoon.AnyActive() || TheFuckingMoon.IsServerLocked();

            if (blocked)
            {
                NetSystem.SendPacket(Deny(isSun), toClient: sender);
                return;
            }

            if (isSun)
                TheSun.LockServer();
            else
                TheFuckingMoon.LockServer();

            NetSystem.SendPacket(Approve(isSun, targetPos, damage, knockBack, lobotometerCost), toClient: sender);
            return;
        }

        if (action == ActionApprove)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
                return;

            if (isSun)
                TheSun.ClearSpawnPending();
            else
                TheFuckingMoon.ClearSpawnPending();

            Player player = Main.LocalPlayer;
            if (player == null || !player.active || player.dead)
                return;

            if (isSun ? TheSun.AnyActive() : TheFuckingMoon.AnyActive())
                return;

            if (lobotometerCost > 0f)
                player.GetModPlayer<LobotometerPlayer>().AddLobotometer(lobotometerCost);

            int projType = isSun ? ProjectileType<TheSun>() : ProjectileType<TheFuckingMoon>();
            Projectile.NewProjectile(
                player.GetSource_ItemUse(player.HeldItem),
                player.Center,
                Vector2.Zero,
                projType,
                damage,
                knockBack,
                Main.myPlayer,
                0f,
                targetPos.X,
                targetPos.Y
            );
        }
    }
}