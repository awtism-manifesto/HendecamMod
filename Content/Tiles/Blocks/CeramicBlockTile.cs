namespace HendecamMod.Content.Tiles.Blocks;

public class CeramicBlockTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileMergeDirt[Type] = false;
        Main.tileBlockLight[Type] = false;

        DustType = DustID.Dirt;
        HitSound = SoundID.Shatter;

        AddMapEntry(new Color(81, 41, 17));
    }

    public override void NumDust(int i, int j, bool fail, ref int num)
    {
        num = fail ? 1 : 3;
    }
}