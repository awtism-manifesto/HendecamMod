global using Microsoft.Xna.Framework;
global using System;
global using Terraria;
global using Terraria.ID;
global using Terraria.ModLoader;
global using static Terraria.ModLoader.ModContent;
using HendecamMod.Networking;
using HendecamMod.Networking.Packets;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;

namespace HendecamMod;

public class HendecamMod : Mod
{
    public static HendecamMod Instance;
    public HendecamMod() => Instance = this;

    public const byte NetSystemChannel = byte.MaxValue;

    public const string MiscShadersFolderPath = "Assets/Shaders/Misc/";
    public const string ArmorShadersFolderPath = "Assets/Shaders/Armor/";
    public const string ScreenShadersFolderPath = "Assets/Shaders/Screen/";
    public const string ProjectileShadersFolderPath = "Assets/Shaders/Projectiles/";

    public static readonly Dictionary<string, ArmorShaderData> ArmorShaders = [];

    public static void LoadShader(string name, string path)
    {
        if (Main.netMode != NetmodeID.Server && RequestIfExists<Effect>(path, out Asset<Effect> screen, AssetRequestMode.ImmediateLoad))
        {
            Filters.Scene[name] = new Filter(new ScreenShaderData(screen, name + "Pass"), EffectPriority.High);
            Filters.Scene[name].Load();
        }
    }

    public static void LoadMiscShader(string name, string path)
    {
        if (Main.netMode == NetmodeID.Server || !RequestIfExists<Effect>(path, out Asset<Effect> shader, AssetRequestMode.ImmediateLoad))
            return;

        EffectPassCollection passes = shader.Value?.CurrentTechnique?.Passes;
        if (passes == null || passes.Count == 0)
            return;

        string passName = passes[name + "Pass"] != null ? name + "Pass" : passes[0].Name;
        GameShaders.Misc[name] = new MiscShaderData(shader, passName);
    }

    public void LoadProjectileShaders()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        foreach (string path in GetFileNames())
        {
            if (!path.StartsWith(ProjectileShadersFolderPath) || !path.EndsWith(".xnb"))
                continue;

            string shaderName = path[ProjectileShadersFolderPath.Length..^4];
            Asset<Effect> shader = Request<Effect>(Name + "/" + ProjectileShadersFolderPath + shaderName, AssetRequestMode.ImmediateLoad);
            GameShaders.Misc[shaderName] = new MiscShaderData(shader, shaderName + "Pass");
        }
    }

    public void LoadMiscShaders()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        foreach (string path in GetFileNames())
        {
            if (!path.StartsWith(MiscShadersFolderPath) || !path.EndsWith(".xnb"))
                continue;

            string shaderName = path[MiscShadersFolderPath.Length..^4];
            Asset<Effect> shader = Request<Effect>(Name + "/" + MiscShadersFolderPath + shaderName, AssetRequestMode.ImmediateLoad);
            EffectPassCollection passes = shader.Value?.CurrentTechnique?.Passes;

            if (passes == null || passes.Count == 0)
                continue;

            string passName = passes[shaderName + "Pass"] != null ? shaderName + "Pass" : passes[0].Name;
            GameShaders.Misc[shaderName] = new MiscShaderData(shader, passName);
        }
    }

    public void LoadScreenShaders()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        foreach (string path in GetFileNames())
        {
            if (!path.StartsWith(ScreenShadersFolderPath) || !path.EndsWith(".xnb"))
                continue;

            string shaderName = path[ScreenShadersFolderPath.Length..^4];
            Asset<Effect> screen = Request<Effect>(Name + "/" + ScreenShadersFolderPath + shaderName, AssetRequestMode.ImmediateLoad);
            Filters.Scene[$"{Name}:{shaderName}"] = new Filter(new ScreenShaderData(screen, shaderName), EffectPriority.Medium);
            Filters.Scene[$"{Name}:{shaderName}"].Load();
        }
    }

    public void LoadArmorShaders()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        foreach (string path in GetFileNames())
        {
            if (!path.StartsWith(ArmorShadersFolderPath) || !path.EndsWith(".xnb"))
                continue;

            string shaderName = path[ArmorShadersFolderPath.Length..^4];
            ArmorShaders[shaderName] = new ArmorShaderData(Request<Effect>(Name + "/" + ArmorShadersFolderPath + shaderName, AssetRequestMode.ImmediateLoad), shaderName + "Pass");
        }
    }

    public void LoadArmorShadersOverlays()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        foreach (string shaderName in ArmorShaders.Keys)
        {
            Asset<Texture2D> overlay = null;

            foreach (string overlayPath in GetFileNames())
            {
                if (!overlayPath.StartsWith(ArmorShadersFolderPath) || !overlayPath.EndsWith(".rawimg") || !overlayPath.Contains(shaderName))
                    continue;

                StringBuilder sb = new();
                sb.Append(overlayPath);
                sb.Remove(0, ArmorShadersFolderPath.Length);
                sb.Replace(".rawimg", "");
                string overlayName = sb.ToString();
                overlay = Request<Texture2D>(Name + "/" + ArmorShadersFolderPath + overlayName, AssetRequestMode.ImmediateLoad);
            }

            if (overlay != null)
                ArmorShaders[shaderName].UseImage(overlay);
        }
    }

    public static void PreAssignShadersProperties()
    {
        if (Main.netMode == NetmodeID.Server)
            return;

        if (GameShaders.Misc.TryGetValue("OrbitalDeathRay", out MiscShaderData orbitalBeam))
        {
            Asset<Texture2D> erosion = Main.Assets.Request<Texture2D>("Images/Extra_197", AssetRequestMode.ImmediateLoad);
            orbitalBeam.UseImage0(erosion)
                       .UseImage1(erosion)
                       .UseOpacity(1f);
        }
    }

    public override void Load()
    {
        LoadProjectileShaders();
        LoadMiscShaders();
        LoadScreenShaders();
        LoadArmorShaders();
        LoadArmorShadersOverlays();
        PreAssignShadersProperties();
    }

    public override void Unload()
    {
        ArmorShaders?.Clear();
        Instance = null;
    }

    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        long startPos = reader.BaseStream.Position;
        byte header = reader.ReadByte();
        if (header == NetSystemChannel)
        {
            NetSystem.HandlePacket(reader, whoAmI);
            return;
        }

        reader.BaseStream.Position = startPos;
        CardGameManager.Instance.HandlePacket(reader, whoAmI);
    }
}