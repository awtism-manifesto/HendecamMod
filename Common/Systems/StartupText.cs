using HendecamMod.Content.Items.Placeables;
using System.IO;
using Terraria.Chat;
using Terraria.Localization;
using Terraria.ModLoader.IO;

namespace HendecamMod.Common.Systems;

public class StartupText : ModPlayer
{
    public static LocalizedText StartupMessage { get; private set; }
    public override void SetStaticDefaults()
    {
       
        StartupMessage = Mod.GetLocalization($"WorldGen.{nameof(StartupMessage)}");
    }
   

    public override void OnEnterWorld()
    {
        ChatHelper.BroadcastChatMessage(StartupMessage.ToNetworkText(), new Color(255, 75, 255));
    }
  
}