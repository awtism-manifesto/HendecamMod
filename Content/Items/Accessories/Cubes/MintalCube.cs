using HendecamMod.Common.Systems.Players;
using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Items.Placeables;
using System.Collections.Generic;

namespace HendecamMod.Content.Items.Accessories.Cubes;

public class MintalCube : BaseCube
{
    protected override int Rarity => ItemRarityID.Lime;
    protected override int Value => 181000;
    protected override int Defense => 8;

    public override void UpdateAccessory(Player player, bool hideVisual)
    {
        player.accRunSpeed *= 27.05f;
        player.moveSpeed *= 27.05f;
    }
        

    public override void AddRecipes() => CreateCubeRecipe(ModContent.ItemType<MintalBar>());
}
