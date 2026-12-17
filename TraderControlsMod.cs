using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TraderControls;

/// <summary>
/// The mod's entry, named by "entry" in meitou.json: the trader settings (how much a trader stocks, how much money it gets, how long it takes to
/// restock, rare items), the patches that apply them and what carries them between a hosted game's machines.
/// </summary>
public sealed class TraderControlsMod : IMod
{
    /// <summary>
    /// The mod's manifest id.
    /// </summary>
    public const string Id = "tradercontrols";

    /// <summary>
    /// Registers everything the mod runs.
    /// </summary>
    public void Initialize(ModContext context)
    {
        Link.Bind(context);
        context.AddSettings(TraderSettings.Current);
        context.RegisterCommand("tc-trader-settings", new SetTraderCodec(), HostOnly());
        context.RegisterSnapshotExtra("tc-trader-view", new ControlsExtraCodec());
        context.AddSystem("tc-trader-source", _ =>
        {
            // a world starts with no trader settings of its own: a save that has some gives them back when it is read
            TraderSettings.Current.SetValues(TraderValues.Defaults);
            return new ControlsSource();
        }, SystemAnchor.End);
        // a frame callback, not a HUD hook: it runs in both interfaces (a HUD control only exists in the Faithful one)
        context.AddFrame(frame => { if (frame.Snapshot is { } snapshot) Link.Feed(snapshot); });
        Tweaks.Apply(context);
        context.Log("TraderControls loaded.");
    }

    /// <summary>
    /// The check a world makes of a settings command received from another machine: only the host's are taken (seat 0 is the server's own, seat 1 the
    /// host's game).
    /// </summary>
    static Func<World, SetTraderCommand, bool> HostOnly() => (_, command) => command.Seat <= 1;
}
