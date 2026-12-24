using HendecamMod.DetoursIL;
using Microsoft.Xna.Framework.Graphics;
using System.Collections.Generic;
using Terraria.GameContent;
using Terraria.UI;

namespace HendecamMod.Common.Systems;

public class SkyLightSystem : ModSystem
{
    public static float SunLightUpStrength = 0.28f;
    public static float SunFlashbangLevel = 0.6f;//1 is white
    public static float SunWorldLightStrength = 0.65f;

    private float darkness;
    private float sunGlare;

    public override void OnWorldUnload()
    {
        darkness = 0f;
        sunGlare = 0f;
    }

    public override void ModifySunLightColor(ref Color tileColor, ref Color backgroundColor)
    {
        darkness = MathHelper.Lerp(darkness, SkySunMoonDetour.GetMoonLightLoss(), 0.14f);
        sunGlare = MathHelper.Lerp(sunGlare, SkySunMoonDetour.GetSunBrightness(), 0.2f);

        if (darkness > 0.005f)
        {
            float tileMult = MathHelper.Lerp(1f, 0.08f, darkness);
            float bgMult = MathHelper.Lerp(1f, 0.14f, darkness);

            tileColor = new Color((int)(tileColor.R * tileMult), (int)(tileColor.G * tileMult), (int)(tileColor.B * tileMult), tileColor.A);
            backgroundColor = new Color((int)(backgroundColor.R * bgMult), (int)(backgroundColor.G * bgMult), (int)(backgroundColor.B * bgMult), backgroundColor.A);
        }
        else
        {
            darkness = 0f;
        }

        if (sunGlare > 0.005f)
        {
            float flashT = SunFlashbangLevel >= 1f ? 0f : Utils.GetLerpValue(SunFlashbangLevel, 1f, SunLightUpStrength, true);
            float worldPower = MathHelper.Lerp(SunWorldLightStrength, MathF.Max(SunWorldLightStrength, 1.15f), flashT);
            float lift = MathHelper.Clamp(sunGlare * worldPower, 0f, 1f);

            tileColor = Color.Lerp(tileColor, new Color(255, 248, 225), lift);
            backgroundColor = Color.Lerp(backgroundColor, new Color(255, 244, 210), lift);
        }
        else
        {
            sunGlare = 0f;
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (SunLightUpStrength <= 0.005f || sunGlare <= 0.005f || Main.gameMenu)
            return;

        int index = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Entity Health Bars"));
        if (index == -1)
            index = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
        if (index == -1)
            return;

        layers.Insert(index, new LegacyGameInterfaceLayer(
            "HendecamMod: SunGlare",
            delegate
            {
                Texture2D pixel = TextureAssets.MagicPixel.Value;
                Rectangle screen = new(0, 0, Main.screenWidth, Main.screenHeight);

                float washAlpha = MathHelper.Clamp(sunGlare * SunLightUpStrength * 0.9f, 0f, 0.9f);
                Main.spriteBatch.Draw(pixel, screen, new Color(255, 224, 140, 0) * washAlpha);

                float flashT = SunFlashbangLevel >= 1f ? 0f : Utils.GetLerpValue(SunFlashbangLevel, 1f, SunLightUpStrength, true);
                if (flashT > 0f)
                {
                    float whiteOut = MathF.Pow(sunGlare, 1.65f) * flashT * 0.82f;
                    Main.spriteBatch.Draw(pixel, screen, new Color(255, 250, 232) * whiteOut);
                }

                return true;
            },
            InterfaceScaleType.None
        ));
    }
}