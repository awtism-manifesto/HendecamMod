using HendecamMod.Content.Buffs.Mounts;
using HendecamMod.Content.NPCs.Bosses.ApacheBoss;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace HendecamMod.Content.Items.Mounts
{
    public class ApacheMount : ModMount
    {
        public static readonly Asset<Texture2D> FrontGunTexture = ModContent.Request<Texture2D>("HendecamMod/Content/Items/Mounts/ApacheMount_FrontGun");
        public static readonly Asset<Texture2D> BodyGunTexture = ModContent.Request<Texture2D>("HendecamMod/Content/Items/Mounts/ApacheMount_BodyGun");
        public static readonly Asset<Texture2D> TopGunTexture = ModContent.Request<Texture2D>("HendecamMod/Content/Items/Mounts/ApacheMount_TopGun");

        private static MiscShaderData rotorShader;
        private static readonly VertexStrip rotorStrip = new();

        public override void SetStaticDefaults()
        {
            MountData.spawnDust = DustID.Smoke;
            MountData.spawnDustNoGravity = true;
            MountData.buff = ModContent.BuffType<ApacheMountBuff>();

            MountData.runSpeed = 10f;
            MountData.dashSpeed = 12f;
            MountData.acceleration = 0.25f;

            MountData.fallDamage = 0f;
            MountData.fatigueMax = int.MaxValue;
            MountData.flightTimeMax = int.MaxValue;
            MountData.jumpSpeed = 6f;
            MountData.blockExtraJumps = true;
            MountData.usesHover = true;

            MountData.totalFrames = 1;
            MountData.heightBoost = 28;
            MountData.playerYOffsets = [18];
            MountData.playerHeadOffset = 28;
            MountData.bodyFrame = 3;
            MountData.xOffset = 0;
            MountData.yOffset = 4;

            MountData.standingFrameCount = 1;
            MountData.standingFrameDelay = 12;
            MountData.standingFrameStart = 0;
            MountData.runningFrameCount = 1;
            MountData.runningFrameDelay = 12;
            MountData.runningFrameStart = 0;
            MountData.flyingFrameCount = 1;
            MountData.flyingFrameDelay = 12;
            MountData.flyingFrameStart = 0;
            MountData.inAirFrameCount = 1;
            MountData.inAirFrameDelay = 12;
            MountData.inAirFrameStart = 0;
            MountData.idleFrameCount = 1;
            MountData.idleFrameDelay = 12;
            MountData.idleFrameStart = 0;
            MountData.idleFrameLoop = true;
            MountData.swimFrameCount = 1;
            MountData.swimFrameDelay = 12;
            MountData.swimFrameStart = 0;

            if (!Main.dedServ)
            {
                MountData.textureWidth = MountData.backTexture.Width();
                MountData.textureHeight = MountData.backTexture.Height();
            }
        }

        public override void SetMount(Player player, ref bool skipDust)
        {
            player.GetModPlayer<ApacheMountPlayer>().OnMountStart();
        }

        public override void Dismount(Player player, ref bool skipDust)
        {
            player.GetModPlayer<ApacheMountPlayer>().OnMountEnd();
        }

        public override bool Draw(
            List<DrawData> playerDrawData,
            int drawType,
            Player drawPlayer,
            ref Texture2D texture,
            ref Texture2D glowTexture,
            ref Vector2 drawPosition,
            ref Rectangle frame,
            ref Color drawColor,
            ref Color glowColor,
            ref float rotation,
            ref SpriteEffects spriteEffects,
            ref Vector2 drawOrigin,
            ref float drawScale,
            float shadow)
        {
            ApacheMountPlayer mp = drawPlayer.GetModPlayer<ApacheMountPlayer>();
            Vector2 screenOffset = Main.screenPosition - new Vector2(0f, drawPlayer.gfxOffY);

            if (mp.BodyPos == Vector2.Zero)
                mp.UpdateKinematics(updateTrails: false);

            if (drawType == 0)
            {
                mp.CachedDrawColor = drawColor;
                mp.CachedDrawScale = drawScale;
                mp.CachedBackTexture = MountData.backTexture.Value;
                mp.CachedFrontTexture = MountData.frontTexture.Value;

                if (shadow == 0f && !Main.gameMenu)
                    DrawRotors(mp, screenOffset);

                SpriteEffects staticEffects = mp.Facing == -1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

                Texture2D frontGunTex = FrontGunTexture.Value;
                Rectangle frontGunRect = frontGunTex.Frame(1, 3, 0, 0);
                Vector2 frontGunOrigin = new(mp.Facing == -1 ? frontGunRect.Width * 0.8f : frontGunRect.Width * 0.2f, frontGunRect.Height / 2f);

                playerDrawData.Add(new DrawData(
                    frontGunTex,
                    mp.LocalFrontGunPivot - screenOffset,
                    frontGunRect,
                    drawColor,
                    0f,
                    frontGunOrigin,
                    drawScale,
                    staticEffects,
                    0
                ));

                Texture2D backTex = MountData.backTexture.Value;
                Rectangle backRect = backTex.Frame(1, 1, 0, 0);
                playerDrawData.Add(new DrawData(
                    backTex,
                    mp.LocalBodyPos - screenOffset,
                    backRect,
                    drawColor,
                    0f,
                    backRect.Size() / 2f,
                    drawScale,
                    staticEffects,
                    0
                ));

                return false;
            }

            return false;
        }

        internal static void AddFrontDrawData(List<DrawData> playerDrawData, Player drawPlayer, ApacheMountPlayer mp)
        {
            if (mp.CachedFrontTexture == null)
                return;

            Vector2 screenOffset = Main.screenPosition - new Vector2(0f, drawPlayer.gfxOffY);
            Color drawColor = mp.CachedDrawColor;
            float drawScale = mp.CachedDrawScale > 0f ? mp.CachedDrawScale : 1f;
            SpriteEffects staticEffects = mp.Facing == -1 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;

            Texture2D frontTex = mp.CachedFrontTexture;
            Rectangle frontRect = frontTex.Frame(1, 1, 0, 0);
            playerDrawData.Add(new DrawData(
                frontTex,
                mp.LocalBodyPos - screenOffset,
                frontRect,
                drawColor,
                0f,
                frontRect.Size() / 2f,
                drawScale,
                staticEffects,
                0
            ));

            Texture2D bodyGunTex = BodyGunTexture.Value;
            Rectangle bodyGunRect = bodyGunTex.Frame(1, 3, 0, mp.BodyGunFrame % 3);
            Vector2 bodyGunOrigin = new(bodyGunRect.Width * 0.55f, bodyGunRect.Height / 2f);
            SpriteEffects bodyGunEffects = MathF.Cos(mp.BodyGunRotation) >= 0f ? SpriteEffects.None : SpriteEffects.FlipVertically;

            playerDrawData.Add(new DrawData(
                bodyGunTex,
                mp.LocalBodyGunPivot - screenOffset,
                bodyGunRect,
                drawColor,
                mp.BodyGunRotation - mp.BodyRotation,
                bodyGunOrigin,
                drawScale,
                bodyGunEffects,
                0
            ));

            AddMuzzleFlashDrawData(playerDrawData, mp.LocalBodyGunMuzzlePos, mp.BodyGunRotation + MathHelper.Pi - mp.BodyRotation, mp.BodyGunMuzzleGlow, 1.05f * drawScale, drawPlayer.velocity, screenOffset);

            Texture2D topGunTex = TopGunTexture.Value;
            Rectangle topGunRect = topGunTex.Frame(1, 3, 0, mp.TopGunFrame % 3);
            Vector2 topGunOrigin = new(topGunRect.Width * 0.65f, topGunRect.Height / 2f);
            SpriteEffects topGunEffects = MathF.Cos(mp.TopGunRotation) >= 0f ? SpriteEffects.None : SpriteEffects.FlipVertically;

            playerDrawData.Add(new DrawData(
                topGunTex,
                mp.LocalTopGunPivot - screenOffset,
                topGunRect,
                drawColor,
                mp.TopGunRotation - mp.BodyRotation,
                topGunOrigin,
                drawScale,
                topGunEffects,
                0
            ));

            AddMuzzleFlashDrawData(playerDrawData, mp.LocalTopGunMuzzlePos, mp.TopGunRotation + MathHelper.Pi - mp.BodyRotation, mp.TopGunMuzzleGlow, 1.15f * drawScale, drawPlayer.velocity, screenOffset);
        }

        private static void DrawRotors(ApacheMountPlayer mp, Vector2 screenOffset)
        {
            if (mp.RotorTrailPos == null || mp.TailRotorTrailPos == null)
                return;

            rotorShader ??= new MiscShaderData(Main.VertexPixelShaderRef, "MagicMissile")
                .UseProjectionMatrix(true)
                .UseImage0("Images/Extra_" + 201)
                .UseImage1("Images/Extra_" + 193)
                .UseImage2("Images/Extra_" + 252)
                .UseSaturation(-2.8f)
                .UseOpacity(2f);

            GraphicsDevice gd = Main.graphics.GraphicsDevice;
            RasterizerState previousRasterizer = gd.RasterizerState;
            gd.RasterizerState = RasterizerState.CullNone;

            rotorShader.Apply(null);

            for (int b = 0; b < ApacheMountPlayer.RotorBladeCount; b++)
            {
                mp.CurrentDrawingBlade = b;
                rotorStrip.PrepareStrip(
                    mp.RotorTrailPos[b],
                    mp.RotorTrailRot[b],
                    mp.MainRotorStripColors,
                    mp.MainRotorStripWidth,
                    -screenOffset,
                    ApacheMountPlayer.RotorTrailLength,
                    true
                );
                rotorStrip.DrawTrail();
            }

            for (int b = 0; b < ApacheMountPlayer.RotorBladeCount - 1; b += 2)
            {
                mp.CurrentDrawingBlade = b;
                rotorStrip.PrepareStrip(
                    mp.TailRotorTrailPos[b],
                    mp.TailRotorTrailRot[b],
                    mp.TailRotorStripColors,
                    mp.TailRotorStripWidth,
                    -screenOffset,
                    ApacheMountPlayer.RotorTrailLength,
                    true
                );
                rotorStrip.DrawTrail();
            }

            Main.pixelShader.CurrentTechnique.Passes[0].Apply();
            gd.RasterizerState = previousRasterizer;
        }

        private static void AddMuzzleFlashDrawData(
            List<DrawData> playerDrawData,
            Vector2 muzzleWorldPos,
            float shootAngle,
            float glowValue,
            float baseScale,
            Vector2 velocity,
            Vector2 screenOffset)
        {
            if (glowValue <= 0f)
                return;

            float animProgress = 1f - glowValue;
            float scaleMult = animProgress < 0.2f ? animProgress / 0.2f : (1f - animProgress) / 0.8f;
            scaleMult = MathF.Sin(scaleMult * MathHelper.PiOver2);

            Texture2D tex = ApacheElfShip.muzzleTexture.Value;
            Vector2 flashOrigin = new(tex.Width / 2f, tex.Height);
            Vector2 stretch = new(1f, 1f + velocity.Length() * 0.04f);

            playerDrawData.Add(new DrawData(
                tex,
                muzzleWorldPos - screenOffset,
                null,
                new Color(255, 255, 255, 40),
                shootAngle + MathHelper.PiOver2,
                flashOrigin,
                stretch * (baseScale * scaleMult),
                SpriteEffects.None,
                0
            ));
        }
    }

    public class ApacheMountFrontLayer : PlayerDrawLayer
    {
        public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.MountFront);

        public override bool GetDefaultVisibility(PlayerDrawSet drawInfo)
        {
            return drawInfo.shadow == 0f
                && !drawInfo.drawPlayer.dead
                && drawInfo.drawPlayer.GetModPlayer<ApacheMountPlayer>().IsRidingApache;
        }

        protected override void Draw(ref PlayerDrawSet drawInfo)
        {
            ApacheMountPlayer mp = drawInfo.drawPlayer.GetModPlayer<ApacheMountPlayer>();
            ApacheMount.AddFrontDrawData(drawInfo.DrawDataCache, drawInfo.drawPlayer, mp);
        }
    }
}