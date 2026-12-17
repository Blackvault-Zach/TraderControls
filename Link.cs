using Meitou.Modding;
using Meitou.Simulation;
using Meitou.Simulation.Network;

namespace TraderControls;

/// <summary>
/// What the interface reads of the world's trader settings: the values every snapshot carries (a multiplayer game's players get them from the host's
/// world), so a menu shows what the world holds and a change made in it goes to the world.
/// </summary>
sealed class ControlsExtra(TraderValues values)
{
    public TraderValues Values { get; } = values;
}

/// <summary>
/// The newest snapshot's values, and the keeping of this game's menu and the world's trader settings the same.
/// </summary>
static class Link
{
    static ControlsExtra? s_extra;
    static int s_seat;
    static ModContext? s_context;
    static TraderValues? s_applied;
    static long s_holdUntil;
    static readonly bool s_serverProcess = Array.IndexOf(Environment.GetCommandLineArgs(), "--server") >= 0;

    /// <summary>
    /// Whether this game is a joined player's. The server's own seat is 0 and the host's game is the first remote seat (1), so a seat of 2 or more is a joiner's.
    /// </summary>
    public static bool IsJoiner => s_extra is not null && s_seat >= 2;

    /// <summary>
    /// Gives the link the mod's context, to send the settings a player changes in the menu to the world that keeps them.
    /// </summary>
    public static void Bind(ModContext context) => s_context = context;

    /// <summary>
    /// Takes the extra of a snapshot (the interface calls this every frame it has one).
    /// </summary>
    public static void Feed(WorldSnapshot snapshot)
    {
        if (snapshot.Extra<ControlsExtra>() is not { } extra) return;

        s_extra = extra;
        s_seat = snapshot.Viewer.SeatId;
        Sync(extra.Values);
    }

    /// <summary>
    /// What the world holds is shown in the menu, and a change made in the menu is sent to the world (then not overwritten for a moment, while it is on
    /// its way). A joined player's change is put back: only the host's world keeps the settings.
    /// </summary>
    static void Sync(TraderValues incoming)
    {
        var settings = TraderSettings.Current;
        var local = settings.GetValues();
        long now = Environment.TickCount64;
        if (s_applied is not { } applied)
        {
            settings.SetValues(incoming);
            s_applied = incoming.Clamped();
            return;
        }

        if (s_serverProcess)
        {
            // the hosted server has no menu of its own: its world applies the commands to these settings, so they are only taken, never sent
            if (incoming != applied)
            {
                settings.SetValues(incoming);
                s_applied = incoming.Clamped();
            }

            return;
        }

        if (local != applied && IsJoiner)
        {
            settings.SetValues(applied);
        }
        else if (local != applied)
        {
            if (s_context is { } context) context.Enqueue(new SetTraderCommand(local) { Tick = context.Tick });
            s_applied = local;
            s_holdUntil = now + 3000;
            return;
        }

        if (incoming != applied && now > s_holdUntil)
        {
            settings.SetValues(incoming);
            s_applied = incoming.Clamped();
        }
    }
}
