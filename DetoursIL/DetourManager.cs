using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;
using Terraria.ModLoader.Core;

namespace HendecamMod.DetoursIL;
//thanks qdagger
public class DetourManager : ModSystem
{
    public static Mod ModInstance { get; private set; }
    public static List<DetourGroup> Detours = [];

    public static T GetInstance<T>() where T : DetourGroup
    {
        return Detours.FirstOrDefault(n => n is T) as T;
    }

    public override void Load()
    {
        ModInstance = Mod;
        Detours = [];

        foreach (Type t in AssemblyManager.GetLoadableTypes(Mod.Code).Where(t => !t.IsAbstract && t.IsSubclassOf(typeof(DetourGroup))))
        {
            DetourGroup instance = (DetourGroup)Activator.CreateInstance(t);
            Detours.Add(instance);
            instance.Load();
        }
    }

    public override void SetStaticDefaults()
    {
        foreach (DetourGroup instance in Detours)
            instance.SetStaticDefaults();
    }

    public override void Unload()
    {
        foreach (DetourGroup instance in Detours)
            instance.Unload();

        Detours?.Clear();
        ModInstance = null;
    }
}