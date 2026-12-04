using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using System.Reflection;
using Terraria;
using Terraria.ModLoader;

namespace HendecamMod.DetoursIL;

public enum SurfaceBGLayer
{
    BeforeFar,
    BeforeClose,
    AfterClose
}

public interface ISurfaceBGDrawable
{
    SurfaceBGLayer BackgroundLayer { get; }
    void DrawInSurfaceBG(SpriteBatch spriteBatch, Vector2 screenPos, Color lightColor);
}

public class SurfaceBackgroundDrawChanges : DetourGroup
{
    public static event Action<SpriteBatch> OnDrawBeforeFar;
    public static event Action<SpriteBatch> OnDrawBeforeClose;
    public static event Action<SpriteBatch> OnDrawAfterClose;

    public override void Load()
    {
        if (Main.dedServ)
            return;

        On_Main.DrawSurfaceBG += DrawSurfaceBGDetour;

        MethodInfo drawMiddle = typeof(SurfaceBackgroundStylesLoader).GetMethod(
            "DrawMiddleTexture",
            BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
        );

        if (drawMiddle == null)
        {
            LogError("SurfaceBackgroundStylesLoader.DrawMiddleTexture not found");
            return;
        }

        if (drawMiddle.IsStatic)
        {
            MonoModHooks.Add(drawMiddle, (Action orig) =>
            {
                orig();
                DrawLayer(SurfaceBGLayer.BeforeClose);
            });
        }
        else
        {
            MonoModHooks.Add(drawMiddle, (Action<SurfaceBackgroundStylesLoader> orig, SurfaceBackgroundStylesLoader self) =>
            {
                orig(self);
                DrawLayer(SurfaceBGLayer.BeforeClose);
            });
        }
    }

    public override void Unload()
    {
        On_Main.DrawSurfaceBG -= DrawSurfaceBGDetour;
        OnDrawBeforeFar = null;
        OnDrawBeforeClose = null;
        OnDrawAfterClose = null;
    }

    private static void DrawSurfaceBGDetour(On_Main.orig_DrawSurfaceBG orig, Main self)
    {
        DrawLayer(SurfaceBGLayer.BeforeFar);
        orig(self);
        DrawLayer(SurfaceBGLayer.AfterClose);
    }

    private static void DrawLayer(SurfaceBGLayer layer)
    {
        Action<SpriteBatch> customEvent = layer switch
        {
            SurfaceBGLayer.BeforeFar => OnDrawBeforeFar,
            SurfaceBGLayer.BeforeClose => OnDrawBeforeClose,
            _ => OnDrawAfterClose
        };

        if (customEvent == null && !HasActiveDrawables(layer))
            return;

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            Main.DefaultSamplerState,
            DepthStencilState.None,
            Main.Rasterizer,
            null,
            Main.BackgroundViewMatrix.TransformationMatrix
        );

        customEvent?.Invoke(Main.spriteBatch);

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is ISurfaceBGDrawable drawable && drawable.BackgroundLayer == layer)
            {
                Color lightColor = Lighting.GetColor(npc.Center.ToTileCoordinates());
                drawable.DrawInSurfaceBG(Main.spriteBatch, Main.screenPosition, lightColor);
            }
        }

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.ModProjectile is ISurfaceBGDrawable drawable && drawable.BackgroundLayer == layer)
            {
                Color lightColor = Lighting.GetColor(proj.Center.ToTileCoordinates());
                drawable.DrawInSurfaceBG(Main.spriteBatch, Main.screenPosition, lightColor);
            }
        }

        Main.spriteBatch.End();
        Main.spriteBatch.Begin(
            SpriteSortMode.Deferred,
            BlendState.AlphaBlend,
            SamplerState.LinearClamp,
            DepthStencilState.None,
            Main.Rasterizer,
            null,
            Main.BackgroundViewMatrix.TransformationMatrix
        );
    }

    private static bool HasActiveDrawables(SurfaceBGLayer layer)
    {
        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.ModNPC is ISurfaceBGDrawable drawable && drawable.BackgroundLayer == layer)
                return true;
        }

        foreach (Projectile proj in Main.ActiveProjectiles)
        {
            if (proj.ModProjectile is ISurfaceBGDrawable drawable && drawable.BackgroundLayer == layer)
                return true;
        }

        return false;
    }
}