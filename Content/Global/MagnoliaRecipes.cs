using HendecamMod.Content.Items.Materials;
using HendecamMod.Content.Tiles.Furniture;

namespace HendecamMod.Content.Global;

public class MagnoliaRecipes : ModSystem
{
    public override void AddRecipes()
    {
        Recipe recipe = Recipe.Create(ItemID.SkyFracture);
        recipe.AddIngredient(ItemID.MagicMissile);
        recipe.AddIngredient<LunarGem>(20);
        recipe.AddIngredient(ItemID.SoulofFlight, 10);
        recipe.AddTile(TileID.MythrilAnvil);
        recipe.Register();

        Recipe A162 = Recipe.Create(ItemID.Gel, 50);
        A162.AddIngredient(ItemID.SlimeHook);
        A162.AddTile(TileID.Solidifier);
        A162.Register();

        Recipe A25 = Recipe.Create(ItemID.Flamarang);
        A25.AddIngredient<FireDiamond>(8);
        A25.AddIngredient(ItemID.HellstoneBar, 2);
        A25.AddIngredient(ItemID.EnchantedBoomerang);
        A25.AddTile(TileID.Anvils);
        A25.Register();

        Recipe A26 = Recipe.Create(ItemID.PhoenixBlaster);
        A26.AddIngredient<FireDiamond>(8);
        A26.AddIngredient(ItemID.Handgun);
        A26.AddTile(TileID.Anvils);
        A26.Register();

        Recipe A28 = Recipe.Create(ItemID.Mushroom);
        A28.AddIngredient(ItemID.GlowingMushroom);
        A28.Register();

        Recipe A29 = Recipe.Create(ItemID.Present);
        A29.AddIngredient(ItemID.GoodieBag);
        A29.Register();

        Recipe A30 = Recipe.Create(ItemID.GoodieBag);
        A30.AddIngredient(ItemID.Present);
        A30.Register();

        Recipe A31 = Recipe.Create(ItemID.ImpStaff);
        A31.AddIngredient<FireDiamond>(15);
        A31.AddIngredient(ItemID.HellstoneBar, 10);
        A31.AddTile(TileID.Anvils);
        A31.Register();

        Recipe A32 = Recipe.Create(ItemID.FlameWakerBoots);
        A32.AddIngredient(ItemID.HermesBoots);
        A32.AddIngredient<FireDiamond>(5);
        A32.AddTile(TileID.TinkerersWorkbench);
        A32.Register();

        Recipe A33 = Recipe.Create(ItemID.CloudinaBottle);
        A33.AddIngredient(ItemID.Bottle);
        A33.AddIngredient(ItemID.Cloud, 25);
        A33.AddTile(TileID.Anvils);
        A33.Register();

        Recipe A34 = Recipe.Create(ItemID.SailfishBoots);
        A34.AddIngredient(ItemID.BottledWater);
        A34.AddIngredient(ItemID.HermesBoots);
        A34.AddTile(TileID.Anvils);
        A34.Register();

        Recipe A35 = Recipe.Create(ItemID.FlurryBoots);
        A35.AddIngredient(ItemID.SnowBlock, 15);
        A35.AddIngredient(ItemID.HermesBoots);
        A35.AddTile(TileID.Anvils);
        A35.Register();

        Recipe A36 = Recipe.Create(ItemID.SailfishBoots);
        A36.AddIngredient(ItemID.WaterBucket, 2);
        A36.AddIngredient(ItemID.HermesBoots);
        A36.AddTile(TileID.Anvils);
        A36.Register();

        Recipe A37 = Recipe.Create(ItemID.BandofRegeneration);
        A37.AddIngredient(ItemID.LifeCrystal);
        A37.AddIngredient(ItemID.GoldBar, 4);
        A37.AddTile(TileID.Anvils);
        A37.Register();

        Recipe A38 = Recipe.Create(ItemID.BandofRegeneration);
        A38.AddIngredient(ItemID.LifeCrystal);
        A38.AddIngredient(ItemID.PlatinumBar, 4);
        A38.AddTile(TileID.Anvils);
        A38.Register();

        Recipe A163 = Recipe.Create(ItemID.Bone, 40);
        A163.AddIngredient(ItemID.SkeletronHand);
        A163.Register();

        Recipe A166 = Recipe.Create(ItemID.SoulofLight, 25);
        A166.AddIngredient(ItemID.IlluminantHook);
        A166.AddTile<CobaltWorkBenchPlaced>();
        A166.Register();

        Recipe A191 = Recipe.Create(ItemID.SoulofLight, 25);
        A191.AddIngredient(ItemID.IlluminantHook);
        A191.AddTile<PalladiumWorkBenchPlaced>();
        A191.Register();

        Recipe A167 = Recipe.Create(ItemID.SoulofNight, 25);
        A167.AddIngredient(ItemID.WormHook);
        A167.AddTile<CobaltWorkBenchPlaced>();
        A167.Register();

        Recipe A168 = Recipe.Create(ItemID.SoulofNight, 25);
        A168.AddIngredient(ItemID.TendonHook);
        A168.AddTile<CobaltWorkBenchPlaced>();
        A168.Register();

        Recipe A192 = Recipe.Create(ItemID.SoulofNight, 25);
        A192.AddIngredient(ItemID.WormHook);
        A192.AddTile<PalladiumWorkBenchPlaced>();
        A192.Register();

        Recipe A193 = Recipe.Create(ItemID.SoulofNight, 25);
        A193.AddIngredient(ItemID.TendonHook);
        A193.AddTile<PalladiumWorkBenchPlaced>();
        A193.Register();

        Recipe A194 = Recipe.Create(ItemID.GlowingMushroom, 500);
        A194.AddIngredient(ItemID.Hammush);
        A194.AddTile<PalladiumWorkBenchPlaced>();
        A194.Register();

        Recipe A170 = Recipe.Create(ItemID.Shroomerang);
        A170.AddIngredient(ItemID.EnchantedBoomerang);
        A170.AddIngredient(ItemID.GlowingMushroom, 100);
        A170.AddTile(TileID.Anvils);
        A170.Register();

        Recipe A171 = Recipe.Create(ItemID.IceBoomerang);
        A171.AddIngredient(ItemID.EnchantedBoomerang);
        A171.AddIngredient(ItemID.IceBlock, 50);
        A171.AddTile(TileID.Anvils);
        A171.Register();

        Recipe A173 = Recipe.Create(ItemID.BoneWand);
        A173.AddIngredient(ItemID.Bone, 25);
        A173.AddTile(TileID.BoneWelder);
        A173.Register();

        Recipe A175 = Recipe.Create(ItemID.Mace);
        A175.AddIngredient(ItemID.IronBar, 8);
        A175.AddTile(TileID.Anvils);
        A175.Register();

        Recipe A176 = Recipe.Create(ItemID.Starfury);
        A176.AddIngredient<LunarGem>(12);
        A176.AddIngredient(ItemID.GoldBar, 10);
        A176.AddIngredient(ItemID.FallenStar, 2);
        A176.AddTile(TileID.Anvils);
        A176.Register();

        Recipe A177 = Recipe.Create(ItemID.Starfury);
        A177.AddIngredient<LunarGem>(12);
        A177.AddIngredient(ItemID.PlatinumBar, 10);
        A177.AddIngredient(ItemID.FallenStar, 2);
        A177.AddTile(TileID.Anvils);
        A177.Register();

        Recipe A179 = Recipe.Create(ItemID.EnchantedNightcrawler, 2);
        A179.AddIngredient<LunarGem>(3);
        A179.AddIngredient(ItemID.EnchantedNightcrawler);
        A179.Register();

        Recipe A180 = Recipe.Create(ItemID.HellfireArrow, 100);
        A180.AddIngredient<FireDiamond>(3);
        A180.AddIngredient(ItemID.WoodenArrow, 100);
        A180.AddTile(TileID.WorkBenches);
        A180.Register();

        Recipe A181 = Recipe.Create(ItemID.Leather);
        A181.AddIngredient(ItemID.Vertebrae, 5);
        A181.AddTile(TileID.WorkBenches);
        A181.Register();

        Recipe A182 = Recipe.Create(ItemID.GiantHarpyFeather);
        A182.AddIngredient(ItemID.Feather, 150);
        A182.AddTile(TileID.SkyMill);
        A182.Register();

        Recipe A183 = Recipe.Create(ItemID.Book);
        A183.AddIngredient<Paper>(30);
        A183.AddIngredient(ItemID.Leather, 2);
        A183.AddTile(TileID.WorkBenches);
        A183.Register();

        Recipe A184 = Recipe.Create(ItemID.Leather, 7);
        A184.AddIngredient(ItemID.BlandWhip);
        A184.Register();

        Recipe A185 = Recipe.Create(ItemID.PaperAirplaneA, 2);
        A185.AddIngredient<Paper>();
        A185.Register();

        Recipe A186 = Recipe.Create(ItemID.PaperAirplaneB, 2);
        A186.AddIngredient<Paper>();
        A186.Register();

        Recipe A189 = Recipe.Create(ItemID.PirateMap, 2);
        A189.AddIngredient<Paper>(30);
        A189.AddIngredient(ItemID.PirateMap);
        A189.Register();

        Recipe A190 = Recipe.Create(ItemID.PixieDust, 10);
        A189.AddIngredient<Sawdust>(10);
        A190.AddIngredient(ItemID.SoulofLight);
        A190.AddTile<PalladiumWorkBenchPlaced>();
        A190.Register();

        Recipe A195 = Recipe.Create(ItemID.PixieDust, 10);
        A189.AddIngredient<Sawdust>(10);
        A195.AddIngredient(ItemID.SoulofLight);
        A195.AddTile<CobaltWorkBenchPlaced>();
        A195.Register();

        Recipe A196 = Recipe.Create(ItemID.PinkPearl, 1);
        A196.AddIngredient(ItemID.PinkGel, 5);
        A196.AddIngredient(ItemID.BlackPearl, 1);
        A196.AddTile<CobaltWorkBenchPlaced>();
        A196.Register();

        Recipe A197 = Recipe.Create(ItemID.PinkPearl, 1);
        A197.AddIngredient(ItemID.PinkGel, 5);
        A197.AddIngredient(ItemID.BlackPearl, 1);
        A197.AddTile<PalladiumWorkBenchPlaced>();
        A197.Register();

        Recipe A198 = Recipe.Create(ItemID.PinkPearl, 1);
        A198.AddIngredient(ItemID.PinkGel, 20);
        A198.AddIngredient(ItemID.WhitePearl, 1);
        A198.AddTile<CobaltWorkBenchPlaced>();
        A198.Register();

        Recipe A199 = Recipe.Create(ItemID.PinkPearl, 1);
        A199.AddIngredient(ItemID.PinkGel, 20);
        A199.AddIngredient(ItemID.WhitePearl, 1);
        A199.AddTile<PalladiumWorkBenchPlaced>();
        A199.Register();
    }
}