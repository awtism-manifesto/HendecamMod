using MonoMod.Cil;
using System.Runtime.CompilerServices;
using Terraria.ModLoader;

namespace HendecamMod.DetoursIL;

public abstract class DetourGroup
{
    protected static Mod Mod => DetourManager.ModInstance;

    public static void LogError(string message, [CallerMemberName] string caller = "")
    {
        Mod?.Logger.Error($"{caller}: {message}");
    }
    public static void DumpIL(ILContext il)
    {
        if (Mod != null)
            MonoModHooks.DumpIL(Mod, il);
    }

    public virtual void SetStaticDefaults()
    {
    }

    public virtual void Load()
    {
    }
    public virtual void Unload()
    {
    }
}