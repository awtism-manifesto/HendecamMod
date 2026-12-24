using HendecamMod.Content.Projectiles;
using Microsoft.Xna.Framework.Graphics;
using Mono.Cecil;
using MonoMod.Cil;
using ReLogic.Content;
using Terraria.GameContent;

namespace HendecamMod.DetoursIL;

public class SkySunMoonDetour : DetourGroup
{
    public static Texture2D SkyMoonTex { get; private set; }
    public static Rectangle? SkyMoonRect { get; private set; }
    public static Vector2 SkyMoonPos { get; private set; }
    public static Vector2 SkyMoonScreenPos { get; private set; }
    public static Vector2 SkyMoonOrigin { get; private set; }
    public static float SkyMoonRot { get; private set; }
    public static float SkyMoonScale { get; private set; } = 1f;
    public static Color SkyMoonColor { get; private set; } = Color.White;

    public static Texture2D SkySunTex { get; private set; }
    public static Rectangle? SkySunRect { get; private set; }
    public static Vector2 SkySunPos { get; private set; }
    public static Vector2 SkySunScreenPos { get; private set; }
    public static Vector2 SkySunOrigin { get; private set; }
    public static float SkySunRot { get; private set; }
    public static float SkySunScale { get; private set; } = 1f;
    public static Color SkySunColor { get; private set; } = Color.White;

    private static uint moonCaptureTick;
    private static uint sunCaptureTick;

    public static bool HasLiveSkyMoon => !Main.dayTime && !Main.gameMenu && SkyMoonTex != null && Main.GameUpdateCount - moonCaptureTick <= 6u;
    public static bool HasLiveSkySun => Main.dayTime && !Main.gameMenu && SkySunTex != null && Main.GameUpdateCount - sunCaptureTick <= 6u;

    public override void Load()
    {
        if (Main.dedServ)
            return;

        On_Main.DrawSunAndMoon += ClearOffCycleCelestials;
        IL_Main.DrawSunAndMoon += CaptureAndHideCelestials;
    }

    public override void Unload()
    {
        SkyMoonTex = null;
        SkySunTex = null;
    }

    private static void ClearOffCycleCelestials(On_Main.orig_DrawSunAndMoon orig, Main self, Main.SceneArea sceneArea, Color moonColor, Color sunColor, float tempMushroomInfluence)
    {
        if (Main.gameMenu || Main.dayTime)
            SkyMoonTex = null;
        if (Main.gameMenu || !Main.dayTime)
            SkySunTex = null;

        orig(self, sceneArea, moonColor, sunColor, tempMushroomInfluence);
    }

    private static void CaptureAndHideCelestials(ILContext il)
    {
        try
        {
            var c = new ILCursor(il);
            bool patched = false;

            while (c.TryGotoNext(i => i.MatchCallvirt<SpriteBatch>("Draw")))
            {
                if (c.Next.Operand is not MethodReference method || method.Parameters.Count != 9)
                {
                    c.Index++;
                    continue;
                }

                string scaleType = method.Parameters[6].ParameterType.Name;

                if (scaleType == "Single")
                {
                    c.Remove();
                    c.EmitDelegate<Action<SpriteBatch, Texture2D, Vector2, Rectangle?, Color, float, Vector2, float, SpriteEffects, float>>((sb, tex, pos, rect, color, rot, origin, scale, fx, depth) =>
                    {
                        if (!Main.dayTime && IsMoonTex(tex))
                        {
                            CaptureMoon(tex, pos, rect, color, rot, origin, scale);
                            if (ShouldHideSkyMoon())
                                return;
                        }
                        else if (Main.dayTime && IsSunTex(tex))
                        {
                            CaptureSun(tex, pos, rect, color, rot, origin, scale);
                            if (ShouldHideSkySun())
                                return;
                        }

                        sb.Draw(tex, pos, rect, color, rot, origin, scale, fx, depth);
                    });
                    patched = true;
                }
                else if (scaleType == "Vector2")
                {
                    c.Remove();
                    c.EmitDelegate<Action<SpriteBatch, Texture2D, Vector2, Rectangle?, Color, float, Vector2, Vector2, SpriteEffects, float>>((sb, tex, pos, rect, color, rot, origin, scale, fx, depth) =>
                    {
                        if (!Main.dayTime && IsMoonTex(tex))
                        {
                            CaptureMoon(tex, pos, rect, color, rot, origin, scale.X);
                            if (ShouldHideSkyMoon())
                                return;
                        }
                        else if (Main.dayTime && IsSunTex(tex))
                        {
                            CaptureSun(tex, pos, rect, color, rot, origin, scale.X);
                            if (ShouldHideSkySun())
                                return;
                        }

                        sb.Draw(tex, pos, rect, color, rot, origin, scale, fx, depth);
                    });
                    patched = true;
                }
                else
                {
                    c.Index++;
                }
            }

            if (!patched)
                LogError("Couldn't find SpriteBatch.Draw calls in Main.DrawSunAndMoon");
        }
        catch
        {
            DumpIL(il);
        }
    }

    private static bool IsMoonTex(Texture2D tex)
    {
        if (tex == null)
            return false;
        if (TextureAssets.PumpkinMoon.IsLoaded && tex == TextureAssets.PumpkinMoon.Value)
            return true;
        if (TextureAssets.SnowMoon.IsLoaded && tex == TextureAssets.SnowMoon.Value)
            return true;

        for (int i = 0; i < TextureAssets.Moon.Length; i++)
        {
            if (TextureAssets.Moon[i].IsLoaded && tex == TextureAssets.Moon[i].Value)
                return true;
        }

        return false;
    }

    private static bool IsSunTex(Texture2D tex)
    {
        if (tex == null)
            return false;
        if (TextureAssets.Sun.IsLoaded && tex == TextureAssets.Sun.Value)
            return true;
        if (TextureAssets.Sun2.IsLoaded && tex == TextureAssets.Sun2.Value)
            return true;
        if (TextureAssets.Sun3.IsLoaded && tex == TextureAssets.Sun3.Value)
            return true;

        return false;
    }

    private static void CaptureMoon(Texture2D tex, Vector2 pos, Rectangle? rect, Color color, float rot, Vector2 origin, float scale)
    {
        SkyMoonTex = tex;
        SkyMoonRect = rect;
        SkyMoonPos = pos;
        SkyMoonScreenPos = Vector2.Transform(pos, Main.BackgroundViewMatrix.TransformationMatrix);
        SkyMoonOrigin = origin;
        SkyMoonColor = color;
        SkyMoonRot = rot;
        SkyMoonScale = scale;
        moonCaptureTick = Main.GameUpdateCount;
    }

    private static void CaptureSun(Texture2D tex, Vector2 pos, Rectangle? rect, Color color, float rot, Vector2 origin, float scale)
    {
        SkySunTex = tex;
        SkySunRect = rect;
        SkySunPos = pos;
        SkySunScreenPos = Vector2.Transform(pos, Main.BackgroundViewMatrix.TransformationMatrix);
        SkySunOrigin = origin;
        SkySunColor = color;
        SkySunRot = rot;
        SkySunScale = scale;
        sunCaptureTick = Main.GameUpdateCount;
    }

    public static Texture2D GetMoonFrames(out Rectangle phaseFrame, out Rectangle fullFrame, out Vector2 origin)
    {
        if (HasLiveSkyMoon)
        {
            Texture2D tex = SkyMoonTex;
            phaseFrame = SkyMoonRect ?? new Rectangle(0, 0, tex.Width, tex.Height);
            fullFrame = SkyMoonRect.HasValue
                ? new Rectangle(0, 0, tex.Width, SkyMoonRect.Value.Height)
                : phaseFrame;
            origin = SkyMoonOrigin;
            return tex;
        }

        bool specialMoon = Main.pumpkinMoon || Main.snowMoon;
        Asset<Texture2D> asset = Main.pumpkinMoon
            ? TextureAssets.PumpkinMoon
            : Main.snowMoon
                ? TextureAssets.SnowMoon
                : TextureAssets.Moon[Math.Clamp(Main.moonType, 0, TextureAssets.Moon.Length - 1)];

        if (!asset.IsLoaded)
            Main.Assets.Request<Texture2D>(asset.Name, AssetRequestMode.ImmediateLoad);

        Texture2D fallback = asset.Value;
        if (specialMoon || fallback.Height < 8)
        {
            phaseFrame = fullFrame = new Rectangle(0, 0, fallback.Width, fallback.Height);
            origin = fullFrame.Size() * 0.5f;
            return fallback;
        }

        int frameH = fallback.Height / 8;
        fullFrame = new Rectangle(0, 0, fallback.Width, frameH);
        phaseFrame = new Rectangle(0, Math.Clamp(Main.moonPhase, 0, 7) * frameH, fallback.Width, frameH);
        origin = fullFrame.Size() * 0.5f;
        return fallback;
    }

    public static Texture2D GetSunTexture(out Rectangle frame, out Vector2 origin)
    {
        if (HasLiveSkySun)
        {
            Texture2D tex = SkySunTex;
            frame = SkySunRect ?? new Rectangle(0, 0, tex.Width, tex.Height);
            origin = SkySunOrigin;
            return tex;
        }

        Asset<Texture2D> asset = Main.eclipse ? TextureAssets.Sun2 : TextureAssets.Sun;
        if (!asset.IsLoaded)
            Main.Assets.Request<Texture2D>(asset.Name, AssetRequestMode.ImmediateLoad);

        Texture2D fallback = asset.Value;
        frame = new Rectangle(0, 0, fallback.Width, fallback.Height);
        origin = frame.Size() * 0.5f;
        return fallback;
    }

    public static Color GetMoonDrawTint()
    {
        if (HasLiveSkyMoon && SkyMoonColor.A > 0)
            return SkyMoonColor;
        if (Main.pumpkinMoon || Main.snowMoon)
            return Color.White;
        if (Main.bloodMoon)
            return new Color(255, 115, 115);
        return new Color(235, 244, 255);
    }

    public static Color GetSunDrawTint()
    {
        if (HasLiveSkySun && SkySunColor.A > 0)
            return SkySunColor;
        if (Main.eclipse)
            return new Color(255, 130, 65);
        return new Color(255, 244, 210);
    }

    public static Color GetMoonAccentColor()
    {
        if (Main.bloodMoon)
            return new Color(255, 55, 70, 0);
        if (Main.pumpkinMoon)
            return new Color(255, 145, 40, 0);
        if (Main.snowMoon)
            return new Color(135, 225, 255, 0);
        return new Color(150, 210, 255, 0);
    }

    public static Color GetMoonSolidAccent()
    {
        Color c = GetMoonAccentColor();
        return new Color(c.R, c.G, c.B);
    }

    public static Color GetSunAccentColor()
    {
        if (Main.eclipse)
            return new Color(255, 85, 30, 0);
        return new Color(255, 175, 45, 0);
    }

    public static Color GetSunSolidAccent()
    {
        Color c = GetSunAccentColor();
        return new Color(c.R, c.G, c.B);
    }

    public static float WorldToBgScale() =>
        Main.GameViewMatrix.Zoom.X / MathF.Max(0.01f, Main.BackgroundViewMatrix.Zoom.X);

    public static float BgToWorldScale() =>
        Main.BackgroundViewMatrix.Zoom.X / MathF.Max(0.01f, Main.GameViewMatrix.Zoom.X);

    public static Vector2 GetSkyWorldPos() =>
        Vector2.Transform(SkyMoonScreenPos, Matrix.Invert(Main.GameViewMatrix.TransformationMatrix)) + Main.screenPosition;

    public static Vector2 GetSunSkyWorldPos() =>
        Vector2.Transform(SkySunScreenPos, Matrix.Invert(Main.GameViewMatrix.TransformationMatrix)) + Main.screenPosition;

    public static Vector2 WorldToBgPos(Vector2 worldPos)
    {
        Vector2 screen = Vector2.Transform(worldPos - Main.screenPosition, Main.GameViewMatrix.TransformationMatrix);
        return Vector2.Transform(screen, Matrix.Invert(Main.BackgroundViewMatrix.TransformationMatrix));
    }

    public static bool IsSkyMoonOnScreen()
    {
        if (!HasLiveSkyMoon)
            return false;

        return SkyMoonScreenPos.X >= -100f && SkyMoonScreenPos.X <= Main.screenWidth + 100f
            && SkyMoonScreenPos.Y >= -120f && SkyMoonScreenPos.Y <= Main.screenHeight * 0.85f;
    }

    public static bool IsSkySunOnScreen()
    {
        if (!HasLiveSkySun)
            return false;

        return SkySunScreenPos.X >= -100f && SkySunScreenPos.X <= Main.screenWidth + 100f
            && SkySunScreenPos.Y >= -120f && SkySunScreenPos.Y <= Main.screenHeight * 0.85f;
    }

    public static float GetMoonLightLoss()
    {
        if (Main.dayTime)
            return 0f;

        float loss = 0f;
        int type = ProjectileType<TheFuckingMoon>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == type && proj.ModProjectile is TheFuckingMoon moon && moon.HidesSkyMoon)
                loss = MathF.Max(loss, moon.LightLoss);
        }
        return loss;
    }

    public static float GetSunBrightness()
    {
        float brightness = 0f;
        int type = ProjectileType<TheSun>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == type && proj.ModProjectile is TheSun sun)
                brightness = MathF.Max(brightness, sun.Brightness);
        }
        return brightness;
    }

    public static bool ShouldHideSkyMoon()
    {
        int type = ProjectileType<TheFuckingMoon>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == type && proj.ModProjectile is TheFuckingMoon moon && moon.HidesSkyMoon)
                return true;
        }
        return false;
    }

    public static bool ShouldHideSkySun()
    {
        int type = ProjectileType<TheSun>();
        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.type == type && proj.ModProjectile is TheSun sun && sun.HidesSkySun)
                return true;
        }
        return false;
    }
}