using HarmonyLib;
using Meitou.Data;
using Meitou.Data.Fcs;
using Meitou.Data.Gameplay;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Items;
using Meitou.Simulation.Player;
using Meitou.Simulation.Population;
using Meitou.Simulation.Trading;

namespace TraderControls;

/// <summary>
/// The trader settings (<see cref="TraderSettings"/>): how much a trader stocks, how much money it gets, how long it takes to restock, and rare items
/// added to its stock. Harmony patches on the game's fill (<c>ShopFiller.Roll</c>, <c>ShopFiller.Purse</c>) and restock schedule
/// (<c>DailyRestock</c>); every roll is seeded from the fill's own seed and key, so a server and its clients agree.
/// </summary>
static class Tweaks
{
    /// <summary>
    /// Set while this mod rolls an extra fill itself, so the patch does not run on that roll.
    /// </summary>
    [ThreadStatic]
    static bool s_inside;

    /// <summary>
    /// Set while the game schedules a restock, so the start of its countdown is not scaled twice.
    /// </summary>
    [ThreadStatic]
    static bool s_scheduling;

    /// <summary>
    /// The database the rare item ids were looked up in, and the ids by item name.
    /// </summary>
    static GameDatabase? s_db;
    static readonly Dictionary<string, string?> s_ids = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The names of the rare items, with the setting that allows each.
    /// </summary>
    static readonly (string Name, Func<TraderSettings, bool> Allowed)[] s_rare =
    [
        ("Engineering Research", s => s.RareResearch),
        ("Ancient Science Book", s => s.RareBooks),
        ("AI Core", s => s.RareCores),
    ];

    /// <summary>
    /// Puts the patches on.
    /// </summary>
    public static void Apply(ModContext context)
    {
        Patch(context, AccessTools.Method(typeof(ShopFiller), nameof(ShopFiller.Roll)), null, nameof(AfterRoll), "stock and rare items");
        Patch(context, AccessTools.Method(typeof(ShopFiller), nameof(ShopFiller.Purse)), null, nameof(AfterPurse), "trader gold");

        var restock = AccessTools.TypeByName("Meitou.Simulation.Trading.DailyRestock");
        if (restock is null)
        {
            context.LogError("tradercontrols: DailyRestock not found; no restock time setting");
            return;
        }

        Patch(context, AccessTools.Method(restock, "Schedule"), nameof(BeforeSchedule), nameof(AfterSchedule), "restock time");
        Patch(context, AccessTools.Method(restock, "Start"), null, nameof(AfterStart), "restock start");
    }

    /// <summary>
    /// Puts a prefix and a postfix of this class on <paramref name="target"/>.
    /// </summary>
    static void Patch(ModContext context, System.Reflection.MethodBase? target, string? prefix, string postfix, string what)
    {
        try
        {
            if (target is null)
            {
                context.LogError($"tradercontrols: the code for {what} was not found; that setting does nothing");
                return;
            }

            context.Harmony.Patch(target,
                prefix: prefix is null ? null : new HarmonyMethod(typeof(Tweaks), prefix),
                postfix: new HarmonyMethod(typeof(Tweaks), postfix));
            context.Log($"tradercontrols: {what} patched in");
        }
        catch (Exception e)
        {
            context.LogError($"tradercontrols: {what} not patched: " + e);
        }
    }

    /// <summary>
    /// After <c>ShopFiller.Roll</c>: the goods scaled, the purse scaled, the rare items added.
    /// </summary>
#pragma warning disable IDE1006 // Harmony finds the result by this exact name
    static void AfterRoll(ref ShopFill __result, Shop shop, SquadTemplate template, Market market, PopulationData data, VendorTables tables, ulong seed,
        ulong key)
#pragma warning restore IDE1006
    {
        if (s_inside) return;

        var settings = TraderSettings.Current;
        var fill = __result;
        var rng = new Random(Seed(seed, key, shop.Fills));

        if (settings.StockSizeOn && Math.Abs(settings.StockSizeMult - 1) > 0.001)
        {
            double factor = settings.StockSizeMult;
            if (factor < 1)
            {
                fill.Units.RemoveAll(u => u.ItemFunction != PlayerSystem.MoneyFunction && rng.NextDouble() >= factor);
            }
            else
            {
                s_inside = true;
                try
                {
                    // Each extra whole fill is rolled again as the game does; a part of one keeps that share of its goods.
                    for (double extra = factor - 1; extra > 0.001; extra--)
                    {
                        double share = Math.Min(extra, 1);
                        var more = ShopFiller.Roll(shop, template, market, data, tables, seed, key, false);
                        foreach (var u in more.Units)
                        {
                            if (u.ItemFunction != PlayerSystem.MoneyFunction && (share >= 1 || rng.NextDouble() < share)) fill.Units.Add(u);
                        }
                    }
                }
                finally
                {
                    s_inside = false;
                }
            }
        }

        if (settings.TraderGoldOn && fill.VendorPurse is { } purse && Math.Abs(settings.TraderGoldMult - 1) > 0.001)
            fill = fill with { VendorPurse = (long)(purse * settings.TraderGoldMult) };

        if (settings.RareOn)
        {
            AddRare(fill, settings, market, data.Db, rng);
            if (settings.RareGear) AddTopGear(fill, settings, market, data.Db, rng);
        }

        __result = fill;
    }

    /// <summary>
    /// Adds one of each rare item the settings allow, each with the chance of the setting.
    /// </summary>
    static void AddRare(ShopFill fill, TraderSettings settings, Market market, GameDatabase db, Random rng)
    {
        if (!ReferenceEquals(db, s_db))
        {
            s_db = db;
            s_ids.Clear();
        }

        foreach (var (name, allowed) in s_rare)
        {
            if (!allowed(settings) || rng.NextDouble() * 100 >= settings.RareChance) continue;

            if (!s_ids.TryGetValue(name, out string? id))
            {
                id = db.OfType(FcsRecordType.Item).FirstOrDefault(r => string.Equals(r.Name?.Trim(), name, StringComparison.OrdinalIgnoreCase))?.StringId;
                s_ids[name] = id;
            }

            if (id is not null && market.Items.Create(id) is { } item) fill.Units.Add(item);
        }
    }

    /// <summary>
    /// For each kind of gear the fill already holds (weapons, armour, crossbows, robotic limbs), with the chance of the setting, adds a top-grade copy
    /// of one of its items: an Edge Type 3 weapon (a level 80 model of the same maker), or a Masterwork one (95) of the others.
    /// </summary>
    static void AddTopGear(ShopFill fill, TraderSettings settings, Market market, GameDatabase db, Random rng)
    {
        foreach (var type in new[] { FcsRecordType.Weapon, FcsRecordType.Armour, FcsRecordType.Crossbow, FcsRecordType.LimbReplacement })
        {
            var of = fill.Units.Where(u => u.Type == type).ToList();
            if (of.Count == 0 || rng.NextDouble() * 100 >= settings.RareChance) continue;

            var from = of[rng.Next(of.Count)];
            ItemInstance? item;
            if (type == FcsRecordType.Weapon)
            {
                string? model = null;
                if (db.Find(from.CompanyId) is { } maker)
                {
                    foreach (var r in maker.GetReferences("weapon models"))
                    {
                        if (r.Values.Value0 == EdgeType3 && db.Find(r.TargetStringId) is not null)
                        {
                            model = r.TargetStringId;
                            break;
                        }
                    }
                }

                if (model is null || market.Items.Create(from.Record) is not { } weapon) continue;

                weapon.CompanyId = from.CompanyId;
                weapon.MaterialId = model;
                weapon.Level = EdgeType3;
                item = weapon;
            }
            else
            {
                item = market.Items.Create(from.Record, 1, type == FcsRecordType.Armour ? Masterwork : 0);
                if (item is not null && type is FcsRecordType.Crossbow or FcsRecordType.LimbReplacement) item.Level = Masterwork;
            }

            if (item is not null) fill.Units.Add(item);
        }
    }

    /// <summary>
    /// The gear levels of Edge Type 3 (weapons) and Masterwork (armour, crossbows, limbs).
    /// </summary>
    const int EdgeType3 = 80, Masterwork = 95;

    /// <summary>
    /// After <c>ShopFiller.Purse(fill, placedValue)</c>: the purse of a fill that names none, scaled (one that names it was scaled in the roll).
    /// </summary>
#pragma warning disable IDE1006 // Harmony finds the result by this exact name
    static void AfterPurse(ShopFill fill, ref long __result)
#pragma warning restore IDE1006
    {
        var settings = TraderSettings.Current;
        if (!settings.TraderGoldOn || fill.VendorPurse is not null || Math.Abs(settings.TraderGoldMult - 1) < 0.001) return;

        __result = (long)(__result * settings.TraderGoldMult);
    }

    /// <summary>
    /// Before <c>DailyRestock.Schedule</c>: marks that the game is scheduling, so its start of the countdown is left to the postfix of the schedule.
    /// </summary>
    static void BeforeSchedule() => s_scheduling = true;

    /// <summary>
    /// After <c>DailyRestock.Schedule(world, shop, ...)</c>: the time to the next restock scaled.
    /// </summary>
    static void AfterSchedule(World world, Shop shop)
    {
        s_scheduling = false;
        Scale(world, shop);
    }

    /// <summary>
    /// After <c>DailyRestock.Start(world, shop)</c>: the countdown a first trade starts, scaled (not when a schedule started it).
    /// </summary>
    static void AfterStart(World world, Shop shop)
    {
        if (!s_scheduling) Scale(world, shop);
    }

    /// <summary>
    /// Scales the time from now to the shop's next restock by the setting.
    /// </summary>
    static void Scale(World world, Shop shop)
    {
        var settings = TraderSettings.Current;
        if (!settings.RestockOn || Math.Abs(settings.RestockMult - 1) < 0.001) return;

        long wait = shop.NextRestockTick - world.Tick;
        if (wait <= 0) return;

        shop.NextRestockTick = world.Tick + Math.Max(1, (long)(wait * settings.RestockMult));
    }

    /// <summary>
    /// A seed for the random numbers of one fill, the same on every machine (SplitMix64 over the fill's seed, key and count).
    /// </summary>
    static int Seed(ulong seed, ulong key, int fills)
    {
        ulong z = seed ^ (key * 0x9E3779B97F4A7C15UL) ^ ((ulong)fills << 32);
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return (int)((z ^ (z >> 31)) & 0x7FFFFFFF);
    }
}
