namespace HendecamMod.Content.Tiles.Blocks;

public class PearlceramicBlockTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;

        DustType = DustID.Dirt;
        HitSound = SoundID.Shatter;

        AddMapEntry(new Color(181, 171, 190));
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}