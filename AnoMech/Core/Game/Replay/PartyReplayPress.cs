using AnoMech.Core.Game.Party;

namespace AnoMech.Core.Game.Replay;

// One button press a party member made in a real pull, timed from the replay's anchor.
public sealed record PartyReplayPress(float At, PartyRole Role, uint ActionId, ReplayTarget Target);

public readonly record struct ReplayTarget(ReplayTargetKind Kind, PartyRole AllyRole = default)
{
    public static readonly ReplayTarget Self = new(ReplayTargetKind.Self);
    public static readonly ReplayTarget Enemy = new(ReplayTargetKind.Enemy);
    public static ReplayTarget Ally(PartyRole role) => new(ReplayTargetKind.Ally, role);
}

public enum ReplayTargetKind { Self, Enemy, Ally }

// The local player's own resources at a point of a real pull: the raw job gauge the server sent,
// each running recast group, and the statuses they had put on themselves.
public sealed record RotationSeed(byte Job, byte[] Gauge, RecastSeed[] Recasts, StatusSeed[] Statuses);

// Group is the recast group index (the Action sheet's CooldownGroup - 1).
public readonly record struct RecastSeed(int Group, float Elapsed, float Total);

// Remaining 0 lasts until used.
public readonly record struct StatusSeed(ushort StatusId, float Remaining, int Stacks);
