namespace HendecamMod.Content.Tiles.Blocks;

public class EbonceramicBlockTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;

        DustType = DustID.Dirt;
        HitSound = SoundID.Shatter;

        AddMapEntry(new Color(98, 75, 107));
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}