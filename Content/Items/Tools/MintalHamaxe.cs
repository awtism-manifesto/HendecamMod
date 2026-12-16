using HendecamMod.Content.Buffs;
using HendecamMod.Content.Dusts;

namespace HendecamMod.Content.Items.Tools;

public class MintalHamaxe : ModItem
{
    public override void SetDefaults()
    {
        Item.damage = 57;
        Item.DamageType = DamageClass.Melee;
        Item.width = 40;
        Item.height = 40;
        Item.useTime = 6;
        Item.useAnimation = 26;
        Item.useStyle = ItemUseStyleID.Swing;
        Item.knockBack = 6;
        Item.value = 170000;
        Item.rare = ItemRarityID.Lime;
        Item.UseSound = SoundID.Item1;
        Item.autoReuse = true;
        Item.useTurn = true;

        Item.axe = 38;
        Item.hammer = 155;
        Item.attackSpeedOnlyAffectsWeaponAnimation = true;
    }

    public override void OnHitNPC(Player player, NPC target, NPC.HitInfo hit, int damageDone)
    {
       
        for (int i = 0; i < 4; i++) // Creates a splash of dust around the position the projectile dies.
        {
            Dust dust = Dust.NewDustDirect(target.position, target.width, target.height, DustType<MintalDust>());
            dust.noGravity = true;
            dust.velocity *= 3.5f;
            dust.scale *= 0.65f;
        }
    }

    public override void AddRecipes()
    {
        Recipe recipe = CreateRecipe();
        recipe.AddIngredient<Placeables.MintalBar>(15);
        recipe.AddTile(TileID.Anvils);
        recipe.Register();
    }
}