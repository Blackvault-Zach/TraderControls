using Meitou.Modding;

namespace TraderControls;

/// <summary>
/// The trader settings, shown under the mod's row on the Settings screen. They belong to a save (the world keeps them, see <see cref="ControlsSource"/>), not to the
/// installation: a new world starts with <see cref="TraderValues.Defaults"/>.
/// </summary>
public sealed class TraderSettings
{
    /// <summary>
    /// The settings in force: the object the mod registers.
    /// </summary>
    public static TraderSettings Current { get; } = new();

    /// <summary>
    /// Whether these settings can do anything on this machine: false only for a joined player, whose game has no world of its own (the host's world and
    /// settings do the trading), so the settings are hidden from the joiner.
    /// </summary>
    public bool HostSide => !Link.IsJoiner;

    /// <summary>
    /// Whether this game is a joined player's (it sees only <see cref="HostNote"/> in place of the settings).
    /// </summary>
    public bool JoinerSide => Link.IsJoiner;

    /// <summary>
    /// The one row a joined player sees (the settings API can hide a setting but not grey it, so this stands in for them): a list with a single choice, whose
    /// hover text says who controls the settings.
    /// </summary>
    [Setting("Trader settings", Hint = "These settings are controlled by the host.", Options = ["Controlled by the host"], VisibleWhen = nameof(JoinerSide))]
    public string HostNote { get; set; } = "Controlled by the host";

    /// <summary>
    /// The trader settings as one value.
    /// </summary>
    public TraderValues GetValues() => new(StockSizeOn, StockSizeMult, TraderGoldOn, TraderGoldMult, RestockOn, RestockMult, RareOn, RareChance, RareResearch, RareBooks, RareGear, RareCores);

    /// <summary>
    /// Takes the trader settings of a save (kept within the settings' own limits).
    /// </summary>
    public void SetValues(TraderValues values)
    {
        values = values.Clamped();
        StockSizeOn = values.StockOn;
        StockSizeMult = values.Stock;
        TraderGoldOn = values.GoldOn;
        TraderGoldMult = values.Gold;
        RestockOn = values.RestockOn;
        RestockMult = values.Restock;
        RareOn = values.RareOn;
        RareChance = values.Chance;
        RareResearch = values.Research;
        RareBooks = values.Books;
        RareGear = values.Gear;
        RareCores = values.Cores;
    }

    /// <summary>
    /// Whether the stock amount setting is shown.
    /// </summary>
    public bool StockSizeShown => HostSide && StockSizeOn;

    /// <summary>
    /// Whether the trader gold setting is shown.
    /// </summary>
    public bool TraderGoldShown => HostSide && TraderGoldOn;

    /// <summary>
    /// Whether the restock time setting is shown.
    /// </summary>
    public bool RestockShown => HostSide && RestockOn;

    /// <summary>
    /// Whether the rare item settings are shown.
    /// </summary>
    public bool RareShown => HostSide && RareOn;

    /// <summary>
    /// Whether traders stock more or fewer goods than the game gives them (<see cref="StockSizeMult"/>).
    /// </summary>
    [Setting("Change shop stock amount", Hint = "Traders fill their shelves with more or fewer goods when they restock (money stays as it is).", VisibleWhen = nameof(HostSide))]
    public bool StockSizeOn { get; set; }

    /// <summary>
    /// The factor on the amount of goods a trader stocks: 0.5 half, 2 double.
    /// </summary>
    [Setting("Stock amount", Hint = "x the goods a trader stocks at each restock: 0.5 is half, 2 is double. Applies from the next restock.", Min = 0.25, Max = 5, Step = 0.25, VisibleWhen = nameof(StockSizeShown))]
    public double StockSizeMult { get; set; } = 1;

    /// <summary>
    /// Whether traders get more or less money than the game gives them (<see cref="TraderGoldMult"/>).
    /// </summary>
    [Setting("Change trader gold", Hint = "Traders get more or less money at each restock.", VisibleWhen = nameof(HostSide))]
    public bool TraderGoldOn { get; set; }

    /// <summary>
    /// The factor on the money a trader gets at a restock.
    /// </summary>
    [Setting("Trader gold", Hint = "x the money a trader gets at each restock: 2 is double. Applies from the next restock.", Min = 0.25, Max = 20, Step = 0.25, VisibleWhen = nameof(TraderGoldShown))]
    public double TraderGoldMult { get; set; } = 1;

    /// <summary>
    /// Whether traders restock sooner or later than the game has it (<see cref="RestockMult"/>).
    /// </summary>
    [Setting("Change trader restock time", Hint = "Traders restock sooner or later.", VisibleWhen = nameof(HostSide))]
    public bool RestockOn { get; set; }

    /// <summary>
    /// The factor on the time to a restock: 0.5 half the time, 2 twice as long.
    /// </summary>
    [Setting("Restock time", Hint = "x the time to the next restock: 0.5 restocks twice as often, 2 half as often. Applies from the next restock.", Min = 0.1, Max = 5, Step = 0.1, VisibleWhen = nameof(RestockShown))]
    public double RestockMult { get; set; } = 1;

    /// <summary>
    /// Whether traders can stock rare items they do not normally sell.
    /// </summary>
    [Setting("Rare items in trader stock", Hint = "A restock can add rare items that traders do not normally sell.", VisibleWhen = nameof(HostSide))]
    public bool RareOn { get; set; }

    /// <summary>
    /// The chance, in percent, of each chosen rare item at every restock.
    /// </summary>
    [Setting("Chance per restock (%)", Hint = "The chance, for each rare item and kind of gear below, that a restock adds one.", Min = 1, Max = 100, Step = 1, VisibleWhen = nameof(RareShown))]
    public int RareChance { get; set; } = 1;

    /// <summary>
    /// Whether Engineering Research can be added.
    /// </summary>
    [Setting("Engineering Research", Hint = "Restocks can add Engineering Research.", VisibleWhen = nameof(RareShown))]
    public bool RareResearch { get; set; } = true;

    /// <summary>
    /// Whether Ancient Science Books can be added.
    /// </summary>
    [Setting("Ancient Science Books", Hint = "Restocks can add Ancient Science Books.", VisibleWhen = nameof(RareShown))]
    public bool RareBooks { get; set; } = true;

    /// <summary>
    /// Whether top-grade gear can be added (Edge Type 3 weapons, Masterwork armour, crossbows and robotic limbs).
    /// </summary>
    [Setting("Top-grade gear", Hint = "Restocks can add Edge Type 3 weapons and Masterwork armour, crossbows and robotic limbs, of the kinds the trader already stocks.", VisibleWhen = nameof(RareShown))]
    public bool RareGear { get; set; } = true;

    /// <summary>
    /// Whether AI Cores can be added.
    /// </summary>
    [Setting("AI Cores", Hint = "Restocks can add AI Cores.", VisibleWhen = nameof(RareShown))]
    public bool RareCores { get; set; }
}
