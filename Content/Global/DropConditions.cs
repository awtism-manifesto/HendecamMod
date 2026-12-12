using Terraria.GameContent.ItemDropRules;
using Terraria.Localization;

namespace HendecamMod.Content.Global;


public class HardmodeDrop : IItemDropRuleCondition
{
    private static LocalizedText Description;

    public HardmodeDrop()
    {
        Description ??= Language.GetOrRegister("Drops in Hardmode");
    }

    public bool CanDrop(DropAttemptInfo info)
    {
        return Main.hardMode;
    }

    public bool CanShowItemDropInUI()
    {
        return Main.hardMode;
    }

    public string GetConditionDescription()
    {
        return Description.Value;
    }
}
public class PostMoonlordDrop : IItemDropRuleCondition
{
    private static LocalizedText Description;

    public PostMoonlordDrop()
    {
        Description ??= Language.GetOrRegister("Drops after defeating moon lord");
    }

    public bool CanDrop(DropAttemptInfo info)
    {
        return NPC.downedMoonlord;
    }

    public bool CanShowItemDropInUI()
    {
        return NPC.downedMoonlord;
    }

    public string GetConditionDescription()
    {
        return Description.Value;
    }
}
public class PiratesDrop: IItemDropRuleCondition
{
    private static LocalizedText Description;

    public PiratesDrop()
    {
        Description ??= Language.GetOrRegister("Drops after defeating a Pirate Invasion");
    }

    public bool CanDrop(DropAttemptInfo info)
    {
        return NPC.downedPirates;
    }

    public bool CanShowItemDropInUI()
    {
        return NPC.downedPirates;
    }

    public string GetConditionDescription()
    {
        return Description.Value;
    }
}