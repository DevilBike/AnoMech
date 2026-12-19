using AnoMech.Core.Native.Implementations.Pointers;

namespace AnoMech.Core.Native.Implementations;

// The local player's recast groups, set the way the server does: its full recast-times packet.
internal static unsafe class RecastTimes
{
    // What the server sends at zone-in: every group 0 / 0.
    public static void ClearAll()
    {
        if (Plugin.ObjectTable.LocalPlayer is not { } player) return;
        var packet = new UpdateRecastTimesPacket();
        PacketDispatcherPointers.HandleUpdateRecastTimesPacket(player.EntityId, &packet);
    }

    // Every group not listed reads as ready.
    public static void Apply((int Group, float Elapsed, float Total)[] groups)
    {
        if (Plugin.ObjectTable.LocalPlayer is not { } player) return;
        var packet = new UpdateRecastTimesPacket();
        foreach (var (group, elapsed, total) in groups)
        {
            if (group is < 0 or >= UpdateRecastTimesPacket.Capacity) continue;
            packet.Elapsed[group] = elapsed;
            packet.Total[group] = total;
        }
        PacketDispatcherPointers.HandleUpdateRecastTimesPacket(player.EntityId, &packet);
    }
}
