using System.Text;
using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TraderControls;

/// <summary>
/// The world's side: takes the settings commands of the tick, publishes the settings with every snapshot and keeps them in the save.
/// </summary>
sealed class ControlsSource : ISnapshotSource, IPausedCommandHandler, IModSaveData
{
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

            TraderSettings.Current.SetValues(set.Values);
        }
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
