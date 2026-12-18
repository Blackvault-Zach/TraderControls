using System.Text;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TraderControls;

/// <summary>
/// The world's side: takes the settings commands of the tick, publishes the settings with every snapshot and keeps them in the save.
/// </summary>
sealed class ControlsSource : ISnapshotSource, IPausedCommandHandler, IModSaveData, IWorldReady
{
    bool _read;
    ControlsExtra? _last;
    TraderValues _shown;

    /// <summary>
    /// The trader settings commands of the tick.
    /// </summary>
    public void Inputs(World world, IReadOnlyList<SimCommand> commands)
    {
        foreach (var command in commands)
        {
            if (command is not SetTraderCommand set) continue;

            var before = TraderSettings.Current.GetValues();
            TraderSettings.Current.SetValues(set.Values);
            // a change takes effect at once: every trader restocks (spread over a few ticks) instead of waiting for its next restock
            if (TraderSettings.Current.GetValues() != before) RestockAll(world);
        }
    }

    /// <summary>
    /// Brings the next restock of every trader not of a played faction to now, one tick apart for up to 100 ticks, so the world does not refill
    /// them all in one tick. A shop waiting for its first trade (the server's daily restock) keeps waiting.
    /// </summary>
    static void RestockAll(World world)
    {
        int n = 0;
        foreach (var squad in world.Squads.All)
        {
            if (squad.Shop is not { } shop || shop.RestockWaits || world.Players.Of(squad.Faction) is not null) continue;

            shop.NextRestockTick = Math.Min(shop.NextRestockTick, world.Tick + n++ % 100);
        }
    }

    /// <summary>
    /// Told once the world is ready: a new game starts from the defaults, and so does a loaded save that holds no trader settings of its own; an
    /// imported save keeps the settings now in force (an import is no save of this mod's).
    /// </summary>
    public void Ready(World world, bool fromSave)
    {
        var kind = world.Start.Kind;
        if (kind == WorldStartKind.NewGame || kind == WorldStartKind.Load && !_read) TraderSettings.Current.SetValues(TraderValues.Defaults);
    }

    /// <summary>
    /// Writes the world's trader settings into the save.
    /// </summary>
    public void Write(Stream stream)
    {
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write((byte)1);
        TraderSettings.Current.GetValues().Write(writer);
    }

    /// <summary>
    /// Takes the trader settings the save holds.
    /// </summary>
    public void Read(Stream stream)
    {
        using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
        if (reader.ReadByte() != 1) return;

        TraderSettings.Current.SetValues(TraderValues.Read(reader));
        _read = true;
    }

    /// <summary>
    /// The settings, as the extra of the snapshot (the same object while they do not change).
    /// </summary>
    public object? Publish(World world)
    {
        var values = TraderSettings.Current.GetValues();
        if (_last is not null && values == _shown) return _last;

        _shown = values;
        _last = new ControlsExtra(values);
        return _last;
    }
}

/// <summary>
/// Writes and reads the extra for the wire.
/// </summary>
sealed class ControlsExtraCodec : ISnapshotExtraCodec<ControlsExtra>
{
    public void Write(BinaryWriter writer, ControlsExtra extra) => extra.Values.Write(writer);

    public ControlsExtra Read(BinaryReader reader) => new(TraderValues.Read(reader));
}

/// <summary>
/// Writes and reads the settings command for the wire.
/// </summary>
sealed class SetTraderCodec : ICommandCodec<SetTraderCommand>
{
    public void Write(BinaryWriter writer, SetTraderCommand command) => command.Values.Write(writer);

    public SetTraderCommand Read(BinaryReader reader, long tick) => new(TraderValues.Read(reader)) { Tick = tick };
}
