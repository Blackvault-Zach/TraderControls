using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TraderControls;

/// <summary>
/// The trader settings of one save.
/// </summary>
public readonly record struct TraderValues(bool StockOn, double Stock, bool GoldOn, double Gold, bool RestockOn, double Restock, bool RareOn, int Chance, bool Research, bool Books, bool Gear, bool Cores)
{
    /// <summary>
    /// What a new save starts with: everything off.
    /// </summary>
    public static readonly TraderValues Defaults = new(false, 1, false, 1, false, 1, false, 1, true, true, true, false);

    /// <summary>
    /// The values within the settings' own limits.
    /// </summary>
    public TraderValues Clamped() => this with
    {
        Stock = double.IsFinite(Stock) ? Math.Clamp(Stock, 0.25, 5) : 1,
        Gold = double.IsFinite(Gold) ? Math.Clamp(Gold, 0.25, 20) : 1,
        Restock = double.IsFinite(Restock) ? Math.Clamp(Restock, 0.1, 5) : 1,
        Chance = Math.Clamp(Chance, 1, 100),
    };

    /// <summary>
    /// Writes the values (the same order <see cref="Read"/> takes them).
    /// </summary>
    public void Write(BinaryWriter writer)
    {
        writer.Write(StockOn);
        writer.Write(Stock);
        writer.Write(GoldOn);
        writer.Write(Gold);
        writer.Write(RestockOn);
        writer.Write(Restock);
        writer.Write(RareOn);
        writer.Write(Chance);
        writer.Write(Research);
        writer.Write(Books);
        writer.Write(Gear);
        writer.Write(Cores);
    }

    /// <summary>
    /// Reads values <see cref="Write"/> wrote, within the limits.
    /// </summary>
    public static TraderValues Read(BinaryReader reader) =>
        new TraderValues(reader.ReadBoolean(), reader.ReadDouble(), reader.ReadBoolean(), reader.ReadDouble(), reader.ReadBoolean(), reader.ReadDouble(),
            reader.ReadBoolean(), reader.ReadInt32(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean(), reader.ReadBoolean()).Clamped();
}

/// <summary>
/// Gives a save its trader settings (sent by a player's game, taken by the world that keeps them; only the host's are accepted).
/// </summary>
public sealed record SetTraderCommand(TraderValues Values) : SimCommand, IPausedCommand;
