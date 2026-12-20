using HendecamMod.Common.Systems.Players;
using HendecamMod.Content.Items.Accessories;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria.GameContent;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader.IO;

namespace HendecamMod.Common.Systems;

public class LobotometerPlayer : ModPlayer
{
    public float Current;
    public float BaseMax = 50f;
    public float Max;

    public float PermanentBonus = 0f;
    public float TemporaryBonus = 0f;
    public float MaxBonus => PermanentBonus + TemporaryBonus;

    public float BaseDecayRate = 40f;
    public float DecayRateMultiplier = 1f;
    public int ticksSinceLastUse;
    public float decayPerTick = 0.66f;
    public int decayPerSecond = 40;
    public float MaxScalingFactor = 0.1f;

    public float LobotometerShaderStrength = 0.5f;
    public float BaseLobotometerShaderStrength = 0.5f;
    public float LocalCurrent = 0f;
    public float LocalMax = 1f;

    private static readonly string[] AllLobotomyFilters =
    [
        "HendecamMod:LobotomyScreen",
        "HendecamMod:LobotomyWave",
        "HendecamMod:LobotomyInsane"
    ];

    private Vector3 insaneRandomSeed = new(1f, 0f, 0f);
    private float insaneRandomProgress;
    private bool wasLobotomyActive;

    public override void ResetEffects()
    {
        TemporaryBonus = 0f;
        DecayRateMultiplier = 1f;
    }

    public override void PostUpdate()
    {
        Max = BaseMax + MaxBonus;

        if (Current > Max)
            Current = Max;

        if (Max == 200f && DecayRateMultiplier == 1f)
        {
            decayPerTick = 0.66f;
        }
        else
        {
            float basePerTick = (BaseDecayRate * DecayRateMultiplier) / 60f;
            float maxScaling = (Max * MaxScalingFactor) / 60f;
            decayPerTick = basePerTick + maxScaling;
            decayPerSecond = (int)(decayPerTick * 60f);
        }

        if (Player.dead)
            Current = 0f;
    }

    public override void PreUpdate()
    {
        Max = BaseMax + MaxBonus;

        if (Current > Max)
            Current = Max;

        ticksSinceLastUse++;

        if (ticksSinceLastUse > 120 && Current > 0f && !Player.GetModPlayer<BaseSpike>().Spiked)
        {
            float basePerTick = (BaseDecayRate * DecayRateMultiplier) / 60f;
            float maxScaling = (Max * MaxScalingFactor) / 60f;
            decayPerTick = basePerTick + maxScaling;

            Current -= decayPerTick;
            if (Current < 0f)
                Current = 0f;
        }
    }

    public override void SaveData(TagCompound tag)
    {
        if (PermanentBonus > 0f)
            tag["LoboPermanentBonus"] = PermanentBonus;
    }

    public override void LoadData(TagCompound tag)
    {
        PermanentBonus = tag.ContainsKey("LoboPermanentBonus") ? tag.GetFloat("LoboPermanentBonus") : 0f;
    }

    public bool CanIncreasePermanent(int amount)
    {
        return PermanentBonus + amount <= 250f;
    }

    public void IncreasePermanent(int amount)
    {
        if (!CanIncreasePermanent(amount))
            return;

        PermanentBonus += amount;
        Current = Math.Min(Current + amount, Max);
    }

    public void AddTemporaryBonus(float bonus)
    {
        TemporaryBonus += bonus;
    }

    public void AddLobotometer(float amount = 5f)
    {
        Current = Math.Min(Current + amount, Max);
        ticksSinceLastUse = 0;
    }

    public override void PostUpdateMiscEffects()
    {
        if (Main.dedServ || Player != Main.LocalPlayer)
            return;

        var clientConfig = GetInstance<HendecamClientConfig>();
        float configIntensity = clientConfig.LobotometerShaderIntensity;

        string activeFilter = clientConfig.LobotomyShaderMode switch
        {
            LobotomyMode.Wave => "HendecamMod:LobotomyWave",
            LobotomyMode.Insane => "HendecamMod:LobotomyInsane",
            _ => "HendecamMod:LobotomyScreen"
        };

        foreach (string filterName in AllLobotomyFilters)
        {
            if (filterName != activeFilter && Filters.Scene[filterName]?.IsActive() == true)
                Filters.Scene.Deactivate(filterName);
        }

        if (Current <= 0f || Player.dead || configIntensity <= 0f)
        {
            wasLobotomyActive = false;

            if (Filters.Scene[activeFilter]?.IsActive() == true)
                Filters.Scene.Deactivate(activeFilter);

            return;
        }

        if (!wasLobotomyActive)
        {
            wasLobotomyActive = true;

            float angle = Main.rand.NextFloat(MathHelper.TwoPi);
            float scale = Main.rand.NextFloat(0.85f, 1.15f);
            float rotX = MathF.Cos(angle) * scale;
            float rotY = MathF.Sin(angle) * scale;
            float shiftX = Main.rand.NextFloat(-0.12f, 0.12f);
            float shiftY = Main.rand.NextFloat(-0.12f, 0.12f);

            insaneRandomSeed = new Vector3(rotX, rotY, shiftX);
            insaneRandomProgress = shiftY;
        }

        Filter filter = Filters.Scene[activeFilter];
        if (filter == null)
            return;

        if (!filter.IsActive())
            Filters.Scene.Activate(activeFilter);

        float intensityMultiplier = configIntensity;
        var hendecamPlayer = Player.GetModPlayer<HendecamPlayer>();

        if (hendecamPlayer.Lucid)
            intensityMultiplier *= 0.425f;

        if (hendecamPlayer.TermLucid)
            intensityMultiplier *= 0.175f;

        if (Main.masterMode && Player.HasBuff(BuffID.Rabies))
            intensityMultiplier *= 1.225f;

        LobotometerShaderStrength = BaseLobotometerShaderStrength * intensityMultiplier;

        if (Main.zenithWorld)
            LobotometerShaderStrength *= 1.8f;

        ScreenShaderData shader = filter.GetShader();
        shader.UseIntensity((Current / Max) * LobotometerShaderStrength);

        if (clientConfig.LobotomyShaderMode == LobotomyMode.Insane)
        {
            shader.UseColor(insaneRandomSeed);
            shader.UseProgress(insaneRandomProgress);
        }
    }
}

[Autoload(Side = ModSide.Client)]
public class LobotometerUISystem : ModSystem
{
    private Asset<Texture2D> frame;

    public override void Load()
    {
        if (RequestIfExists("HendecamMod/Content/Effects/Lobotometer", out Asset<Texture2D> tex, AssetRequestMode.ImmediateLoad))
            frame = tex;
    }

    public override void Unload()
    {
        frame = null;
    }

    public override void PostDrawInterface(SpriteBatch spriteBatch)
    {
        if (frame is not { IsLoaded: true })
            return;

        Texture2D frameTex = frame.Value;
        if (frameTex.IsDisposed)
            return;

        Player player = Main.LocalPlayer;
        if (player == null || !player.active)
            return;

        var lobo = player.GetModPlayer<LobotometerPlayer>();
        if (lobo == null || lobo.Current <= 0f)
            return;

        Vector2 uiPos = (player.Center - Main.screenPosition) / Main.UIScale + new Vector2(0f, 61f);
        Rectangle screenRect = new(0, 0, Main.screenWidth, Main.screenHeight);
        if (!screenRect.Contains((int)uiPos.X, (int)uiPos.Y))
            return;

        Vector2 origin = frameTex.Size() * 0.5f;
        spriteBatch.Draw(frameTex, uiPos, null, Color.White, 0f, origin, 1f, SpriteEffects.None, 0f);

        int border = 4;
        int fillWidth = frameTex.Width - (border * 6);
        int fillHeight = frameTex.Height - (border * 2);

        float fillPercent = MathHelper.Clamp(lobo.Current / lobo.Max, 0f, 1f);
        int currentWidth = (int)(fillWidth * fillPercent * 0.9f);

        if (currentWidth > 0)
        {
            Rectangle fillRect = new(
                (int)(uiPos.X - origin.X + border + 16),
                (int)(uiPos.Y - origin.Y + border),
                currentWidth,
                fillHeight
            );

            spriteBatch.Draw(TextureAssets.MagicPixel.Value, fillRect, new Color(250, 140, 80) * 0.5f);
        }
    }
}