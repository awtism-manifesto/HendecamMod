using System.Collections.Generic;
using System.Reflection;
using Terraria.DataStructures;
using System.IO;
using Terraria.ModLoader.IO;
using HendecamMod.Content.Projectiles.Items;

namespace HendecamMod.Common.Systems;
public class AbyssWasterSystem : ModSystem
{
    public delegate void HandleMovementDelegate(Projectile self, Vector2 wetVelocity, out int overrideWidth, out int overrideHeight);

    private static HandleMovementDelegate handleMovement;
    private static readonly Dictionary<int, Stack<Projectile>> shadowPool = [];
    private static readonly bool[] goreBefore = new bool[Main.maxGore];

    private static bool runningShadow;
    private static AbyssWasterProj currentHost;
    private static bool spawningSplit;

    public override void Load()
    {
        MethodInfo moveMethod = typeof(Projectile).GetMethod("HandleMovement", BindingFlags.Instance | BindingFlags.NonPublic);
        if (moveMethod != null)
            handleMovement = (HandleMovementDelegate)Delegate.CreateDelegate(typeof(HandleMovementDelegate), moveMethod);

        On_Dust.NewDust += BlockShadowDust;
        On_Projectile.NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float += CatchShadowSplits;
    }

    public override void Unload()
    {
        On_Dust.NewDust -= BlockShadowDust;
        On_Projectile.NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float -= CatchShadowSplits;
        handleMovement = null;
        shadowPool.Clear();
        runningShadow = false;
        currentHost = null;
        spawningSplit = false;
    }

    private static int BlockShadowDust(On_Dust.orig_NewDust orig, Vector2 Position, int Width, int Height, int Type, float SpeedX, float SpeedY, int Alpha, Color newColor, float Scale)
    {
        if (runningShadow)
            return Main.maxDust;

        return orig(Position, Width, Height, Type, SpeedX, SpeedY, Alpha, newColor, Scale);
    }

    private static int CatchShadowSplits(
        On_Projectile.orig_NewProjectile_IEntitySource_float_float_float_float_int_int_float_int_float_float_float orig,
        IEntitySource spawnSource,
        float X,
        float Y,
        float SpeedX,
        float SpeedY,
        int Type,
        int Damage,
        float KnockBack,
        int Owner,
        float ai0,
        float ai1,
        float ai2)
    {
        if (!runningShadow || spawningSplit)
            return orig(spawnSource, X, Y, SpeedX, SpeedY, Type, Damage, KnockBack, Owner, ai0, ai1, ai2);

        int mainType = ProjectileType<AbyssWasterProj>();
        int splitType = ProjectileType<AbyssWasterSplitProj>();
        if (Type <= ProjectileID.None || Type == mainType || Type == splitType)
            return orig(spawnSource, X, Y, SpeedX, SpeedY, Type, Damage, KnockBack, Owner, ai0, ai1, ai2);

        if (ContentSamples.ProjectilesByType.TryGetValue(Type, out Projectile sample) && sample.hostile && !sample.friendly)
            return orig(spawnSource, X, Y, SpeedX, SpeedY, Type, Damage, KnockBack, Owner, ai0, ai1, ai2);

        if (Damage <= 0)
            return Main.maxProjectiles;

        if (SpeedX * SpeedX + SpeedY * SpeedY < 0.04f)
            return orig(spawnSource, X, Y, SpeedX, SpeedY, Type, Damage, KnockBack, Owner, ai0, ai1, ai2);

        if (currentHost == null || !currentHost.Projectile.active)
            return Main.maxProjectiles;

        int owner = Owner >= 0 && Owner < Main.maxPlayers ? Owner : currentHost.Projectile.owner;
        if (currentHost.splitBudget <= 0 || Main.player[owner].ownedProjectileCounts[splitType] >= 30)
            return Main.maxProjectiles;

        currentHost.splitBudget--;

        int idx;
        spawningSplit = true;
        try
        {
            idx = orig(spawnSource, X, Y, SpeedX, SpeedY, splitType, Damage, KnockBack, owner, ai0, ai1, ai2);
        }
        finally
        {
            spawningSplit = false;
        }

        if (idx >= 0 && idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is AbyssWasterSplitProj split)
            split.Setup(Type, ai0, ai1, ai2);

        return idx;
    }

    public static bool InSafeWorld(Vector2 pos) =>
        !float.IsNaN(pos.X) && !float.IsNaN(pos.Y) && WorldGen.InWorld((int)(pos.X / 16f), (int)(pos.Y / 16f), 12);

    public static bool IsExplosive(Projectile p, int slot = -1) =>
        slot == 2 || ProjectileID.Sets.Explosive[p.type] || p.aiStyle == ProjAIStyleID.Explosive;

    public static Projectile RentShadow(int projType)
    {
        if (projType <= ProjectileID.None)
            return null;

        if (projType < ProjectileID.Count
            && shadowPool.TryGetValue(projType, out Stack<Projectile> stack)
            && stack.Count > 0
            && ContentSamples.ProjectilesByType.TryGetValue(projType, out Projectile t))
        {
            Projectile p = stack.Pop();
            p.active = true;
            p.type = t.type;
            p.aiStyle = t.aiStyle;
            p.width = t.width;
            p.height = t.height;
            p.penetrate = t.penetrate;
            p.maxPenetrate = t.maxPenetrate;
            p.timeLeft = t.timeLeft;
            p.extraUpdates = t.extraUpdates;
            p.tileCollide = t.tileCollide;
            p.ignoreWater = t.ignoreWater;
            p.alpha = t.alpha;
            p.scale = t.scale;
            p.arrow = t.arrow;
            p.ArmorPenetration = t.ArmorPenetration;
            p.usesLocalNPCImmunity = t.usesLocalNPCImmunity;
            p.localNPCHitCooldown = t.localNPCHitCooldown;
            Array.Clear(p.localNPCImmunity);
            p.ai[0] = p.ai[1] = p.ai[2] = 0f;
            p.localAI[0] = p.localAI[1] = p.localAI[2] = 0f;
            p.numHits = 0;
            p.soundDelay = 0;
            p.wet = p.lavaWet = p.honeyWet = p.shimmerWet = false;
            p.netUpdate = false;
            return p;
        }

        Projectile s = new();
        s.SetDefaults(projType);
        s.active = true;
        return s;
    }

    public static void ReturnShadow(Projectile s)
    {
        if (s == null || s.type <= ProjectileID.None || s.type >= ProjectileID.Count)
            return;

        if (!shadowPool.TryGetValue(s.type, out Stack<Projectile> stack))
        {
            stack = new Stack<Projectile>(24);
            shadowPool[s.type] = stack;
        }

        if (stack.Count < 48)
        {
            s.active = false;
            stack.Push(s);
        }
    }

    public static void SyncShadow(Projectile host, Projectile s)
    {
        s.owner = host.owner;
        s.whoAmI = Main.maxProjectiles;
        s.identity = Main.maxProjectiles - 1;
        s.friendly = true;
        s.hostile = false;
        s.DamageType = host.DamageType;
        s.damage = host.damage;
        s.originalDamage = host.originalDamage;
        s.knockBack = host.knockBack;
        s.CritChance = host.CritChance;
        s.Center = host.Center;
        s.velocity = host.velocity;
        s.direction = host.velocity.X >= 0f ? 1 : -1;
        s.spriteDirection = s.direction;
    }

    public static void RunShadow(Projectile host, Projectile s, Action action, AbyssWasterProj splitHost = null)
    {
        int owner = Math.Clamp(host.owner, 0, Main.maxPlayers);
        int id = Main.maxProjectiles - 1;

        Projectile prevSlot = Main.projectile[Main.maxProjectiles];
        int prevId = Main.projectileIdentity[owner, id];
        bool prevRunning = runningShadow;
        AbyssWasterProj prevHost = currentHost;

        Main.projectile[Main.maxProjectiles] = s;
        runningShadow = true;
        currentHost = splitHost;

        try
        {
            action();
        }
        catch
        {
            s.active = false;
        }
        finally
        {
            runningShadow = prevRunning;
            currentHost = prevHost;
            Main.projectile[Main.maxProjectiles] = prevSlot;
            Main.projectileIdentity[owner, id] = prevId;
        }
    }

    public static void KillShadow(Projectile host, ref Projectile shadow, int hitNpc, AbyssWasterProj splitHost = null, int slot = -1, int maxGore = 1)
    {
        Projectile s = shadow;
        shadow = null;
        if (s == null)
            return;

        if (s.active && InSafeWorld(host.Center))
        {
            SyncShadow(host, s);
            s.damage = Math.Max(1, (int)(host.damage * 0.65f));

            bool explosive = IsExplosive(s, slot);
            bool guardNpc = hitNpc >= 0 && hitNpc < Main.maxNPCs && Main.npc[hitNpc].active;
            int prevImmune = 0;

            if (guardNpc)
            {
                prevImmune = Main.npc[hitNpc].immune[s.owner];
                Main.npc[hitNpc].immune[s.owner] = Math.Max(prevImmune, 10);
            }

            if (explosive)
                SnapshotGore();

            try
            {
                RunShadow(host, s, () =>
                {
                    if (explosive)
                    {
                        int oldW = s.width;
                        int oldH = s.height;
                        s.penetrate = -1;
                        s.PrepareBombToBlow();

                        if (host.owner == Main.myPlayer && (s.width > oldW || s.height > oldH))
                        {
                            s.usesLocalNPCImmunity = true;
                            s.localNPCHitCooldown = -1;
                            Array.Clear(s.localNPCImmunity);
                            if (guardNpc)
                                s.localNPCImmunity[hitNpc] = 10;

                            s.Damage();
                        }
                    }

                    s.Kill();
                }, splitHost);
            }
            finally
            {
                if (explosive)
                    TrimNewGore(maxGore);
                if (guardNpc)
                    Main.npc[hitNpc].immune[s.owner] = prevImmune;
                s.active = false;
            }
        }

        ReturnShadow(s);
    }

    public static bool TryTileBounce(Projectile host, Projectile s, Vector2 oldVelocity, out Vector2 bounceVel, AbyssWasterProj splitHost = null, int slot = -1, int maxGore = 1)
    {
        bounceVel = oldVelocity;
        if (s == null || !s.active || !s.tileCollide)
            return false;

        int savedW = s.width;
        int savedH = s.height;
        bool explosive = IsExplosive(s, slot);

        SyncShadow(host, s);
        s.width = host.width;
        s.height = host.height;
        s.position = host.position;

        if (explosive)
            SnapshotGore();

        bool bounced = false;
        try
        {
            if (handleMovement != null && InSafeWorld(host.Center))
            {
                s.velocity = oldVelocity;
                RunShadow(host, s, () => handleMovement(s, oldVelocity, out _, out _), splitHost);

                if (s.active
                    && !(explosive && s.timeLeft <= 3)
                    && s.velocity.LengthSquared() > 0.25f
                    && Vector2.DistanceSquared(s.velocity, oldVelocity) > 0.01f)
                {
                    bounced = true;
                    bounceVel = s.velocity;
                }
            }
            else
            {
                s.velocity = host.velocity;
                bool kill = true;
                RunShadow(host, s, () => kill = ProjectileLoader.OnTileCollide(s, oldVelocity), splitHost);

                if (!kill && s.active && s.velocity.LengthSquared() > 0.25f)
                {
                    bounced = true;
                    bounceVel = s.velocity;
                }
            }
        }
        finally
        {
            if (explosive)
                TrimNewGore(maxGore);
            s.width = savedW;
            s.height = savedH;
        }

        return bounced;
    }

    public static NPC FindTarget(Vector2 from, float maxDist, int excludeNpc)
    {
        NPC best = null;
        float bestSq = maxDist * maxDist;

        foreach (NPC npc in Main.ActiveNPCs)
        {
            if (npc.whoAmI == excludeNpc || !npc.CanBeChasedBy())
                continue;

            float dSq = Vector2.DistanceSquared(from, npc.Center);
            if (dSq < bestSq && Collision.CanHitLine(from, 1, 1, npc.Center, 1, 1))
            {
                bestSq = dSq;
                best = npc;
            }
        }

        return best;
    }

    private static void SnapshotGore()
    {
        if (Main.dedServ)
            return;

        for (int i = 0; i < Main.maxGore; i++)
            goreBefore[i] = Main.gore[i].active;
    }

    private static void TrimNewGore(int maxKeep)
    {
        if (Main.dedServ)
            return;

        int kept = 0;
        for (int i = 0; i < Main.maxGore; i++)
        {
            if (goreBefore[i] || !Main.gore[i].active)
                continue;

            if (kept < maxKeep)
                kept++;
            else
                Main.gore[i].active = false;
        }
    }
}