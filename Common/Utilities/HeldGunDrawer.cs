using HendecamMod.Common.Systems.Players;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.PlayerDrawLayer;

namespace HendecamMod.Common.Utilities;

/*public class DrawLayerData
{
    public static Color DefaultColor() => new Color(255, 255, 255, 0) * 0.7f;

    public Asset<Texture2D> Texture { get; init; }

    public Func<Color> Color { get; init; } = DefaultColor;
}*/

public sealed class FrontGunLayer : PlayerDrawLayer
{
    private static List<int> ItemLayerData { get; set; } = [];

    public static void RegisterData(int type)
    {
        ItemLayerData ??= [];
        if (!ItemLayerData.Contains(type))
        {
            ItemLayerData.Add(type);
        }
    }

    public static bool IsRegistered(int type) => ItemLayerData != null && ItemLayerData.Contains(type);

    public static bool ShouldHoldGun(Player player, Item heldItem)
    {
        if (heldItem == null || heldItem.type <= ItemID.None)
            return false;

        if (!IsRegistered(heldItem.type) && !BackGunLayer.IsRegistered(heldItem.type))
            return false;

        if (player.JustDroppedAnItem || player.frozen || player.pulley || !player.CanVisuallyHoldItem(heldItem) || player.dead || (player.wet && heldItem.noWet))
            return false;

        return true;
    }

    public static Vector2 GetSyncedMouse(Player player, HendecamPlayer modPlayer)
    {
        if (!Main.dedServ && player.IsLocalPlayer())
            return Main.MouseWorld;

        if (modPlayer.HasAimOffset)
            return player.MountedCenter + modPlayer.AimOffset;

        if (modPlayer.MousePosition != Vector2.Zero)
            return modPlayer.MousePosition;

        return player.MountedCenter + new Vector2(player.direction * 32f, 0f);
    }

    public static void Hold(Player player)
    {
        HendecamPlayer modPlayer = player.GetModPlayer<HendecamPlayer>();
        Vector2 aimDir = modPlayer.GetAimDirection(player);

        player.direction = aimDir.X < 0f ? -1 : 1;

        float rotation = (aimDir * player.direction).ToRotation();
        player.SetCompositeArmFront(true, Player.CompositeArmStretchAmount.Full, rotation * player.gravDir - modPlayer.recoilFront * player.direction - MathHelper.PiOver2 * player.direction);
        player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.Full, rotation * player.gravDir - modPlayer.recoilBack * player.direction - MathHelper.PiOver2 * player.direction);
    }

    public override void Load()
    {
        ItemLayerData = [];
    }

    public override void Unload()
    {
        ItemLayerData = null;
    }

    public override Position GetDefaultPosition()
    {
        return new AfterParent(PlayerDrawLayers.HeldItem);
    }

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
    {
        Player drawPlayer = drawInfo.drawPlayer;
        Item heldItem = drawInfo.heldItem;

        if (drawInfo.headOnlyRender || drawInfo.shadow != 0f || drawPlayer.JustDroppedAnItem || drawPlayer.frozen || drawPlayer.pulley || !drawPlayer.CanVisuallyHoldItem(heldItem) || heldItem.type <= ItemID.None || drawPlayer.dead || drawPlayer.wet && heldItem.noWet)
        {
            return false;
        }

        return IsRegistered(heldItem.type);
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player drawPlayer = drawInfo.drawPlayer;
        HendecamPlayer modPlayer = drawPlayer.GetModPlayer<HendecamPlayer>();

        Item heldItem = drawInfo.heldItem;

        if (!IsRegistered(heldItem.type))
        {
            return;
        }

        Texture2D texture = TextureAssets.Item[heldItem.type].Value;
        Rectangle sourceRectangle = texture.Frame(1, 1);

        Color drawColor = Lighting.GetColor((int)(drawInfo.Position.X + drawPlayer.width * 0.5) / 16, (int)((drawInfo.Position.Y + drawPlayer.height * 0.5) / 16.0));

        Vector2 position = new Vector2((int)(drawInfo.Position.X - drawPlayer.bodyFrame.Width / 2 + drawPlayer.width / 2), (int)(drawInfo.Position.Y + drawPlayer.height - drawPlayer.bodyFrame.Height + 4f)) + drawPlayer.bodyPosition + new Vector2(drawPlayer.bodyFrame.Width / 2, drawPlayer.bodyFrame.Height / 2) - new Vector2(drawPlayer.direction * 5f, 0f);//Player.MountedCenter - new Vector2(Player.direction*4f, Player.gravDir*2f);
        position -= Main.screenPosition;

        Vector2 value = Main.OffsetsPlayerHeadgear[drawPlayer.bodyFrame.Y / drawPlayer.bodyFrame.Height];
        value.Y -= 2f;
        position += value * drawPlayer.gravDir;

        if (drawInfo.compFrontArmFrame.X / drawInfo.compFrontArmFrame.Width >= 7)
        {
            position += new Vector2(drawPlayer.direction, drawPlayer.gravDir);
        }

        Vector2 aimDir = modPlayer.GetAimDirection(drawPlayer);
        float rotation = (aimDir * drawPlayer.direction).ToRotation();

        Vector2 origin = new(0f, texture.Height);
        SpriteEffects effects = SpriteEffects.None;
        if (drawPlayer.direction == -1)
        {
            origin += new Vector2(texture.Width, 0f);
            effects = SpriteEffects.FlipHorizontally;
        }
        if (drawPlayer.gravDir == -1)
        {
            origin -= new Vector2(0f, texture.Height);
            effects |= SpriteEffects.FlipVertically;
        }

        float adjustedItemScale = drawPlayer.GetAdjustedItemScale(heldItem);
        Vector2 offset = heldItem.ModItem?.HoldoutOffset() ?? Vector2.Zero;

        DrawData drawData = new(texture, position, sourceRectangle, drawColor, rotation - modPlayer.recoilFront * drawPlayer.direction * drawPlayer.gravDir, origin + new Vector2((offset.X - 4f) * drawPlayer.direction, (offset.Y - 4f) * drawPlayer.gravDir), adjustedItemScale, effects, 0f);
        drawInfo.DrawDataCache.Add(drawData);
    }
}

public sealed class BackGunLayer : PlayerDrawLayer
{
    private static List<int> ItemLayerData { get; set; } = [];

    public static void RegisterData(int type)
    {
        ItemLayerData ??= [];
        if (!ItemLayerData.Contains(type))
        {
            ItemLayerData.Add(type);
        }
    }

    public static bool IsRegistered(int type) => ItemLayerData != null && ItemLayerData.Contains(type);

    public override void Load()
    {
        ItemLayerData = [];
    }

    public override void Unload()
    {
        ItemLayerData = null;
    }

    public override Position GetDefaultPosition()
    {
        return new AfterParent(PlayerDrawLayers.Skin);
    }

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
    {
        Player drawPlayer = drawInfo.drawPlayer;
        Item heldItem = drawInfo.heldItem;

        if (drawInfo.headOnlyRender || drawInfo.shadow != 0f || drawPlayer.JustDroppedAnItem || drawPlayer.frozen || drawPlayer.pulley || !drawPlayer.CanVisuallyHoldItem(heldItem) || heldItem.type <= ItemID.None || drawPlayer.dead || drawPlayer.wet && heldItem.noWet)
        {
            return false;
        }

        return IsRegistered(heldItem.type);
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player drawPlayer = drawInfo.drawPlayer;
        HendecamPlayer modPlayer = drawPlayer.GetModPlayer<HendecamPlayer>();

        Item heldItem = drawInfo.heldItem;

        if (!IsRegistered(heldItem.type))
        {
            return;
        }

        Texture2D texture = TextureAssets.Item[heldItem.type].Value;
        Rectangle sourceRectangle = texture.Frame(1, 1);

        Color drawColor = Lighting.GetColor((int)(drawInfo.Position.X + drawPlayer.width * 0.5) / 16, (int)((drawInfo.Position.Y + drawPlayer.height * 0.5) / 16.0));

        Vector2 position = new Vector2((int)(drawInfo.Position.X - drawPlayer.bodyFrame.Width / 2 + drawPlayer.width / 2), (int)(drawInfo.Position.Y + drawPlayer.height - drawPlayer.bodyFrame.Height + 4f)) + drawPlayer.bodyPosition + new Vector2(drawPlayer.bodyFrame.Width / 2, drawPlayer.bodyFrame.Height / 2) + new Vector2(drawPlayer.direction * 6f, drawPlayer.gravDir * 2f);//Player.MountedCenter - new Vector2(Player.direction*4f, Player.gravDir*2f);
        position -= Main.screenPosition;

        Vector2 value = Main.OffsetsPlayerHeadgear[drawPlayer.bodyFrame.Y / drawPlayer.bodyFrame.Height];
        value.Y -= 2f;
        position += value * drawPlayer.gravDir;

        if (drawInfo.compFrontArmFrame.X / drawInfo.compFrontArmFrame.Width >= 7)
        {
            position += new Vector2(drawPlayer.direction, drawPlayer.gravDir);
        }

        Vector2 aimDir = modPlayer.GetAimDirection(drawPlayer);
        float rotation = (aimDir * drawPlayer.direction).ToRotation();

        Vector2 origin = new(0f, texture.Height);
        SpriteEffects effects = SpriteEffects.None;
        if (drawPlayer.direction == -1)
        {
            origin += new Vector2(texture.Width, 0f);
            effects = SpriteEffects.FlipHorizontally;
        }
        if (drawPlayer.gravDir == -1)
        {
            origin -= new Vector2(0f, texture.Height);
            effects |= SpriteEffects.FlipVertically;
        }

        float adjustedItemScale = drawPlayer.GetAdjustedItemScale(heldItem);
        Vector2 offset = heldItem.ModItem?.HoldoutOffset() ?? Vector2.Zero;

        DrawData drawData = new(texture, position, sourceRectangle, drawColor, rotation - modPlayer.recoilBack * drawPlayer.direction * drawPlayer.gravDir, origin + new Vector2(offset.X * drawPlayer.direction, offset.Y * drawPlayer.gravDir), adjustedItemScale, effects, 0f);
        drawInfo.DrawDataCache.Add(drawData);
    }
}