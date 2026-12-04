using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Accessories;

[AutoloadEquip(EquipType.Back)]
public class JerryRiggedFlockCamera : ModItem
{
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount = 1;
    }

    public override void SetDefaults()
    {
        Item.width = 30;
        Item.height = 42;
        Item.accessory = true;
        Item.expert = true;
        Item.rare = ItemRarityID.Expert;
        Item.defense = 4;
        Item.value = Item.sellPrice(gold: 4);
    }

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.GetModPlayer<FlockCameraPlayer>().HasFlockCamera = true;
    }
}

public class FlockCameraPlayer : ModPlayer
{
    public const byte ShotPacketId = 250;

    public int SnapDelayTicks = 20;
    public float CooldownTicks = 240f;
    public float CooldownSpeedPerProjectile = 0.05f;
    public float MaxCooldownSpeed = 3f;
    public int MaxCharges = 3;
    public int BeamDuration = 12;
    public float DetectRange = 200f;
    public float ScanRange = 500f;
    public int MaxProjectileSize = 400;

    public bool HasFlockCamera;
    public int Charges;
    public float CooldownTimer;
    public int SnapDelay;
    public int BeamTimer;
    public float HaloFlashBlend;
    public float CooldownBlend;
    public Vector2 BeamTarget;
    public Vector2 ShakeOffset;

    public bool IsOnCooldown => Charges <= 0 && CooldownTimer > 0f;

    public override void Initialize()
    {
        Charges = MaxCharges;
    }

    public override void ResetEffects()
    {
        HasFlockCamera = false;
    }

    public void UpdateCam()
    {
        SnapDelayTicks = 20;
        CooldownTicks = 240f;
        CooldownSpeedPerProjectile = 0.05f;
        MaxCooldownSpeed = 3f;
        MaxCharges = 3;
        BeamDuration = 12;
        DetectRange = 200f;
        ScanRange = 500f;
        MaxProjectileSize = 400;
    }

    public Vector2 GetCameraWorldPos()
    {
        return Player.MountedCenter + new Vector2(-Player.direction * 18f, -32f * Player.gravDir);
    }

    public void ApplyShotVisuals(Vector2 camPos, Vector2 targetPos)
    {
        BeamTarget = targetPos;
        BeamTimer = BeamDuration;
        SnapDelay = SnapDelayTicks;

        if (!Main.dedServ)
            SoundEngine.PlaySound(SoundID.Camera with { Pitch = 0.25f, Volume = 0.75f }, camPos);
    }

    private static void SendShotPacket(
        Mod mod,
        byte playerWhoAmI,
        Vector2 camPos,
        Vector2 targetPos,
        short targetIdentity,
        short targetOwner,
        byte charges,
        float cooldownTimer,
        int ignoreClient = -1)
    {
        ModPacket packet = mod.GetPacket();
        packet.Write(ShotPacketId);
        packet.Write(playerWhoAmI);
        packet.WriteVector2(camPos);
        packet.WriteVector2(targetPos);
        packet.Write(targetIdentity);
        packet.Write(targetOwner);
        packet.Write(charges);
        packet.Write(cooldownTimer);
        packet.Send(-1, ignoreClient);
    }

    public static void HandleShotPacket(Mod mod, BinaryReader reader, int whoAmI)
    {
        byte playerWhoAmI = reader.ReadByte();
        Vector2 camPos = reader.ReadVector2();
        Vector2 targetPos = reader.ReadVector2();
        short targetIdentity = reader.ReadInt16();
        short targetOwner = reader.ReadInt16();
        byte charges = reader.ReadByte();
        float cooldownTimer = reader.ReadSingle();

        if (Main.netMode == NetmodeID.Server)
            playerWhoAmI = (byte)whoAmI;

        if (playerWhoAmI >= Main.maxPlayers)
            return;

        Player owner = Main.player[playerWhoAmI];
        if (!owner.active)
            return;

        FlockCameraPlayer modPlayer = owner.GetModPlayer<FlockCameraPlayer>();
        modPlayer.Charges = charges;
        modPlayer.CooldownTimer = cooldownTimer;

        if (Main.netMode == NetmodeID.Server)
        {
            foreach (Projectile proj in Main.ActiveProjectiles)
            {
                if (proj.hostile && proj.identity == targetIdentity && proj.owner == targetOwner)
                {
                    proj.Kill();
                    NetMessage.SendData(MessageID.KillProjectile, -1, -1, null, proj.identity, proj.owner);
                    break;
                }
            }

            SendShotPacket(mod, playerWhoAmI, camPos, targetPos, targetIdentity, targetOwner, charges, cooldownTimer, whoAmI);
        }
        else if (playerWhoAmI != Main.myPlayer)
        {
            modPlayer.ApplyShotVisuals(camPos, targetPos);
        }
    }

    public override void PostUpdate()
    {
        UpdateCam();

        if (SnapDelay > 0)
            SnapDelay--;

        if (BeamTimer > 0)
            BeamTimer--;

        if (Charges <= 0)
        {
            if (CooldownTimer > 0f)
            {
                int nearbyCount = CountNearbyHostiles();
                float drainRate = MathF.Min(MaxCooldownSpeed, 1f + nearbyCount * CooldownSpeedPerProjectile);
                CooldownTimer -= drainRate;
            }

            if (CooldownTimer <= 0f)
            {
                CooldownTimer = 0f;
                Charges = MaxCharges;

                if (HasFlockCamera && !Main.dedServ && Player.whoAmI == Main.myPlayer)
                    SoundEngine.PlaySound(SoundID.Camera with { Pitch = 0.65f, Volume = 0.35f }, GetCameraWorldPos());
            }
        }

        if (!Main.dedServ)
        {
            bool onCooldown = IsOnCooldown;
            ShakeOffset = onCooldown ? Main.rand.NextVector2Circular(1.8f, 1.8f) : Vector2.Zero;

            HaloFlashBlend = BeamTimer > 0
                ? MathHelper.Lerp(HaloFlashBlend, 1f, 0.35f)
                : MathHelper.Lerp(HaloFlashBlend, 0f, 0.14f);
            if (HaloFlashBlend < 0.005f)
                HaloFlashBlend = 0f;

            CooldownBlend = onCooldown
                ? MathHelper.Lerp(CooldownBlend, 1f, 0.15f)
                : MathHelper.Lerp(CooldownBlend, 0f, 0.15f);
            if (CooldownBlend < 0.005f)
                CooldownBlend = 0f;
        }

        if (Player.whoAmI != Main.myPlayer || !HasFlockCamera || Charges <= 0 || SnapDelay > 0)
            return;

        Vector2 camPos = GetCameraWorldPos();
        Projectile target = FindThreat(camPos);
        if (target == null)
            return;

        Charges--;
        if (Charges <= 0)
            CooldownTimer = CooldownTicks;

        Vector2 targetPos = target.Center;
        short targetIdentity = (short)target.identity;
        short targetOwner = (short)target.owner;

        ApplyShotVisuals(camPos, targetPos);
        target.Kill();

        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            SendShotPacket(Mod, (byte)Player.whoAmI, camPos, targetPos, targetIdentity, targetOwner, (byte)Charges, CooldownTimer);
        }
    }

    private bool IsValidHostileProjectile(Projectile proj)
    {
        if (!proj.hostile || proj.damage <= 0 || proj.timeLeft <= 2 || ProjectileLoader.CanDamage(proj) == false)
            return false;

        if (proj.width >= MaxProjectileSize || proj.height >= MaxProjectileSize)
            return false;

        if (proj.aiStyle is ProjAIStyleID.Beam or ProjAIStyleID.HeldProjectile)
            return false;

        if (ProjectileID.Sets.DrawScreenCheckFluff[proj.type] > 480)
            return false;

        return true;
    }

    private int CountNearbyHostiles()
    {
        int count = 0;
        float scanRangeSq = ScanRange * ScanRange;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (!IsValidHostileProjectile(proj))
                continue;

            if (Vector2.DistanceSquared(Player.Center, proj.Center) <= scanRangeSq)
                count++;
        }

        return count;
    }

    private Projectile FindThreat(Vector2 camPos)
    {
        Projectile best = null;
        float bestDistSq = DetectRange * DetectRange;

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (!IsValidHostileProjectile(proj))
                continue;

            float distSq = Vector2.DistanceSquared(Player.Center, proj.Center);
            if (distSq >= bestDistSq)
                continue;

            if (proj.tileCollide && !Collision.CanHitLine(camPos, 4, 4, proj.Center, 4, 4))
                continue;

            bestDistSq = distSq;
            best = proj;
        }

        return best;
    }
}

public class FlockCameraDrawLayer : PlayerDrawLayer
{
    public static readonly Asset<Texture2D> camTexture = ModContent.Request<Texture2D>("HendecamMod/Content/Items/Accessories/JerryRiggedFlockCamera_Camera");
    public static readonly Asset<Texture2D> beamTexture = ModContent.Request<Texture2D>("HendecamMod/Content/Projectiles/Enemies/ApacheBoss/DartshipTelegraph");
    public static readonly Asset<Texture2D> glowBallTexture = ModContent.Request<Texture2D>("HendecamMod/Assets/Textures/Misc/GlowBall");

    public override Position GetDefaultPosition() => new BeforeParent(PlayerDrawLayers.BackAcc);

    public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        if (player.dead || player.invis || drawInfo.shadow != 0f)
            return false;

        int backSlot = EquipLoader.GetEquipSlot(Mod, nameof(JerryRiggedFlockCamera), EquipType.Back);
        return player.back == backSlot;
    }

    protected override void Draw(ref PlayerDrawSet drawInfo)
    {
        Player player = drawInfo.drawPlayer;
        FlockCameraPlayer modPlayer = player.GetModPlayer<FlockCameraPlayer>();
        float grav = player.gravDir;

        float cameraOffsetX = 18f;
        float cameraOffsetY = 32f;
        float poleBaseOffsetY = 14f;
        float lensOffsetX = 6f;
        float lensOffsetY = 2f;
        float cameraScale = 0.65f;
        float glowBallOffsetX = 10f;
        float glowBallOffsetY = 2f;

        int frameIndex = player.bodyFrame.Height > 0
            ? Math.Clamp(player.bodyFrame.Y / player.bodyFrame.Height, 0, Main.OffsetsPlayerHeadgear.Length - 1)
            : 0;
        Vector2 bob = Main.OffsetsPlayerHeadgear[frameIndex] * new Vector2(1f, grav);

        Vector2 centerScreen = new Vector2(
            (int)(drawInfo.Position.X - Main.screenPosition.X + player.width * 0.5f),
            (int)(drawInfo.Position.Y - Main.screenPosition.Y + player.height * 0.5f)
        ) + player.bodyPosition + bob;

        Vector2 shake = modPlayer.ShakeOffset;
        float cooldownBlend = modPlayer.CooldownBlend;
        float haloFlashBlend = modPlayer.HaloFlashBlend;
        float slowPulse = 0.5f + 0.5f * MathF.Sin(Main.GlobalTimeWrappedHourly * 2f);

        Color darkRedAdditive = new(255, 15, 20, 80);
        Color darkRedSolid = new(140, 15, 20);

        Texture2D glowBall = glowBallTexture.Value;
        Vector2 glowPos = centerScreen + new Vector2(-player.direction * glowBallOffsetX, glowBallOffsetY * grav);
        Vector2 glowScale = new Vector2(0.35f, 0.5f) * MathHelper.Lerp(0.85f, 1.15f, slowPulse);
        Color glowColor = Color.Lerp(new Color(50, 255, 65, 0), darkRedAdditive, cooldownBlend) * MathHelper.Lerp(0.4f, 0.65f, slowPulse);

        drawInfo.DrawDataCache.Add(new DrawData(
            glowBall,
            glowPos,
            null,
            glowColor,
            0f,
            glowBall.Size() * 0.5f,
            glowScale,
            SpriteEffects.None,
            0
        ));

        float mountX = -player.direction * cameraOffsetX;
        Vector2 packTop = centerScreen + new Vector2(mountX, -poleBaseOffsetY * grav);
        Vector2 camPos = centerScreen + new Vector2(mountX, -cameraOffsetY * grav) + shake;

        Texture2D pixel = TextureAssets.MagicPixel.Value;
        Rectangle pixelRect = new(0, 0, 1, 1);

        Vector2 poleVec = camPos - packTop;
        float poleLen = poleVec.Length();
        if (poleLen > 1f)
        {
            Color poleTint = Color.Lerp(new Color(50, 255, 65), darkRedSolid, cooldownBlend);
            DrawData poleData = new(
                pixel,
                packTop,
                pixelRect,
                drawInfo.colorArmorBody.MultiplyRGB(poleTint),
                poleVec.ToRotation(),
                new Vector2(0f, 0.5f),
                new Vector2(poleLen, 4f),
                SpriteEffects.None,
                0
            )
            {
                shader = drawInfo.cBack
            };
            drawInfo.DrawDataCache.Add(poleData);
        }

        Vector2 targetScreen = modPlayer.BeamTarget - Main.screenPosition;
        Vector2 aimDiff = targetScreen - camPos;
        bool snapping = modPlayer.BeamTimer > 0 && aimDiff.LengthSquared() > 1f;

        float camRot = 0f;
        float lookAngle;
        SpriteEffects camFx;
        Vector2 lensPos;

        if (snapping)
        {
            camRot = aimDiff.ToRotation();
            lookAngle = camRot;
            bool flipV = (MathF.Cos(camRot) < 0f) ^ (grav < 0f);
            camFx = flipV ? SpriteEffects.FlipVertically : SpriteEffects.None;
            lensPos = camPos + new Vector2(lensOffsetX, flipV ? -lensOffsetY : lensOffsetY).RotatedBy(camRot);
        }
        else
        {
            lookAngle = player.direction == 1 ? 0f : MathHelper.Pi;
            camFx = (player.direction == -1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None)
                | (grav < 0f ? SpriteEffects.FlipVertically : SpriteEffects.None);
            lensPos = camPos + new Vector2(player.direction * lensOffsetX, grav * lensOffsetY);
        }

        Vector2 beamDiff = targetScreen - lensPos;
        float beamLen = beamDiff.Length();
        float beamRot = beamLen > 1f ? beamDiff.ToRotation() : lookAngle;
        float progress = modPlayer.BeamTimer / (float)Math.Max(1, modPlayer.BeamDuration);

        Texture2D halo = TextureAssets.Extra[ExtrasID.PortalGateHalo2].Value;
        Vector2 haloOrigin = new(halo.Width * 0.5f, halo.Height * 0.57f);
        Vector2 haloScale = new(0.2f, MathHelper.Lerp(0.75f, 1f, slowPulse));
        Color haloBaseColor = Color.Lerp(new Color(65, 255, 80, 0), darkRedAdditive, cooldownBlend);
        Color haloColor = Color.Lerp(haloBaseColor, new Color(255, 255, 255, 0), haloFlashBlend) * 0.75f;
        float haloRot = (snapping ? beamRot : lookAngle) + MathHelper.PiOver2;

        drawInfo.DrawDataCache.Add(new DrawData(halo, lensPos, null, haloColor, haloRot, haloOrigin, haloScale, SpriteEffects.None, 0));

        Texture2D cam = camTexture.Value;
        DrawData camData = new(
            cam,
            camPos,
            null,
            drawInfo.colorArmorBody,
            camRot,
            cam.Size() * 0.5f,
            cameraScale,
            camFx,
            0
        )
        {
            shader = drawInfo.cBack
        };
        drawInfo.DrawDataCache.Add(camData);

        if (snapping)
        {
            if (beamLen > 1f)
            {
                Texture2D beam = beamTexture.Value;
                Vector2 midpoint = lensPos + beamDiff * 0.5f;
                Rectangle beamSrc = beam.Bounds;
                int thickness = Math.Max(2, (int)(8f * progress));
                Rectangle beamDest = new((int)midpoint.X, (int)midpoint.Y, (int)beamLen, thickness);
                Color beamColor = new Color(50, 255, 65, 0) * progress;

                drawInfo.DrawDataCache.Add(new DrawData(
                    beam,
                    beamDest,
                    beamSrc,
                    beamColor,
                    beamRot,
                    beamSrc.Size() * 0.5f,
                    SpriteEffects.None,
                    0
                ));
            }

            Texture2D tear = TextureAssets.Extra[ExtrasID.SharpTears].Value;
            Vector2 tearOrigin = tear.Size() * 0.5f;
            Vector2 flareScale = new Vector2(0.14f, 0.42f) * progress;
            Vector2 endFlareScale = new Vector2(0.18f, 0.52f) * progress;
            Color flareColor = new Color(130, 255, 110, 0) * progress;
            Color endFlareColor = new Color(165, 255, 145, 0) * progress;

            drawInfo.DrawDataCache.Add(new DrawData(tear, lensPos, null, flareColor, beamRot + MathHelper.PiOver4, tearOrigin, flareScale, SpriteEffects.None, 0));
            drawInfo.DrawDataCache.Add(new DrawData(tear, lensPos, null, flareColor, beamRot - MathHelper.PiOver4, tearOrigin, flareScale, SpriteEffects.None, 0));

            drawInfo.DrawDataCache.Add(new DrawData(tear, targetScreen, null, endFlareColor, beamRot + MathHelper.PiOver4, tearOrigin, endFlareScale, SpriteEffects.None, 0));
            drawInfo.DrawDataCache.Add(new DrawData(tear, targetScreen, null, endFlareColor, beamRot - MathHelper.PiOver4, tearOrigin, endFlareScale, SpriteEffects.None, 0));
        }
    }
}