using HendecamMod.Content.Buffs;
using System.ComponentModel;
using Terraria.ModLoader.Config;

namespace HendecamMod.Common.Systems;

public enum LobotomyMode
{
    Screen,
    Wave,
    Insane
}

public class HendecamConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Header("PrimaryConfig")]

    [DefaultValue(true)]
    public bool ProgressionBasedEnemyPowercreep;

    [DefaultValue(true)]
    [ReloadRequired]
    public bool BootsTreeRework;

    [DefaultValue(true)]
    [ReloadRequired]
    public bool VanillaWeaponClassChanges;

    [DefaultValue(true)]
    [ReloadRequired]
    public bool VanillaWeaponStatBuffs;

    [DefaultValue(true)]
    [ReloadRequired]
    public bool MiscVanillaWeaponChanges;

    [DefaultValue(false)]
    public bool EnableExperimentalFeatures;
}

public class HendecamClientConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ClientSide;

    [Header("ExperimentalFeatures(clientside)")]

    [DefaultValue(false)]
    public bool EverythingMakesCritNoise;

    [DefaultValue(LobotomyMode.Insane)]
    [DrawTicks]
    public LobotomyMode LobotomyShaderMode;

    [DefaultValue(0.5f)]
    [Range(0f, 1f)]
    [Increment(0.05f)]
    [Slider]
    public float LobotometerShaderIntensity;
}