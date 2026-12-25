using HendecamMod.Common.Utilities;
using HendecamMod.Content.Buffs;
using HendecamMod.Content.Dusts;
using HendecamMod.Content.Global;
using HendecamMod.Content.Items.Accessories;
using HendecamMod.Networking;
using HendecamMod.Networking.Packets;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Common.Systems.Players;

public partial class HendecamPlayer
{

    public float lastSlotsMinion = 0;

    private void ApplyBuffImmunities(int[] buffs)
    {
        for (int i = 0; i < buffs.Length; i++)
            Player.buffImmune[buffs[i]] = true;
    }

    private void ClearBuffList(int[] buffs)
    {
        for (int i = 0; i < buffs.Length; i++)
            Player.ClearBuff(buffs[i]);
    }

    public override void UpdateBadLifeRegen()
    {
        int totalDoT = 0;
        if (Rad) totalDoT += 16;
        if (Rad2) totalDoT += 30;
        if (Rad3) totalDoT += 48;
        if (Ligma) totalDoT += 1500;
        if (MoonBurnt) totalDoT += 222;
        if (lifeRegenDebuff) totalDoT += 16;
        if (Scald) totalDoT += 15;

        if (totalDoT > 0)
        {
            if (Player.lifeRegen > 0)
                Player.lifeRegen = 0;
            Player.lifeRegenTime = 0;
            Player.lifeRegen -= totalDoT;
        }
    }

    public override void PreUpdate()
    {
        if (hasVertigo)
        {
            Player.wingTime = 0;
            Player.wingTimeMax = 0;
        }
        UpdateMouse();
        var config = ModContent.GetInstance<HendecamExperimentalConfig>();
        if (config.DeathEnabled && Main.rand.NextBool(config.DeathChance * 60))
        {
            Player.AddBuff(ModContent.BuffType<OtherworldPoisoning>(), 120);
        }
    }

    public override void UpdateEquips()
    {
        if (isCamo)
        {
            Player.GetAttackSpeed(DamageClass.Generic) += 0.05f;
            Player.GetCritChance(DamageClass.Generic) += 10;
            Player.aggro -= 500;
        }

        if (nastyPatty)
        {
            for (int i = 1; i < BuffID.Count; i++)
            {
                if (!Main.debuff[i] || Main.vanityPet[i] || Main.lightPet[i] || BuffID.Sets.BasicMountData[i] != null)
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }
            Player.maxMinions = 0;

            if (Player.mount.Active)
                Player.mount.Dismount(Player);
        }
        if (lunchly)
        {
            junkFood = true;
            moldyCheese = true;
            ceaseDesist = true;
        }
        if (junkFood)
        {
            schoolFood = true;
            slashedJacket = true;
            hateMail = true;
            nostalgicDiamond = true;
        }
        if (moldyCheese)
        {
            schoolFood = true;
            slashedJacket = true;
        }
        if (ceaseDesist)
        {
            hateMail = true;
            nostalgicDiamond = true;
            disenchanter = true;
        }
        if (schoolFood)
        {
            prisonFood = true;
            dustyMedal = true;
        }
        if (prisonFood)
        {
            dietSchedule = true;
            ankleMonitor = true;
        }
        if (dustyMedal)
        {
            oldOnesGlasses = true;
            emptyFishingBucket = true;
        }
        if (slashedJacket)
        {
            burntPan = true;
            tornFilter = true;
        }
        if (burntPan)
        {
            hotWax = true;
            pacifistsMark = true;
        }
        if (tornFilter)
        {
            brokenMouse = true;
            gasMask = true;
        }
        if (hateMail)
        {
            expiredFood = true;
            nintendoPatent = true;
        }
        if (expiredFood)
        {
            petaAutograph = true;
            tornSaddle = true;
        }
        if (petaAutograph)
        {
            poachersContract = true;
            killShelterPermit = true;
        }
        if (disenchanter)
        {
            alphaChecklist = true;
            leadPlating = true;
            grindstone = true;
        }
        if (alphaChecklist)
        {
            ApplyBuffImmunities(AccessoryBuffs);
        }
        if (ankleMonitor)
        {
            ApplyBuffImmunities(ExplorationBuffs);
        }
        if (brokenMouse)
        {
            ApplyBuffImmunities(StationBuffs);
        }
        if (gasMask)
        {
            ApplyBuffImmunities(ArenaBuffs);
        }
        if (hotWax)
        {
            for (int i = 1; i < Player.buffType.Length; i++)
            {
                if (BuffID.Sets.IsAFlaskBuff[i])
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }
        }
        if (killShelterPermit)
        {
            for (int i = 1; i < BuffID.Count; i++)
            {
                if (Main.vanityPet[i])
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }
        }
        if (leadPlating)
        {
            ApplyBuffImmunities(ArmorBuffs);
        }
        if (nostalgicDiamond)
        {
            for (int i = 1; i < BuffID.Count; i++)
            {
                if (BuffID.Sets.BasicMountData[i] != null)
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }

            if (Player.mount.Active && Player.mount.Cart)
                Player.mount.Dismount(Player);
        }
        if (oldOnesGlasses)
        {
            ApplyBuffImmunities(BuldingBuffs);
        }
        if (pacifistsMark)
        {
            ApplyBuffImmunities(CombatBuffs);
        }
        if (grindstone)
        {
            ApplyBuffImmunities(GrindstoneBuffs);
        }
        if (poachersContract)
        {
            for (int i = 1; i < BuffID.Count; i++)
            {
                if (Main.lightPet[i])
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }
        }
        if (nintendoPatent)
        {
            Player.maxMinions = 0;
        }
        if (dietSchedule)
        {
            ApplyBuffImmunities(FoodBuffs);
        }
        if (emptyFishingBucket)
        {
            ApplyBuffImmunities(FishingBuffs);
        }
        if (tornSaddle)
        {
            for (int i = 1; i < BuffID.Count; i++)
            {
                if (BuffID.Sets.BasicMountData[i] != null)
                {
                    Player.buffImmune[i] = true;
                    Player.ClearBuff(i);
                }
            }

            if (Player.mount.Active && !Player.mount.Cart)
                Player.mount.Dismount(Player);
        }
    }
    public override void PostUpdateRunSpeeds()
    {
        if (ultraBoosted)
        {
            return;
        }
    }
    public override void RefreshInfoAccessoriesFromTeamPlayers(Player otherPlayer)
    {
        if (otherPlayer.GetHCPlayer().showJokes)
        {
            showJokes = true;
        }
    }
    public override void PostUpdateEquips()
    {
        if (soulOfImmunity)
        {
            for (int i = 1; i < Player.buffType.Length; i++)
            {
                Player.buffImmune[i] = true;
                Player.ClearBuff(i);
            }
            if (Player.mount.Active)
                Player.mount.Dismount(Player);
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                if (Main.npc[i].active && !Main.npc[i].boss)
                {
                    Player.npcTypeNoAggro[Main.npc[i].type] = true;

                }
            }
        }
        if (ultraBoosted)
        {
            Player.maxTurrets += 4;
            Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += 20 / 100f;
            Player.runAcceleration *= 1.21f;
            Player.moveSpeed += 20 / 121f;
        }
        else
        {
            if (overClocked)
            {
                Player.maxTurrets += 2;
                Player.GetAttackSpeed(DamageClass.SummonMeleeSpeed) += 13 / 100f;
                Player.runAcceleration *= 1.12f;
                Player.moveSpeed += 13 / 112f;
            }
        }

        base.PostUpdateEquips();
    }

    public override void SyncPlayer(int toWho, int fromWho, bool newPlayer)
    {
        Vector2 offset = HasAimOffset
            ? AimOffset
            : (!Main.dedServ && Player.IsLocalPlayer()
                ? Main.MouseWorld - Player.MountedCenter
                : new Vector2(Player.direction * 32f, 0f));

        NetSystem.SendPacket(new MousePositionPacket(Player, offset, false, 0f, 0f), ignoreClient: fromWho, toClient: toWho);
    }

    public void ApplySyncedAim(Vector2 aimOffset, bool hasRecoil, float rFront, float rBack)
    {
        bool sideFlipped = HasAimOffset && (aimOffset.X < 0f) != (AimOffset.X < 0f);
        targetAimOffset = aimOffset;

        if (!HasAimOffset || sideFlipped || hasRecoil)
        {
            AimOffset = aimOffset;
            HasAimOffset = true;
        }

        if (hasRecoil)
        {
            recoilFront = rFront;
            recoilBack = rBack;
        }

        MousePosition = Player.MountedCenter + AimOffset;
    }

    public Vector2 GetAimDirection(Player player)
    {
        if (!Main.dedServ && player.IsLocalPlayer())
            return (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);

        if (HasAimOffset)
            return AimOffset.SafeNormalize(Vector2.UnitX * player.direction);

        if (MousePosition != Vector2.Zero)
            return (MousePosition - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);

        return Vector2.UnitX * player.direction;
    }

    public void UpdateMouse()
    {
        if (!Main.dedServ && Player.IsLocalPlayer())
        {
            MousePosition = Main.MouseWorld;
            AimOffset = MousePosition - Player.MountedCenter;
            HasAimOffset = true;
        }
        else if (HasAimOffset)
        {
            AimOffset = Vector2.Lerp(AimOffset, targetAimOffset, 0.45f);
            MousePosition = Player.MountedCenter + AimOffset;
        }
    }

    public override void PostUpdate()
    {
        if (!Main.dedServ && Player.IsLocalPlayer())
        {
            MousePosition = Main.MouseWorld;
            AimOffset = MousePosition - Player.MountedCenter;
            HasAimOffset = true;

            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                bool recoilSpiked = recoilFront > recoilFrontBase + 0.001f || recoilBack > recoilBackBase + 0.001f;
                float distSq = Vector2.DistanceSquared(AimOffset, lastSentAimOffset);
                float angleDiff = MathF.Abs(MathHelper.WrapAngle(AimOffset.ToRotation() - lastSentAimOffset.ToRotation()));
                bool sideFlipped = sentInitialAim && (AimOffset.X < 0f) != (lastSentAimOffset.X < 0f);
                bool aimChanged = distSq > 16f || angleDiff > 0.025f;

                if (mouseSyncTimer > 0)
                    mouseSyncTimer--;

                if (!sentInitialAim || recoilSpiked || sideFlipped || Player.ItemAnimationJustStarted || (aimChanged && mouseSyncTimer == 0))
                {
                    sentInitialAim = true;
                    lastSentAimOffset = AimOffset;
                    mouseSyncTimer = 2;
                    NetSystem.SendPacket(new MousePositionPacket(Player, AimOffset, recoilSpiked, recoilFront, recoilBack));
                }
            }
        }
        else if (HasAimOffset)
        {
            MousePosition = Player.MountedCenter + AimOffset;
        }

        if (FrontGunLayer.ShouldHoldGun(Player, Player.HeldItem))
        {
            FrontGunLayer.Hold(Player);
        }
    }

    public override void DrawEffects(PlayerDrawSet drawInfo, ref float r, ref float g, ref float b, ref float a, ref bool fullBright)
    {
        if (isCamo)
        {
            a = 128;
        }
        if (cubeWeed)
        {
            r = 0.2f;
            g = 0.72f;
            b = 0.1f;
        }
    }
    public override void PostUpdateMiscEffects()
    {
        lastSlotsMinion = Player.slotsMinions;//Needed to prevent weird useless explosions with the Slime Mines staff, shoutout to GabeHasWon
    }


    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (hotWax)
            target.AddBuff(BuffID.OnFire3, 600);
    }

    private void ApplyImbueDebuffs(NPC target)
    {
        if (FissionWeaponImbue) target.AddBuff(BuffType<RadPoisoning2>(), 60 * Main.rand.Next(3, 7));
        if (FusionWeaponImbue) target.AddBuff(BuffType<RadPoisoning3>(), 60 * Main.rand.Next(3, 7));
        if (radWeaponImbue) target.AddBuff(BuffType<RadPoisoning>(), 60 * Main.rand.Next(3, 7));
    }

    private void SpawnImbueDusts(Vector2 position, int width, int height)
    {
        if (FissionWeaponImbue && Main.rand.NextBool(5))
            Dust.NewDustDirect(position, width, height, DustType<PlutoniumDust>()).velocity *= 0.5f;
        if (FusionWeaponImbue && Main.rand.NextBool(5))
            Dust.NewDustDirect(position, width, height, DustType<AstatineDust>()).velocity *= 0.5f;
        if (radWeaponImbue && Main.rand.NextBool(5))
            Dust.NewDustDirect(position, width, height, DustType<UraniumDust>()).velocity *= 0.5f;
    }

    private static bool IsValidMeleeProj(Projectile proj) =>
        (proj.DamageType.CountsAsClass<MeleeDamageClass>() || ProjectileID.Sets.IsAWhip[proj.type]) && !proj.noEnchantments;

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (item.DamageType.CountsAsClass<MeleeDamageClass>())
            ApplyImbueDebuffs(target);
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (IsValidMeleeProj(proj))
            ApplyImbueDebuffs(target);
    }

    public override void MeleeEffects(Item item, Rectangle hitbox)
    {
        if (item.DamageType.CountsAsClass<MeleeDamageClass>() && !item.noMelee && !item.noUseGraphic)
            SpawnImbueDusts(hitbox.TopLeft(), hitbox.Width, hitbox.Height);
    }

    public override void EmitEnchantmentVisualsAt(Projectile projectile, Vector2 boxPosition, int boxWidth, int boxHeight)
    {
        if (IsValidMeleeProj(projectile))
            SpawnImbueDusts(boxPosition, boxWidth, boxHeight);
    }
}