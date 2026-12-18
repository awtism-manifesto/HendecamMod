namespace HendecamMod.Content.Tiles.Blocks;

public class GalvanizedSquareSteelTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;

        DustType = DustID.Lead;
        HitSound = SoundID.Item178;

        AddMapEntry(new Color(111, 111, 111));
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}